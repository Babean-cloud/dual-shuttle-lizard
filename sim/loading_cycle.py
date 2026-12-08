"""Baseline for one first-layer pair, from centre receiving back to ready.

    python -I sim/loading_cycle.py
"""
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass, replace
import argparse
import math
import pathlib
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from floor_pressure import C, G, OUT, ROOT, build, mass_geoms  # noqa: E402
from pressure_transient import (  # noqa: E402
    FEED_TIME, SEATING_ALLOWANCE, ground_forces, motion, servo, trace_receiving,
    waiting_lift_permitted,
)
import track_placement as placement  # noqa: E402

PRESSURE_STEP = 0.010
CONTACT_STEP = 0.001
TARGET_X = min(x for x in C.L1["xs"] if x > 0)
CLEAR_DROP = -C.drp + C.lip_gap
WAIT_DROP = -C.drp - C.cad_wait_gap
RELEASE_TAKEUP = C.t_drp
CART_BODY_FRACTIONS = np.array([0.0, 0.5, 1.0, 1.0])


@dataclass(frozen=True)
class Shovel:
    x: float
    drop: float = 0.0
    load: float = 0.0
    support: float = 0.0


@dataclass(frozen=True)
class Pose:
    beam: float
    a: Shovel
    b: Shovel


@dataclass(frozen=True)
class Stage:
    name: str
    samples: np.ndarray
    source: str
    skid_pressure: np.ndarray | None = None


@dataclass(frozen=True)
class PlacementCondition:
    acceleration: float = C.a_c
    skid_share: float = 0.0
    floor_friction: float = C.mu_bag
    belt_friction: float = C.mu_belt
    skid_friction: float = 0.10
    timestep: float = CONTACT_STEP
    skid_contact_time: float = placement.SKID_CONTACT_TIME


BASELINE = PlacementCondition(acceleration=0.7, skid_share=0.20, timestep=0.0005)


@dataclass(frozen=True)
class PlacementTrial:
    condition: PlacementCondition
    stages: list
    bags: dict
    seated: bool
    cleared: bool
    seat_force: float

    @property
    def track_peak(self):
        return max(stage.samples[:, 1].max() for stage in self.stages)

    @property
    def skid_peak(self):
        return max((stage.skid_pressure.max() for stage in self.stages if stage.skid_pressure is not None), default=0.0)

    @property
    def max_error(self):
        return max(np.linalg.norm(error) for error, _ in self.bags.values())

    @property
    def landed(self):
        return self.max_error <= placement.LANDING_TOLERANCE_MM and all(landed for _, landed in self.bags.values())

    @property
    def passed(self):
        return self.seated and self.cleared and self.landed and max(self.track_peak, self.skid_peak) <= C.floor_lim


def travel_time(distance, speed, acceleration):
    """Quintic move with peak speed and acceleration bounded by the supplied limits."""
    distance = abs(distance)
    return max(1.875 * distance / speed, math.sqrt(10 * distance / (math.sqrt(3) * acceleration)))


def fixed_masses(beam):
    return np.asarray(C.masses(dict(zbb=beam, sh=[])))


def shovel_masses(beam, shovel):
    masses = np.asarray(C.masses(dict(zbb=beam, sh=[(shovel.x, 1, "上位")]))[-4:])
    masses[:, 3] += CART_BODY_FRACTIONS * shovel.drop
    masses[-1, 0] *= shovel.load
    return masses


def pressure_from_reactions(normal, first_x, first_y):
    if normal <= 0:
        return math.inf
    return C.pressure([(normal / G, first_x / normal, first_y / normal, 0.0)])[1]


def pressure_at(pose, beam_acc=0.0, shovel_acc=((0.0, 0.0), (0.0, 0.0))):
    """Footprint estimate with vertical, lateral and pitch load transfer from the trajectory."""
    fixed = fixed_masses(pose.beam)
    beam_follow = fixed_masses(pose.beam + 1)[:, 3] - fixed[:, 3]
    vertical = fixed[:, 0] * (G + beam_follow * beam_acc)
    normal = vertical.sum()
    first_x = fixed[:, 1] @ vertical
    first_y = fixed[:, 2] @ vertical
    for shovel, (ax, az) in zip((pose.a, pose.b), shovel_acc):
        masses = shovel_masses(pose.beam, shovel)
        m, x, y, z = masses.T
        floor = m * G * shovel.support * (CART_BODY_FRACTIONS == 1)
        vertical = m * (G + beam_acc + CART_BODY_FRACTIONS * az) - floor
        normal += vertical.sum()
        first_x += x @ vertical - (m * z).sum() * ax
        first_y += y @ vertical
    return pressure_from_reactions(normal, first_x, first_y)


