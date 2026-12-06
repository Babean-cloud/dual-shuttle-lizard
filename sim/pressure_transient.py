"""Track pressure during receiving and loaded third-layer lateral motion.

    python -I sim/pressure_transient.py
"""
import math
import pathlib
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from floor_pressure import C, G, OUT, build, mass_geoms  # noqa: E402

STEPS = (0.001, 0.0005)
SETTLE = 1.0
SMOOTH_TIME = 0.020
SUPPORT_THRESHOLD = 0.9 * C.sup_frac
SEATED_SPEED = 0.010
FEED_TIME = C.bag_L_avg / C.v_rcv
END_TIME = 3.0
RECEIVING_MODES = (
    "guarded", "suspended", "bypassed", "support lost", "hard stop",
    "lift requests guarded", "post-transfer lift bypassed", "shimmed hard stop",
)
SKID_TRIAL = 0.001  # downward extension of the floor contact proxy (m)
SLOW_LATERAL_ACCELERATION = 0.4  # sensitivity input (m/s²)


def design_case(prefix):
    return next(case for name, case, _ in C.cases if name.startswith(prefix))


def single_shovel(case, config):
    fixed_count = len(C.masses({**case, "sh": []}))
    return C.masses({**case, "sh": [config]})[fixed_count:]


def motion(t, start, end, duration):
    u = float(np.clip(t / duration, 0.0, 1.0))
    distance = end - start
    return (
        start + distance * u**3 * (10 - 15 * u + 6 * u**2),
        distance * 30 * u**2 * (1 - u)**2 / duration,
        distance * 60 * u * (1 - u) * (1 - 2 * u) / duration**2,
    )


def servo(d, joint, mass, target, gravity=0.0):
    q, v = target[:2]
    return mass * (gravity + target[2] + 900 * (q - d.qpos[joint.qposadr[0]])
                   + 60 * (v - d.qvel[joint.dofadr[0]]))


def ground_forces(d, pad_start, pad_count, shoe):
    geoms = d.contact.geom
    addresses = d.contact.efc_address
    grounded = (addresses >= 0) & (geoms[:, 0] == 0)  # world plane is the first geom
    other = geoms[grounded, 1]
    # The first row of each elliptic contact is the normal constraint.
    normal = d.efc_force[addresses[grounded]]
    on_track = (other >= pad_start) & (other < pad_start + pad_count)
    per_cell = np.bincount(other[on_track] - pad_start, weights=normal[on_track], minlength=pad_count)
    shoe_force = float(normal[other == shoe].sum())
    return float(per_cell.max()), shoe_force


def waiting_lift_permitted(incoming_load, support_release_authorized):
    """Apply while the loaded waiting shovel supplies support for centre receiving."""
    return incoming_load >= 1.0 and support_release_authorized


