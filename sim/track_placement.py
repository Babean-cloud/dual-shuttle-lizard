"""First-layer track-style loading with a moving shovel top run.

Run with python -I sim/track_placement.py in the activated robot-sim environment.
"""
import math
import pathlib
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
import b2_model as B  # noqa: E402
from design_link import C, OUT, ROOT  # noqa: E402
from render import Recorder, camera  # noqa: E402

LANDING_TOLERANCE_MM = 20  # acceptance threshold for this experiment
SWEEP_FACTORS = (0.5, 1.0, 1.5)  # test inputs relative to the design friction values
STROKE_TIME = C.tm(C.slice_d, C.v_c, C.a_c)
PEAK_SPEED = min(C.v_c, math.sqrt(C.slice_d * C.a_c))
RETREAT_START = 2 * C.t_set + STROKE_TIME
GIF_FRAME_MS = 50
SKID_WARMUP = 0.70
SKID_SEATING = 0.90
SKID_CLEARANCE = 0.40
SKID_CONTACT_TIME = 0.045
WRENCH_PERIOD = 0.010


def stroke(t, acceleration=C.a_c):
    """Distance and speed on a rest-to-rest stroke, using the design acceleration and speed."""
    duration = C.tm(C.slice_d, C.v_c, acceleration)
    speed = min(C.v_c, math.sqrt(C.slice_d * acceleration))
    accel_time = speed / acceleration
    if t <= 0:
        return 0.0, 0.0
    if t >= duration:
        return C.slice_d, 0.0
    if t < accel_time:
        return acceleration * t**2 / 2, acceleration * t
    if t > duration - accel_time:
        remaining = duration - t
        return C.slice_d - acceleration * remaining**2 / 2, acceleration * remaining
    return speed * (t - accel_time / 2), speed


def touching(data, geom):
    """Geometries with active contacts against the bag."""
    others = set()
    for contact in data.contact:
        if contact.efc_address < 0:
            continue
        a, b = contact.geom
        if a == geom:
            others.add(b)
        elif b == geom:
            others.add(a)
    return others


def load_wrenches(model, data, base, bag_geoms, skid_geoms):
    """Bag and skid loads acting on the base, in world axes at its origin."""
    bag_wrench = np.zeros(6)
    skid_wrench = np.zeros(6)
    local = np.zeros(6)
    for index, contact in enumerate(data.contact):
        first, second = contact.geom
        if contact.efc_address < 0:
            continue
        skid = first if first in skid_geoms else second if second in skid_geoms else None
        if skid is not None:
            other, result = skid, skid_wrench
        elif first in bag_geoms or second in bag_geoms:
            other = second if first in bag_geoms else first
            if model.body_rootid[model.geom_bodyid[other]] != base:
                continue
            result = bag_wrench
        else:
            continue
        mujoco.mj_contactForce(model, data, index, local)
        world = contact.frame.reshape(3, 3).T @ local[:3]
        if other == first:
            world = -world
        result[:3] += world
        result[3:] += np.cross(contact.pos - data.xpos[base], world)
    return bag_wrench, skid_wrench


def skid_normal_peak(data, floor, skid_mask):
    geoms = data.contact.geom
    addresses = data.contact.efc_address
    on_floor = (geoms[:, 0] == floor) & skid_mask[geoms[:, 1]] & (addresses >= 0)
    if not np.any(on_floor):
        return 0.0
    normal = data.efc_force[addresses[on_floor]]
    return np.bincount(geoms[on_floor, 1], weights=normal).max() / (B.G * B.SKID_CELL_AREA)


def seating_force(t, q, qvel, carried, nominal_weight, support_target, touched_at):
    if touched_at is not None:
        u = np.clip((t - touched_at) / 0.22, 0, 1)
        return nominal_weight + carried - u**2 * (3 - 2 * u) * support_target - 2000 * qvel
    u = np.clip((t - SKID_WARMUP) / 0.50, 0, 1)
    target = -(C.lip_gap + 0.001) * u**2 * (3 - 2 * u)
    return nominal_weight + carried + 30000 * (target - q) - 2000 * qvel


