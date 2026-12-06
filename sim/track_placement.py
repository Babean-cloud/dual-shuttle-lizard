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
ACCEL_TIME = PEAK_SPEED / C.a_c
RETREAT_START = 2 * C.t_set + STROKE_TIME
END_TIME = RETREAT_START + STROKE_TIME + C.t_set
GIF_FRAME_MS = 50


def stroke(t):
    """Distance and speed on a rest-to-rest stroke, using the design acceleration and speed."""
    if t <= 0:
        return 0.0, 0.0
    if t >= STROKE_TIME:
        return C.slice_d, 0.0
    if t < ACCEL_TIME:
        return C.a_c * t**2 / 2, C.a_c * t
    if t > STROKE_TIME - ACCEL_TIME:
        remaining = STROKE_TIME - t
        return C.slice_d - C.a_c * remaining**2 / 2, C.a_c * remaining
    return PEAK_SPEED * (t - ACCEL_TIME / 2), PEAK_SPEED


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


def run(mu_floor=C.mu_bag, mu_belt=C.mu_belt, *, driven=True, fixed_ramp_friction=False,
        rounded_nose=False, record=False):
    if fixed_ramp_friction and rounded_nose:
        raise ValueError("Choose either the fixed ramp or the rounded nose.")
    x = min(x for x in C.L1["xs"] if x > 0)
    y = B.YC + B.DY + C.clr + C.bag_L_avg / 2  # rear edge clears the shovel root
    bag_xml = B.bag_body("bag", x, y, C.L1["zb"] + C.sh_t,
                         size=(C.bag_w_avg, C.bag_L_avg, C.bag_h_max), m=C.bag_m_max)
    model = mujoco.MjModel.from_xml_string(
        B.robot_xml(bags=bag_xml, zb=C.L1["zbb"], driven_belt=True, rounded_nose=rounded_nose))
    data = mujoco.MjData(model)
    data.joint("cart_R").qpos[:] = x - C.stow_x
    data.joint("link_R").qpos[:] = -math.pi / 2
    data.joint("linklo_R").qpos[:] = -math.pi / 2
    data.joint("drop_R").qpos[:] = math.pi / 2
    data.actuator("level_R").ctrl[:] = data.joint("drop_R").qpos
    for name in ("cart_R", "link_R"):
        data.actuator(name).ctrl[:] = data.joint(name).qpos
    # This test holds the layer pose. Stiffer, damped numerical servos keep
    # the loaded shovel at that height while moving on the kinematic chassis.
    for name, damping in (("lift", 4500), ("link_R", 120)):
        servo = model.actuator(name)
        servo.gainprm[0] *= 10
        servo.biasprm[1] = -servo.gainprm[0]
        servo.biasprm[2] = -damping

    floor = model.geom("floor").id
    base_body = model.body("base").id
    bag = model.body("bag").id
    bag_geom = model.body_geomadr[bag]
    base = model.joint("base_y")
    plate = model.joint("belt_R")
    base_control = data.actuator("base_y").ctrl
    plate_control = data.actuator("belt_R").ctrl
    base_compensation = base.damping[0] / model.actuator("base_y").gainprm[0]
    plate_servo = model.actuator("belt_R")
    plate_compensation = -plate_servo.biasprm[2] / plate_servo.gainprm[0]
    tiles = B.belt_tiles(model)
    tiles_y = model.geom_pos[tiles, 1]
    half_pitch = model.geom_size[tiles.start, 1]
    tile_type = model.geom_contype[tiles.start]
    top_length = B.SLOPED_TOP_LENGTH if rounded_nose else C.sh_L
    horizontal_projection = math.cos(B.BELT_SLOPE) if rounded_nose else 1.0
    model.geom_friction[floor, 0] = mu_floor
    model.geom_friction[tiles, 0] = mu_belt
    # In the main test the strips define the release edge, with no sliding
    # face below them. The fixed unload ramp is a separate sensitivity run.
    nose = model.geom("nose_R")
    nose.friction[0] = mu_belt
    if not (fixed_ramp_friction or rounded_nose):
        nose.contype[:] = 0
        nose.rgba[3] = 0
    # The coarse boxes for the parked unloading hardware overlap the nominal bag envelope.
    # Exclude those proxies from the first-layer loading contact test.
    for name in ("puller_R", "arm_R", "pad_R"):
        body = model.body(name)
        geoms = slice(body.geomadr[0], body.geomadr[0] + body.geomnum[0])
        model.geom_contype[geoms] = 0

    rec = None
    if record:
        # The moving strips and the underlying shovel have coplanar render faces.
        model.geom("shovel_R").group[:] = 4
        view = camera(lookat=(x, y + C.slice_d / 2, C.bag_h_max / 2),
                      distance=2.65, azimuth=115, elevation=-25)
        rec = Recorder(model, cam=view)
        rec.opt.geomgroup[4] = 0

    target = np.array([x, y + C.slice_d])
    dt = model.opt.timestep
    log = []
    for k in range(math.ceil(END_TIME / dt)):
        t = data.time
        if t < RETREAT_START:
            distance, speed = stroke(t - C.t_set)
            base_control[0] = distance + base_compensation * speed
        else:
            distance, speed = stroke(t - RETREAT_START)
            base_control[0] = C.slice_d - distance - base_compensation * speed
            if driven:
                # Use measured base position so base-servo lag is not copied to the belt.
                travel = C.slice_d - data.qpos[base.qposadr[0]]
                compensation = -plate_compensation * data.qvel[base.dofadr[0]]
                plate_control[0] = np.clip((travel + compensation) / horizontal_projection, 0, C.slice_d)

        # Each strip contributes contact only while its centre is on the shovel.
        # The support boundary is resolved to half a strip at the nose.
        plate_y = data.qpos[plate.qposadr[0]]
        on_shovel = (0 <= tiles_y + plate_y) & (tiles_y + plate_y < top_length)
        model.geom_contype[tiles] = tile_type * on_shovel
        model.geom_rgba[tiles, 3] = on_shovel
        mujoco.mj_step(model, data)
        base_y = data.xpos[base_body, 1]
        log.append((t, *data.xpos[bag, :2], base_y, plate_y * horizontal_projection))
        if rec and k % max(1, round(GIF_FRAME_MS / (1000 * dt))) == 0:
            rec.snap(data)

    mujoco.mj_forward(model, data)
    log = np.asarray(log)
    retreat = log[:, 0] >= RETREAT_START
    final_mm = (data.xpos[bag, :2] - target) * 1000
    pre_mm = (log[retreat][0, 1:3] - target) * 1000
    drift_mm = np.linalg.norm(log[retreat, 1:3] - log[retreat][0, 1:3], axis=1) * 1000
    sync_mm = (log[:, 3] + log[:, 4] - C.slice_d) * 1000
    landed = touching(data, bag_geom) == {floor} and data.xmat[bag, 8] > math.cos(math.pi / 4)
    result = dict(mu_floor=mu_floor, mu_belt=mu_belt, pre_mm=np.linalg.norm(pre_mm), dx=final_mm[0],
                  dy=final_mm[1], error=np.linalg.norm(final_mm), drift=drift_mm.max(),
                  sync=np.abs(sync_mm[retreat]).max(), landed=landed, tile_mm=half_pitch * 2000)
    result["passed"] = landed and result["error"] <= LANDING_TOLERANCE_MM
    log[:, 1:3] = (log[:, 1:3] - target) * 1000
    if rec:
        rec.snap(data)
        rec.save_gif(ROOT / "docs" / "gifs" / "sim_track_placement.gif", ms=GIF_FRAME_MS)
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