def trace_receiving(mode, dt):
    case = design_case("中线接件（规则失效）")
    center_config, waiting_config = case["sh"]
    center_bag = np.asarray(single_shovel(case, center_config)[-1])
    waiting_x = waiting_config[0]
    waiting_parts = np.asarray(single_shovel(case, waiting_config)[-2:])  # shovel and bag
    waiting_mass = waiting_parts[:, 0].sum()
    waiting_weight = waiting_mass * G
    upper_bottom = case["zbb"] + C.sh_up_dz
    reaction_y = np.average(waiting_parts[:, 2], weights=waiting_parts[:, 0])
    origin = np.array([waiting_x, reaction_y, upper_bottom])
    waiting_parts[:, 1:] -= origin
    fixed = C.masses({**case, "sh": [(0, 0, center_config[2]), waiting_config]})[:-2]
    # A frictionless shoe applies the vertical floor reaction at the centroid of
    # the weight removed by sup_frac in the analytic model.
    limited = mode in ("hard stop", "shimmed hard stop")
    hard_stop = f' limited="true" range="{-C.drp} 0.02" solreflimit="0.002 1"' if limited else ""
    skid_extension = SKID_TRIAL if mode == "shimmed hard stop" else 0.0
    moving = f"""
    <body name="waiting" pos="{waiting_x} {reaction_y} {upper_bottom}">
      <joint name="waiting_z" type="slide" axis="0 0 1"{hard_stop}/>
      <geom name="shoe" type="sphere" size="0.025" pos="0 0 {0.025 - skid_extension}" mass="0" condim="1"
            contype="2" conaffinity="1"/>
      {mass_geoms(waiting_parts)}
    </body>"""
    m, cells, area = build(fixed, moving_parts=moving, timestep=dt)
    d = mujoco.MjData(m)
    joint = m.joint("waiting_z")
    dof = joint.dofadr[0]
    pos = joint.qposadr[0]
    robot = m.body("robot").id
    pad0 = m.geom("pad0").id
    shoe = m.geom("shoe").id
    supported = 0.0
    seated_for = 0.0
    feed = 0.0
    touched = False
    raise_t = None
    feed_completed_at = None
    early_request_sent = False
    post_request_sent = False
    lift_rejections = 0
    records = []
    settle_steps = round(SETTLE / dt)
    for step in range(-settle_steps, round(END_TIME / dt)):
        t = step * dt
        request_lift = False
        if not early_request_sent and feed >= 0.5 and mode in ("support lost", "lift requests guarded"):
            request_lift = early_request_sent = True
        if (not post_request_sent and feed_completed_at is not None and t >= feed_completed_at + C.t_set
                and mode in ("lift requests guarded", "post-transfer lift bypassed")):
            request_lift = post_request_sent = True
        if request_lift:
            # Both loaded shovels stay in the receiving pose in these tests.
            # No next pose has been cleared to take over the support.
            support_release_authorized = False
            fault_bypass = mode in ("support lost", "post-transfer lift bypassed")
            if fault_bypass or waiting_lift_permitted(feed, support_release_authorized):
                raise_t, raise_q = t, d.qpos[pos]
            else:
                lift_rejections += 1
        if raise_t is not None:
            target = motion(t - raise_t, raise_q, 0.0, C.t_drp)
            force = servo(d, joint, waiting_mass, target, G)
        elif mode in ("suspended", "bypassed") or t < 0.0:
            force = servo(d, joint, waiting_mass, (0.0, 0.0, 0.0), G)
        elif touched:
            # The assumed seating force reproduces the analytic load sharing
            # after touchdown. Damping lets the shoe settle against the floor.
            force = (1 - C.sup_frac) * waiting_weight - 35 * waiting_mass * d.qvel[dof]
        else:
            if t <= C.t_drp or limited:
                target = motion(t, 0.0, -C.drp, C.t_drp)
            else:
                target = motion(t - C.t_drp, -C.drp, -C.drp - C.lip_gap, C.t_set)
            force = servo(d, joint, waiting_mass, target, G)

        bearing = (d.qpos[pos] <= -C.drp + C.lip_gap and abs(d.qvel[dof]) <= SEATED_SPEED
                   and supported >= SUPPORT_THRESHOLD * waiting_weight)
        seated_for = seated_for + dt if bearing else 0.0
        feeding = t >= 0 and feed < 1.0 and (mode == "bypassed" or seated_for >= C.t_set)
        if feeding:
            feed = min(1.0, feed + dt / FEED_TIME)
            if feed == 1.0:
                feed_completed_at = t

        d.qfrc_applied[:] = 0
        d.qfrc_applied[dof] = force
        if feed:
            # Ramp in the incoming weight at its final centre-of-mass location.
            # The upstream conveyor still bears the remaining fraction.
            point = d.xpos[robot] + d.xmat[robot].reshape(3, 3) @ center_bag[1:]
            mujoco.mj_applyFT(m, d, (0, 0, -feed * center_bag[0] * G), (0, 0, 0),
                              point, robot, d.qfrc_applied)
        mujoco.mj_step(m, d)
        peak, supported = ground_forces(d, pad0, len(cells), shoe)
        touched = touched or supported > 0.02 * waiting_weight
        if t >= 0:
            records.append((t, peak / (G * area), supported / waiting_weight, feed, feeding,
                            lift_rejections, raise_t is not None))
    return np.asarray(records)