def run(mu_floor=C.mu_bag, mu_belt=C.mu_belt, *, driven=True, fixed_ramp_friction=False,
        rounded_nose=False, record=False, paired=False, acceleration=C.a_c, skid_share=0.0,
        skid_friction=0.10, timestep=0.001, skid_contact_time=SKID_CONTACT_TIME, record_path=None):
    if fixed_ramp_friction and rounded_nose:
        raise ValueError("Choose either the fixed ramp or the rounded nose.")
    if acceleration <= 0.0:
        raise ValueError("Chassis acceleration must be positive.")
    if not 0.0 <= skid_share <= 1.0:
        raise ValueError("Skid load share must lie between zero and one.")
    sliding = skid_share > 0.0
    stroke_time = C.tm(C.slice_d, C.v_c, acceleration)
    warmup = SKID_WARMUP if sliding else C.t_set
    approach_start = warmup + (SKID_SEATING if sliding else 0)
    retreat_start = approach_start + stroke_time + C.t_set
    end_time = retreat_start + stroke_time + C.t_set
    sim_end = end_time + (SKID_CLEARANCE + C.t_set if sliding else 0.0)
    x = min(x for x in C.L1["xs"] if x > 0)
    y = B.YC + B.DY + C.clr + C.bag_L_avg / 2  # rear edge clears the shovel root
    sides = (("R", x, "bag"), ("L", -x, "bag_L")) if paired else (("R", x, "bag"),)
    bag_xml = "".join(
        B.bag_body(bag_name, x_side, y, C.L1["zb"] + C.sh_t,
                   size=(C.bag_w_avg, C.bag_L_avg, C.bag_h_max), m=C.bag_m_max)
        for _, x_side, bag_name in sides
    )
    model = mujoco.MjModel.from_xml_string(
        B.robot_xml(bags=bag_xml, zb=C.L1["zbb"], driven_belt=True, rounded_nose=rounded_nose, both_belts=paired,
                    floor_skids=sliding))
    model.opt.timestep = timestep
    data = mujoco.MjData(model)
    for side, x_side, _ in sides:
        data.joint(f"cart_{side}").qpos[:] = x_side - math.copysign(C.stow_x, x_side)
        data.joint(f"link_{side}").qpos[:] = -math.pi / 2
        data.joint(f"linklo_{side}").qpos[:] = -math.pi / 2
        data.joint(f"drop_{side}").qpos[:] = math.pi / 2
        data.actuator(f"level_{side}").ctrl[:] = data.joint(f"drop_{side}").qpos
        for name in (f"cart_{side}", f"link_{side}"):
            data.actuator(name).ctrl[:] = data.joint(name).qpos
    # This test holds the layer pose. Stiffer, damped numerical servos keep
    # the loaded shovel at that height while moving on the kinematic chassis.
    for name, damping in [("lift", 4500)] + [(f"link_{side}", 120) for side, _, _ in sides]:
        servo = model.actuator(name)
        servo.gainprm[0] *= 10
        servo.biasprm[1] = -servo.gainprm[0]
        servo.biasprm[2] = -damping

    floor = model.geom("floor").id
    base_body = model.body("base").id
    bag = model.body("bag").id
    bag_geoms = {int(model.body_geomadr[model.body(name).id]) for _, _, name in sides}
    base = model.joint("base_y")
    plate = model.joint("belt_R")
    base_control = data.actuator("base_y").ctrl
    base_compensation = base.damping[0] / model.actuator("base_y").gainprm[0]
    plate_servo = model.actuator("belt_R")
    plate_compensation = -plate_servo.biasprm[2] / plate_servo.gainprm[0]
    tiles = B.belt_tiles(model)
    half_pitch = model.geom_size[tiles.start, 1]
    top_length = B.SLOPED_TOP_LENGTH if rounded_nose else C.sh_L
    horizontal_projection = math.cos(B.BELT_SLOPE) if rounded_nose else 1.0
    model.geom_friction[floor, 0] = mu_floor
    skid_geoms = {model.geom(f"skid_{side}_{i}_{j}").id for side, _, _ in sides
                  for i in range(B.SKID_NX) for j in range(B.SKID_NY)} if sliding else set()
    if sliding:
        skid_ids = list(skid_geoms)
        skid_mask = np.zeros(model.ngeom, dtype=bool)
        skid_mask[skid_ids] = True
        model.geom_friction[skid_ids, 0] = skid_friction
        model.geom_solref[skid_ids, 0] = skid_contact_time
        lift_joint = model.joint("lift")
        lift_pos, lift_dof = lift_joint.qposadr[0], lift_joint.dofadr[0]
        model.actuator("lift").gainprm[0] = 0.0
        model.actuator("lift").biasprm[:] = 0.0
        lift_joint.range[0] = -C.lip_gap - 0.006
        lift_weight = model.body_subtreemass[model.body("lift").id] * B.G
        nominal_payload = len(sides) * C.bag_m_max * B.G
        carried = nominal_payload
        shovel_weight = len(sides) * C.m_sh * B.G
        touched_at = None
        clearing_from = None
        for side, _, _ in sides:
            level = model.actuator(f"level_{side}")
            level.gainprm[0] = 0.0
            level.biasprm[:] = 0.0
    belts = []
    for side, _, _ in sides:
        strip_slice = B.belt_tiles(model, side)
        address = model.joint(f"belt_{side}").qposadr[0]
        belts.append((strip_slice, model.geom_pos[strip_slice, 1],
                      model.geom_contype[strip_slice.start], address, data.actuator(f"belt_{side}").ctrl))
        model.geom_friction[strip_slice, 0] = mu_belt
        # A fixed nose is included only in the fixed-ramp sensitivity case.
        nose = model.geom(f"nose_{side}")
        nose.friction[0] = mu_belt
        if not (fixed_ramp_friction or rounded_nose):
            nose.contype[:] = 0
            nose.rgba[3] = 0
        # The parked unloading proxies overlap the coarse bag envelope.
        for part in ("puller", "arm", "pad"):
            body = model.body(f"{part}_{side}")
            geoms = slice(body.geomadr[0], body.geomadr[0] + body.geomnum[0])
            model.geom_contype[geoms] = 0

    rec = None
    if record or record_path is not None:
        # The moving strips and the underlying shovel have coplanar render faces.
        for side, _, _ in sides:
            model.geom(f"shovel_{side}").group[:] = 4
        if paired:
            model.geom_rgba[model.body_geomadr[model.body("bag_L").id]] = (0.38, 0.68, 0.70, 1.0)
            view = camera(lookat=(0, y - 0.20, 0.32), distance=4.15, azimuth=-62, elevation=-32)
            rec = Recorder(model, width=720, height=405, cam=view)
        else:
            view = camera(lookat=(x, y + C.slice_d / 2, C.bag_h_max / 2),
                          distance=2.65, azimuth=115, elevation=-25)
            rec = Recorder(model, cam=view)
        rec.opt.geomgroup[4] = 0

    target = np.array([x, y + C.slice_d])
    dt = model.opt.timestep
    log = []
    wrench_samples = []
    sample_stride = max(1, round(WRENCH_PERIOD / dt))
    skid_peak = 0.0
    n_steps = math.ceil(sim_end / dt)
    for k in range(n_steps):
        t = data.time
        if t < retreat_start:
            distance, speed = stroke(t - approach_start, acceleration)
            base_control[0] = distance + base_compensation * speed
        else:
            distance, speed = stroke(t - retreat_start, acceleration)
            base_control[0] = C.slice_d - distance - base_compensation * speed
            if driven:
                # Use measured base position so base-servo lag is not copied to the belt.
                travel = C.slice_d - data.qpos[base.qposadr[0]]
                compensation = -plate_compensation * data.qvel[base.dofadr[0]]
                command = np.clip((travel + compensation) / horizontal_projection, 0, C.slice_d)
                for _, _, _, _, control in belts:
                    control[0] = command

        # Each strip contributes contact only while its centre is on the shovel.
        # The support boundary is resolved to half a strip at the nose.
        plate_y = data.qpos[plate.qposadr[0]]
        for strip_slice, tiles_y, tile_type, address, _ in belts:
            positions = tiles_y + data.qpos[address]
            on_shovel = (0 <= positions) & (positions < top_length)
            model.geom_contype[strip_slice] = tile_type * on_shovel
            model.geom_rgba[strip_slice, 3] = on_shovel
        if sliding:
            target_support = skid_share * (shovel_weight + carried)
            force = seating_force(t, data.qpos[lift_pos], data.qvel[lift_dof],
                                  carried, lift_weight, target_support, touched_at)
            if t >= end_time:
                if clearing_from is None:
                    clearing_from = data.qpos[lift_pos]
                u = min((t - end_time) / SKID_CLEARANCE, 1.0)
                lift_target = clearing_from * (1 - u**2 * (3 - 2 * u))
                force = lift_weight + carried + 65000 * (lift_target - data.qpos[lift_pos]) - 2350 * data.qvel[lift_dof]
            data.qfrc_applied[lift_dof] = force
        mujoco.mj_step(model, data)
        if sliding:
            skid_peak = max(skid_peak, skid_normal_peak(data, floor, skid_mask))
        base_y = data.xpos[base_body, 1]
        log.append((t, *data.xpos[bag, :2], base_y, plate_y * horizontal_projection))
        if (paired or sliding) and (k % sample_stride == 0 or k == n_steps - 1):
            bag_load, skid_load = load_wrenches(model, data, base_body, bag_geoms, skid_geoms)
            if sliding and t >= SKID_WARMUP:
                # Sample and filter the belt load to vary the lift assistance as the bags unload.
                measured_payload = np.clip(-bag_load[2], 0.0, 1.1 * nominal_payload)
                carried += (measured_payload - carried) * (1 - math.exp(-sample_stride * dt / 0.05))
                if touched_at is None and skid_load[2] >= 0.02 * (shovel_weight + nominal_payload):
                    touched_at = t
            wrench_samples.append((t, data.qacc[base.dofadr[0]], *(bag_load + skid_load),
                                   skid_peak, skid_load[2]))
            skid_peak = 0.0
        if rec and (not paired or t >= warmup - 1e-8) and k % max(1, round(GIF_FRAME_MS / (1000 * dt))) == 0:
            rec.snap(data)

    mujoco.mj_forward(model, data)
    log = np.asarray(log)
    retreat = log[:, 0] >= retreat_start
    final_mm = (data.xpos[bag, :2] - target) * 1000
    pre_mm = (log[retreat][0, 1:3] - target) * 1000
    drift_mm = np.linalg.norm(log[retreat, 1:3] - log[retreat][0, 1:3], axis=1) * 1000
    sync_mm = (log[:, 3] + log[:, 4] - C.slice_d) * 1000
    landed = touching(data, model.body_geomadr[bag]) == {floor} and data.xmat[bag, 8] > math.cos(math.pi / 4)
    result = dict(mu_floor=mu_floor, mu_belt=mu_belt, pre_mm=np.linalg.norm(pre_mm), dx=final_mm[0],
                  dy=final_mm[1], error=np.linalg.norm(final_mm), drift=drift_mm.max(),
                  sync=np.abs(sync_mm[retreat]).max(), landed=landed, tile_mm=half_pitch * 2000)
    result["passed"] = landed and result["error"] <= LANDING_TOLERANCE_MM
    if paired:
        result["bags"] = {}
        for side, x_side, name in sides:
            body = model.body(name).id
            error = (data.xpos[body, :2] - (x_side, target[1])) * 1000
            on_floor = touching(data, model.body_geomadr[body]) == {floor}
            upright = data.xmat[body, 8] > math.cos(math.pi / 4)
            result["bags"][side] = (error, on_floor and upright)
        result["wrench_samples"] = np.asarray(wrench_samples)
        result["warmup"] = warmup
        result["approach_start"] = approach_start
        result["retreat_start"] = retreat_start
        result["end_time"] = end_time
        result["sim_end"] = sim_end
        if sliding:
            preload = (result["wrench_samples"][:, 0] >= approach_start - 0.05) & (
                result["wrench_samples"][:, 0] < approach_start)
            result["seated"] = (
                result["wrench_samples"][preload, -1].min() >= 0.90 * skid_share * (shovel_weight + nominal_payload)
            )
            result["cleared"] = result["wrench_samples"][-1, -1] < 1.0 and abs(data.qpos[lift_pos]) < 0.0015
        else:
            result["seated"] = True
            result["cleared"] = True
    log[:, 1:3] = (log[:, 1:3] - target) * 1000
    if rec:
        rec.snap(data)
        filename = "sim_loading_cycle_placement.gif" if paired else "sim_track_placement.gif"
        rec.save_gif(record_path or ROOT / "docs" / "gifs" / filename, ms=GIF_FRAME_MS)
        rec.r.close()
    return result, log, sync_mm