def estimated_stage(name, start, end, duration, *, settle=0.0, feed_first=False):
    samples = []
    for t in np.linspace(0.0, duration + settle, math.ceil((duration + settle) / PRESSURE_STEP) + 1):
        beam, _, beam_acc = motion(t, start.beam, end.beam, duration)
        shovels, accelerations = [], []
        for initial, final in ((start.a, end.a), (start.b, end.b)):
            x, _, ax = motion(t, initial.x, final.x, duration)
            z, _, az = motion(t, initial.drop, final.drop, duration)
            fraction = min(t / duration, 1.0)
            load = initial.load + fraction * (final.load - initial.load) if feed_first else final.load
            shovels.append(Shovel(x, z, load, final.support))
            accelerations.append((ax, az))
        samples.append((t, pressure_at(Pose(beam, *shovels), beam_acc, accelerations)))
    return Stage(name, np.asarray(samples), "Load and inertia estimate")


def release_stage(a, b):
    """Test a gentle support release after A moves away from the centre."""
    beam = C.zb_rcv
    fixed = np.vstack((fixed_masses(beam), shovel_masses(beam, a), shovel_masses(beam, b)[:2]))
    slider_mass = shovel_masses(beam, replace(b, drop=0.0))[-2:].copy()
    reaction_y = np.average(slider_mass[:, 2], weights=slider_mass[:, 0])
    upper_bottom = beam + C.sh_up_dz
    slider_mass[:, 1:] -= (b.x, reaction_y, upper_bottom)
    moving = f"""
    <body name="waiting" pos="{b.x} {reaction_y} {upper_bottom}">
      <joint name="waiting_z" type="slide" axis="0 0 1" limited="true"
             range="{-C.drp - SEATING_ALLOWANCE} 0.02" solreflimit="0.002 1"/>
      <geom name="shoe" type="sphere" size="0.025" pos="0 0 {0.025 + C.cad_wait_gap}"
            mass="0" condim="1" contype="2" conaffinity="1"/>
      {mass_geoms(slider_mass)}
    </body>"""
    model, cells, area = build(fixed, moving_parts=moving, timestep=CONTACT_STEP)
    data = mujoco.MjData(model)
    joint = model.joint("waiting_z")
    pos, dof = joint.qposadr[0], joint.dofadr[0]
    data.qpos[pos] = WAIT_DROP
    pad, shoe = model.geom("pad0").id, model.geom("shoe").id
    mass = slider_mass[:, 0].sum()
    samples = []
    settle = 0.65
    end = RELEASE_TAKEUP + C.t_drp + C.t_set
    start = None
    for tick in range(-round(settle / CONTACT_STEP), round(end / CONTACT_STEP) + 1):
        t = tick * CONTACT_STEP
        if t < RELEASE_TAKEUP:
            transfer, _, _ = motion(t, 0.0, C.sup_frac, RELEASE_TAKEUP)
            data.qfrc_applied[dof] = mass * (G * (1 - C.sup_frac + transfer) - 35 * data.qvel[dof])
        else:
            if start is None:
                start = data.qpos[pos]
            target = motion(t - RELEASE_TAKEUP, start, CLEAR_DROP, C.t_drp)
            data.qfrc_applied[dof] = servo(data, joint, mass, target, G)
        mujoco.mj_step(model, data)
        if t >= 0:
            peak, support = ground_forces(data, pad, len(cells), shoe)
            samples.append((t, peak / (G * area), support / (mass * G), data.qpos[pos]))
    trace = np.asarray(samples)
    verified = (trace[0, 2] >= 0.9 * C.sup_frac and trace[-1, 2] < 0.01
                and abs(trace[-1, 3] - CLEAR_DROP) < 0.001 and trace[:, 1].max() <= C.floor_lim)
    return Stage("Transfer support and lift B just clear", trace[:, :2], "MuJoCo track contacts"), verified