def trace_lateral(dt, acceleration=C.aX):
    case = design_case("成对不对称")
    outer, inner = case["sh"]
    inner_x = inner[0]
    moving_mass = np.asarray(single_shovel(case, inner))
    moving_mass[:, 1] -= inner_x
    fixed = C.masses({**case, "sh": [outer]})
    moving = f"""
    <body name="cart" pos="{inner_x} 0 0">
      <joint name="cart_x" type="slide" axis="1 0 0"/>
      {mass_geoms(moving_mass)}
    </body>"""
    m, cells, area = build(fixed, moving_parts=moving, timestep=dt)
    d = mujoco.MjData(m)
    joint = m.joint("cart_x")
    pad0 = m.geom("pad0").id
    d.qpos[joint.qposadr[0]] = -C.pair_tol
    travel_time = max(1.875 * C.pair_tol / C.vX, math.sqrt(10 * C.pair_tol / (math.sqrt(3) * acceleration)))
    mass = m.body("cart").mass[0]
    records = []
    for step in range(-round(SETTLE / dt), round((travel_time + 0.5) / dt)):
        t = step * dt
        target = motion(t, -C.pair_tol, 0.0, travel_time)
        d.qfrc_applied[joint.dofadr[0]] = servo(d, joint, mass, target)
        mujoco.mj_step(m, d)
        if t >= 0:
            peak, _ = ground_forces(d, pad0, len(cells), shoe=-1)
            records.append((t, peak / (G * area)))
    return np.asarray(records)


def summarize(trace, dt):
    time, pressure = trace[:, :2].T
    points = round(SMOOTH_TIME / dt)
    mean = np.convolve(pressure, np.full(points, 1 / points), mode="valid")
    return pressure.max(), mean.max(), dt * (pressure > C.floor_lim).sum(), pressure[time >= time[-1] - 0.2].mean()


def write_results(runs):
    rows = [
        "# Transient track pressure and receiving interlock",
        "",
        "The free chassis uses the same track cells, masses and floor stiffness as the static cross-check. "
        "The waiting shovel and its bag are a vertically guided mass with one normal floor contact at their "
        "combined centre in plan. On contact the actuator transitions to the support share used in the analytic model. "
        "There is a short seating search of up to the design lip gap after nominal lowering. "
        "A hard-stop comparison limits travel to the nominal stroke and omits the seating search. "
        f"Its shimmed variant lowers the contact proxy by {SKID_TRIAL * 1000:g} mm. "
        "The selected dimension is a simulation input. The required CAD setting depends on the assembly gap. "
        "Floor unevenness, pad stiffness and the four-bar arc are outside this model.",
        "",
        "The centre bag enters as a linearly increasing vertical load at its final centre over one receiving belt "
        "stroke. This omits transfer impact and relative bag motion. The interlock model uses a near-bottom position, "
        f"a speed of at most {SEATED_SPEED * 1000:g} mm/s and a floor reaction of at least "
        f"{SUPPORT_THRESHOLD:.0%} of the waiting shovel-plus-bag weight, held for {C.t_set:g} s. "
        "It stops further loading on loss of those conditions. The support-loss test retracts the waiting "
        "shovel halfway through load transfer. The load already transferred remains on the centre shovel. "
        "The thresholds are simulation settings.",
        "",
        "A separate lift guard rejects calls to raise the waiting shovel while receiving and while the "
        "machine still relies on its support. A request is rejected immediately and is not queued. "
        "The tests request lift halfway through feeding and again after feeding and the settle interval, "
        "with both bags still in the receiving pose. A fault comparison bypasses the lift guard after feeding. "
        "A subsequent pose and its release permission are outside these tests.",
        "",
        f"The third-layer test moves one loaded cart inwards by {C.pair_tol * 1000:g} mm while the other stays "
        f"outboard. The smooth motion is limited to {C.aX:g} m/s² in the design-speed run and "
        f"{SLOW_LATERAL_ACCELERATION:g} m/s² in the sensitivity run.",
        "",
        f"The peak above {C.floor_lim:g} kg/m² and its cumulative duration refer to the existing track-cell "
        "area convention. The rolling mean shows the scale of short peaks. [O4] does not define a transient "
        "averaging convention.",
        "",
        "| Scenario | Time step (ms) | Raw peak (kg/m²) | Peak over 20 ms (kg/m²) | "
        "Total above limit (ms) | Final mean (kg/m²) | First admit (s) | Final support | Incoming load | "
        "Lift rejects | Lift start (s) |",
        "|---|---|---|---|---|---|---|---|---|---|---|",
    ]
    names = {
        "guarded": "Receiving, normal support",
        "suspended": "Receiving, suspended with guard",
        "bypassed": "Receiving, suspended with guard bypassed",
        "support lost": "Receiving, support lost mid-transfer",
        "hard stop": "Receiving, hard stop at nominal stroke",
        "lift requests guarded": "Receiving, lift requests interlocked",
        "post-transfer lift bypassed": "Receiving, forced lift after transfer",
        "shimmed hard stop": f"Receiving, hard stop with {SKID_TRIAL * 1000:g} mm skid extension",
        "lateral": "Third layer, asymmetric lateral shift",
        "lateral slow": "Third layer, slower lateral shift",
    }
    for name, dt, trace in runs:
        raw, mean, exceed, end = summarize(trace, dt)
        admitted, support, load, rejects, raised = ("—",) * 5
        if trace.shape[1] > 2:
            times = trace[trace[:, 4] > 0, 0]
            admitted = f"{times[0]:.3f}" if times.size else "blocked"
            support = f"{trace[trace[:, 0] >= trace[-1, 0] - 0.2, 2].mean():.0%}"
            load = f"{trace[-1, 3]:.0%}"
            rejects = f"{trace[-1, 5]:.0f}"
            starts = trace[trace[:, 6] > 0, 0]
            raised = f"{starts[0]:.3f}" if starts.size else "—"
        rows.append(f"| {names[name]} | {dt * 1000:g} | {raw:.1f} | {mean:.1f} | "
                    f"{exceed * 1000:.1f} | {end:.1f} | {admitted} | {support} | {load} | {rejects} | {raised} |")
    (OUT / "pressure_transient.md").write_text("\n".join(rows) + "\n", encoding="utf-8")