def write_results(grid, nominal, locked, fixed_ramp, rounded_grid):
    rows = [
        "# Track-style placement in MuJoCo",
        "",
        f"One {C.bag_m_max:g} kg rigid box ({C.bag_w_avg:g} × {C.bag_L_avg:g} × {C.bag_h_max:g} m) "
        f"starts on the lowered right shovel. The chassis moves {C.slice_d:.2f} m forward and back, "
        f"on a trajectory with a {PEAK_SPEED:.2f} m/s peak speed and {C.a_c:g} m/s² acceleration.",
        "",
        f"Pass means upright and supported only by the floor at the end, with the bag centre within "
        f"{LANDING_TOLERANCE_MM} mm of the planned position in the horizontal plane. "
        "Errors are relative to that position. Retreat drift is the maximum distance from the bag's "
        "position at the start of retreat. Sync error is the peak world-Y error of the moving top run during retreat.",
        "",
        "| Floor μ | Belt μ | Before retreat (mm) | Final X (mm) | Final Y (mm) | Final error (mm) | "
        "Retreat drift (mm) | Sync error (mm) | Lands upright | Pass |",
        "|---|---|---|---|---|---|---|---|---|---|",
    ]
    for r in grid:
        rows.append(
            f"| {r['mu_floor']:.2f} | {r['mu_belt']:.2f} | {r['pre_mm']:.1f} | {r['dx']:+.1f} | "
            f"{r['dy']:+.1f} | {r['error']:.1f} | {r['drift']:.1f} | {r['sync']:.1f} | "
            f"{'yes' if r['landed'] else 'no'} | {'yes' if r['passed'] else 'no'} |"
        )
    rows += [
        "",
        "The nominal comparison uses the design friction values.",
        "",
        "| Release model | Final error (mm) | Lands upright on floor |",
        "|---|---|---|",
        f"| Driven top run, ideal release edge | {nominal['error']:.1f} | {'yes' if nominal['landed'] else 'no'} |",
        f"| Locked top run, ideal release edge | {locked['error']:.1f} | {'yes' if locked['landed'] else 'no'} |",
        f"| Driven top run, fixed unload ramp at belt μ | {fixed_ramp['error']:.1f} | "
        f"{'yes' if fixed_ramp['landed'] else 'no'} |",
        "",
        f"The moving top run is one sliding plate with {nominal['tile_mm']:.0f} mm contact "
        "strips that stop supporting the bag as they pass the nose. This represents an ideal belt release edge. "
        "The fixed unload ramp sensitivity case shows how much a sliding nose surface can drag the bag back. "
        "Stiff servos hold the lowered shovel pose, "
        "the parked suction hardware is excluded from contact, and the chassis runs on a slide joint. "
        "The test covers a single rigid bag on the first layer with clear space ahead.",
        "",
        "## Rounded nose sensitivity",
        "",
        f"The upper run slopes from the same root height to an effective {C.sh_lip * 1000:g} mm outer diameter "
        "at the nose, including the wrapped belt. A joint constraint matches the curved surface speed to the "
        "translating strips. This model uses one full-width contact surface and a rigid bag.",
        "",
        "| Floor μ | Belt μ | Ideal final error (mm) | Rounded before retreat (mm) | "
        "Rounded final error (mm) | Rounded lands upright | Rounded pass |",
        "|---|---|---|---|---|---|---|",
    ]
    for ideal, rounded in zip(grid, rounded_grid):
        rows.append(
            f"| {rounded['mu_floor']:.2f} | {rounded['mu_belt']:.2f} | {ideal['error']:.1f} | "
            f"{rounded['pre_mm']:.1f} | {rounded['error']:.1f} | "
            f"{'yes' if rounded['landed'] else 'no'} | {'yes' if rounded['passed'] else 'no'} |"
        )
    rows.append("")
    (OUT / "track_placement.md").write_text("\n".join(rows), encoding="utf-8", newline="\n")