def placement_stages(work, condition=PlacementCondition(), *, record_path=None):
    result, _, _ = placement.run(condition.floor_friction, condition.belt_friction,
                                 rounded_nose=True, paired=True, acceleration=condition.acceleration,
                                 skid_share=condition.skid_share, skid_friction=condition.skid_friction,
                                 timestep=condition.timestep, skid_contact_time=condition.skid_contact_time,
                                 record_path=record_path)
    tare = np.vstack((fixed_masses(work.beam), shovel_masses(work.beam, replace(work.a, load=0.0)),
                     shovel_masses(work.beam, replace(work.b, load=0.0))))
    m, x, y, z = tare.T
    rows = []
    for t, ay, _, _, fz, tx, ty, _, skid_peak, _ in result["wrench_samples"]:
        # The placement solver settles its prepared initial bag contacts before the approach.
        if t < result["warmup"] - 1e-8:
            continue
        p = pressure_from_reactions(m.sum() * G - fz, G * (m @ x) + ty,
                                    G * (m @ y) - tx - ay * (m @ z))
        rows.append((t, p, skid_peak))
    trace = np.asarray(rows)
    approach_start = result["approach_start"]
    retreat_start = result["retreat_start"]
    end_time = result["end_time"]
    segments = [("Advance with both bags", approach_start, retreat_start),
                ("Retreat and lay both bags", retreat_start, end_time)]
    if condition.skid_share:
        segments.insert(0, ("Seat both sliding skids", result["warmup"], approach_start))
        segments.append(("Lift empty skids clear", end_time, result["sim_end"]))
    stages = []
    for name, start, stop in segments:
        rows = trace[(trace[:, 0] >= start - 1e-8) & (trace[:, 0] < stop - 1e-8)].copy()
        rows = np.vstack(([start, *rows[0, 1:]], rows, [stop, *rows[-1, 1:]]))
        rows[:, 0] -= start
        stages.append(Stage(name, rows[:, :2], "MuJoCo contacts + footprint estimate", rows[:, 2]))
    preload = result["wrench_samples"][:, 0] < approach_start
    preload &= result["wrench_samples"][:, 0] >= approach_start - 0.05
    seat_force = float(result["wrench_samples"][preload, -1].mean())
    return PlacementTrial(condition, stages, result["bags"], result["seated"], result["cleared"], seat_force)


def first_layer_work_pose():
    return Pose(C.L1["zbb"], Shovel(TARGET_X, -C.drp, 1), Shovel(-TARGET_X, -C.drp, 1))


def run(trial=None):
    stages = []
    ready = Pose(C.zb_rcv, Shovel(C.wait_x), Shovel(0))
    first = replace(ready, b=replace(ready.b, load=1))
    stages.append(estimated_stage("Receive first bag on B", ready, first, FEED_TIME, settle=C.t_set, feed_first=True))
    indexed = Pose(C.zb_rcv, Shovel(0), Shovel(-C.wait_x, load=1))
    stages.append(estimated_stage("Move B aside and bring A to centre", first, indexed,
                                  travel_time(C.wait_x, C.vX, C.aX), settle=C.t_set))
    receiving = trace_receiving("guarded", CONTACT_STEP)
    full = np.flatnonzero(receiving[:, 3] >= 1.0)
    end = min(len(receiving), full[0] + round(C.t_set / CONTACT_STEP) + 1) if len(full) else len(receiving)
    stages.append(Stage("Seat B and receive second bag on A", receiving[:end, :2], "MuJoCo track contacts"))
    if not len(full) or stages[-1].samples[:, 1].max() > C.floor_lim:
        return stages, {}, "Second bag blocked or over pressure limit"
    loaded = Pose(C.zb_rcv, Shovel(0, load=1), Shovel(-C.wait_x, WAIT_DROP, 1, C.sup_frac))
    side = replace(loaded, a=replace(loaded.a, x=TARGET_X))
    staged = replace(side, a=replace(side.a, drop=CLEAR_DROP))
    stages.append(estimated_stage("Move A outward while B supports", loaded, side,
                                  travel_time(TARGET_X, C.vX, C.aX)))
    stages.append(estimated_stage("Lower A to first-layer clearance", side, staged,
                                  max(C.t_drp, travel_time(CLEAR_DROP, C.vZ, C.aZ)), settle=C.t_set))
    released = replace(staged, b=replace(staged.b, drop=CLEAR_DROP, support=0))
    unload_allowed = abs(staged.a.x + staged.b.x) <= C.pair_tol and pressure_at(released) <= C.floor_lim
    if not waiting_lift_permitted(receiving[full[0], 3], unload_allowed):
        return stages, {}, "Lift guard blocked the predicted release pose"
    release, verified = release_stage(staged.a, staged.b)
    stages.append(release)
    if not verified:
        return stages, {}, "Measured support release failed the contact or pressure check"
    work = first_layer_work_pose()
    stages.append(estimated_stage("Set both shovels to the working pose", released, work, C.t_drp))
    trial = placement_stages(work) if trial is None else trial
    stages.extend(trial.stages)
    if not trial.seated or not trial.cleared:
        return stages, trial.bags, "Skids missed the support or clearance criterion"
    if not trial.landed:
        return stages, trial.bags, "Placement missed the landing criterion"
    empty = replace(work, a=replace(work.a, load=0), b=replace(work.b, load=0))
    next_ready = Pose(C.zb_rcv, Shovel(0), Shovel(-C.wait_x))
    stages.append(estimated_stage("Return empty shovels to receiving", empty, next_ready,
                                  max(C.t_drp, travel_time(TARGET_X, C.vX, C.aX)), settle=C.t_set))
    return stages, trial.bags, "Returned to receiving with the opposite shovel at centre"