def plot_results(runs):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    labels = {
        "guarded": "Normal support",
        "suspended": "Suspended, interlocked",
        "bypassed": "Suspended, bypassed",
        "support lost": "Support lost",
        "hard stop": "Hard stop",
        "lift requests guarded": "Lift requests blocked",
        "post-transfer lift bypassed": "Forced lift after transfer",
        "shimmed hard stop": f"Hard stop with {SKID_TRIAL * 1000:g} mm extension",
    }
    fig, axes = plt.subplots(3, 1, figsize=(9, 7.5), layout="constrained")
    colors = ["tab:green", "tab:blue", "tab:red", "tab:orange", "tab:purple", "tab:green", "tab:brown", "tab:cyan"]
    for name, dt, trace in runs:
        if name.startswith("lateral"):
            axes[2].plot(trace[:, 0], trace[:, 1], label=f"{dt * 1000:g} ms, {name.removeprefix('lateral').strip() or 'nominal'}")
        elif dt == min(STEPS):
            color = colors[RECEIVING_MODES.index(name)]
            if name != "lift requests guarded":  # same pressure trace as normal support
                axes[0].plot(trace[:, 0], trace[:, 1], label=labels[name], color=color)
            if name == "lift requests guarded":
                rejected = np.diff(trace[:, 5], prepend=0) > 0
                axes[0].plot(trace[rejected, 0], trace[rejected, 1], "x", color=color, label=labels[name])
            if name in ("guarded", "support lost", "hard stop"):
                axes[1].plot(trace[:, 0], trace[:, 2] * 100, "--", color=color, label=labels[name] + ": support")
                axes[1].plot(trace[:, 0], trace[:, 3] * 100, color=color, label=labels[name] + ": incoming")
    for ax in (axes[0], axes[2]):
        ax.axhline(C.floor_lim, color="0.35", linestyle=":", label="Pressure limit")
        ax.set_ylabel("Peak cell (kg/m²)")
    axes[0].set_title("Centre receiving")
    axes[1].set_ylabel("Weight share (%)")
    axes[1].set_xlabel("Time from receiving request (s)")
    axes[2].set_title("Third-layer paired lateral shift")
    axes[2].set_xlabel("Time from start of lateral shift (s)")
    for ax in axes:
        ax.grid(alpha=0.2)
        ax.legend(loc="best", fontsize=8, ncol=2)
    fig.savefig(OUT / "pressure_transient.png", dpi=140)
    plt.close(fig)


def main():
    runs = []
    for dt in STEPS:
        for name in RECEIVING_MODES:
            runs.append((name, dt, trace_receiving(name, dt)))
        runs.append(("lateral", dt, trace_lateral(dt)))
        runs.append(("lateral slow", dt, trace_lateral(dt, SLOW_LATERAL_ACCELERATION)))
    write_results(runs)
    plot_results(runs)
    print(OUT / "pressure_transient.md")


if __name__ == "__main__":
    main()