def plot_results(log, sync_mm, locked_log, fixed_ramp_log):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    fig, (position, sync) = plt.subplots(2, 1, figsize=(7.2, 4.8), dpi=120, sharex=True)
    # Show the placement window, where millimetre-scale deviations are visible.
    after_approach = log[:, 0] >= RETREAT_START - C.t_set
    t = log[after_approach, 0] - RETREAT_START
    position.plot(t, log[after_approach, 2], label="Driven belt, bag Y")
    for comparison, style, label in ((locked_log, "--", "Locked belt"),
                                     (fixed_ramp_log, ":", "Driven belt with fixed ramp")):
        data = comparison[comparison[:, 0] >= RETREAT_START - C.t_set]
        position.plot(data[:, 0] - RETREAT_START, data[:, 2], style, label=label)
    position.set_yscale("symlog", linthresh=LANDING_TOLERANCE_MM)
    position.axhspan(-LANDING_TOLERANCE_MM, LANDING_TOLERANCE_MM, color="tab:green", alpha=0.1)
    position.set_ylabel("Y error (mm)")
    position.set_title("Nominal track-style placement")
    position.legend()
    during_retreat = log[:, 0] >= RETREAT_START
    sync.plot(log[during_retreat, 0] - RETREAT_START, sync_mm[during_retreat])
    sync.set_ylabel("Sync error (mm)")
    sync.set_xlabel("Time from start of retreat (s)")
    for ax in (position, sync):
        ax.axvline(0, color="grey", linewidth=0.8)
        ax.axvline(STROKE_TIME, color="grey", linewidth=0.8, linestyle=":")
        ax.grid(alpha=0.2)
    fig.tight_layout()
    fig.savefig(OUT / "track_placement.png")
    plt.close(fig)


def main():
    nominal, log, sync_mm = run(record=True)
    locked, locked_log, _ = run(driven=False)
    fixed_ramp, fixed_ramp_log, _ = run(fixed_ramp_friction=True)
    grid = []
    for floor_factor in SWEEP_FACTORS:
        for belt_factor in SWEEP_FACTORS:
            if floor_factor == belt_factor == 1.0:
                result = nominal
            else:
                result, _, _ = run(C.mu_bag * floor_factor, C.mu_belt * belt_factor)
            grid.append(result)
            print(f"floor μ {result['mu_floor']:.2f}, belt μ {result['mu_belt']:.2f}: "
                  f"{result['error']:.1f} mm final error, {'pass' if result['passed'] else 'fail'}")
    rounded_grid = [run(r["mu_floor"], r["mu_belt"], rounded_nose=True)[0] for r in grid]
    write_results(grid, nominal, locked, fixed_ramp, rounded_grid)
    plot_results(log, sync_mm, locked_log, fixed_ramp_log)


if __name__ == "__main__":
    main()