def write_results(stages, bags, outcome, selected, sensitivity):
    elapsed = sum(stage.samples[-1, 0] for stage in stages)
    failing = [stage.name for stage in stages
               if stage.samples[:, 1].max() > C.floor_lim
               or (stage.skid_pressure is not None and stage.skid_pressure.max() > C.floor_lim)]
    pressure_outcome = "Above limit during " + ", ".join(failing) if failing else "Within limit in recorded stages"
    setting = selected.condition
    rows = [
        "# First-layer two-bag loading baseline",
        "",
        f"**Motion** — {outcome}. Simulated elapsed time {elapsed:.2f} s.",
        f"**Pressure screen** — {pressure_outcome}.",
        "",
        f"The selected trial uses {setting.acceleration:g} m/s² chassis acceleration, "
        f"a {setting.skid_share:.0%} skid load-share command, and a {setting.skid_friction:g} skid-floor friction coefficient. "
        f"The model measures {selected.seat_force:.0f} N total skid support just before starting the chassis. "
        f"The numerical skid contact time is {setting.skid_contact_time * 1000:g} ms.",
        "",
        "B receives first, moves aside and takes support from the floor. A then receives at centre, "
        "moves to the opposite side and lowers while B remains supported. The candidate releases B "
        "by gradually taking up its weight, followed by a short lift. Both bags are then placed together "
        "and the empty shovels go back to a mirrored receiving pose.",
        "",
        "The schedule joins reduced models at matched commanded poses. The first handoff is a linear load ramp. "
        "The second handoff and B's release use the track-contact model. Other moves use the design footprint "
        "and prescribed motion with inertial load transfer. During placement the rounded-nose contact model "
        "provides bag and skid forces and moments for the footprint estimate. The model holds the chassis on a "
        "longitudinal slide. It represents each existing bottom plate with a 4 × 5 array of compliant contact "
        "samples. The skid pressure divides each cell's simulated normal force by its share of the plate area. "
        "Pad stiffness, friction and contact area are trial assumptions, and the footprint estimates omit chassis rocking. "
        "Both bags are initialized on their belts at the "
        "placement handoff. Upstream conveyor timing, physical loading impact, parked suction hardware clearances, "
        "and layers two and three are outside this run.",
        "",
        "| Stage | Time (s) | Track peak (kg/m²) | Skid peak (kg/m²) | Time above limit (ms) | Pressure method |",
        "|---|---|---|---|---|---|",
    ]
    for stage in stages:
        times, values = stage.samples.T
        combined = values if stage.skid_pressure is None else np.maximum(values, stage.skid_pressure)
        over = np.diff(times) @ ((combined[:-1] > C.floor_lim) | (combined[1:] > C.floor_lim))
        skid_peak = "—" if stage.skid_pressure is None else f"{stage.skid_pressure.max():.1f}"
        rows.append(f"| {stage.name} | {times[-1]:.2f} | {values.max():.1f} | {skid_peak} | "
                    f"{over * 1000:.0f} | {stage.source} |")
    if bags:
        rows += ["", f"Placement criterion: upright on floor within {placement.LANDING_TOLERANCE_MM:g} mm.",
                 "", "| Shovel | X error (mm) | Y error (mm) | Upright on floor |", "|---|---|---|---|"]
        for side, (error, landed) in bags.items():
            rows.append(f"| {'A (right)' if side == 'R' else 'B (left)'} | {error[0]:+.1f} | {error[1]:+.1f} | "
                        f"{'yes' if landed else 'no'} |")
    if sensitivity:
        rows += [
            "",
            "### Placement limits",
            "",
            "Each trial starts with two loaded shovels. Pass requires both pressure peaks at or below the "
            "project limit, both bags upright within the placement tolerance, and established support and clear lift-off "
            "when the skids are used. The grid is a discrete sweep of simulated conditions.",
            "",
            "| Trial | Accel. (m/s²) | Target share | Floor / belt / skid μ | Contact time / step (ms) | "
            "Track peak (kg/m²) | Skid peak (kg/m²) | Worst error (mm) | Pass |",
            "|---|---|---|---|---|---|---|---|---|",
        ]
        for name, trial in sensitivity:
            s = trial.condition
            rows.append(f"| {name} | {s.acceleration:g} | {s.skid_share:.0%} | "
                        f"{s.floor_friction:g} / {s.belt_friction:g} / {s.skid_friction:g} | "
                        f"{s.skid_contact_time * 1000:g} / {s.timestep * 1000:g} | "
                        f"{trial.track_peak:.1f} | {trial.skid_peak:.1f} | "
                        f"{trial.max_error:.1f} | {'yes' if trial.passed else 'no'} |")
    (OUT / "loading_cycle.md").write_text("\n".join(rows) + "\n", encoding="utf-8")


def plot(stages):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    fig, ax = plt.subplots(figsize=(10, 4), layout="constrained")
    start = 0.0
    show_skid_label = True
    for index, stage in enumerate(stages, 1):
        time, pressure = stage.samples.T
        ax.plot(time + start, pressure, color="tab:blue", label="Tracks" if index == 1 else None)
        if stage.skid_pressure is not None:
            ax.plot(time + start, stage.skid_pressure, color="tab:orange",
                    label="Skids" if show_skid_label else None)
            show_skid_label = False
        ax.axvline(start, color="0.7", linewidth=0.7)
        ax.text(start + time[-1] / 2, 0.96, str(index), ha="center", va="top",
                transform=ax.get_xaxis_transform())
        start += time[-1]
    ax.axhline(C.floor_lim, color="tab:red", linestyle="--", label="Project limit")
    ax.set(xlabel="Elapsed time (s), stage order matches the results table",
           ylabel="Peak cell pressure (kg/m²)", title="First-layer two-bag loading")
    ax.grid(alpha=0.2)
    ax.legend(loc="lower left")
    fig.savefig(OUT / "loading_cycle.png", dpi=140)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--gif", action="store_true", help="render only the grounded paired-placement segment")
    args = parser.parse_args()
    work = first_layer_work_pose()
    if args.gif:
        path = ROOT / "docs" / "gifs" / "sim_loading_cycle_placement.gif"
        trial = placement_stages(work, BASELINE, record_path=path)
        if not trial.passed:
            raise RuntimeError("The recorded trial failed the baseline placement checks.")
        print(f"{path} ({trial.max_error:.1f} mm maximum landing error)")
        return
    setting = replace(BASELINE, timestep=CONTACT_STEP)
    cases = (
        ("Selected, finer step", BASELINE),
        ("Selected, nominal step", setting),
        ("Support 25%", replace(setting, skid_share=0.25)),
        ("Floating at design acceleration", PlacementCondition()),
        ("Low support", replace(setting, skid_share=0.10)),
        ("High support", replace(setting, skid_share=0.40)),
        ("Design acceleration", replace(setting, acceleration=C.a_c)),
        ("Low floor and belt grip", replace(setting, floor_friction=0.3, belt_friction=0.2)),
        ("High floor, low belt grip", replace(setting, floor_friction=0.9, belt_friction=0.2)),
        ("Low floor, high belt grip", replace(setting, floor_friction=0.3, belt_friction=0.6)),
        ("High floor and belt grip", replace(setting, floor_friction=0.9, belt_friction=0.6)),
        ("High skid drag", replace(setting, skid_friction=0.20)),
        ("Stiffer contact", replace(setting, skid_contact_time=0.025)),
    )

    def evaluate(case):
        name, condition = case
        trial = placement_stages(work, condition)
        print(f"{name}: tracks {trial.track_peak:.1f}, skids {trial.skid_peak:.1f} kg/m2, "
              f"error {trial.max_error:.1f} mm, {'pass' if trial.passed else 'fail'}", flush=True)
        return name, trial

    # Each trial owns its MuJoCo model and data.
    with ThreadPoolExecutor(max_workers=4) as executor:
        trials = list(executor.map(evaluate, cases))
    selected = trials[0][1]
    stages, bags, outcome = run(selected)
    write_results(stages, bags, outcome, selected, trials)
    plot(stages)
    print(outcome)
    print(OUT / "loading_cycle.md")


if __name__ == "__main__":
    main()
