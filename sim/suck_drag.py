"""Suck - drag - catch: dynamic test of the default unloading motion (design/B2_运动副.md J15–J17).

The right shovel sits in its lower position (layer 1, shovel bottom `lip_gap` above the floor). A bag stands
on the floor just beyond the shovel nose. The swing arm turns inward, the trolley presses the pad onto the
bag's front face, suction (MuJoCo adhesion actuator, same pull as check_b2: vac_p * pad area * vac_eff)
switches on, the trolley drags back by pul_L, suction switches off and the arm parks.

    python -I sim/suck_drag.py            (conda env with mujoco, numpy, matplotlib, pillow)

Writes sim/results/suck_drag.md, suck_drag.png and docs/gifs/sim_suck_drag.gif.
Simplifications: the belt is not driven (a real belt would take the bag further back after release);
the nose roller + thin lip is a short ramp; the bag is a rigid box.
"""
import math
import pathlib
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from design_link import C, OUT, ROOT  # noqa: E402
import b2_model as B  # noqa: E402
from render import Recorder, camera  # noqa: E402

CART = 0.25                                       # right cart moved out by this much: shovel centre at x = stow_x + CART
BAG = (0.45, 0.70, 0.33)                          # width, length (along Y), height; length along Y as bags arrive
T_END = 5.0


def schedule(t):
    """Control targets for (arm_R, puller_R, suck_R) at time t."""
    def ramp(t0, t1, a, b):
        if t <= t0:
            return a
        if t >= t1:
            return b
        u = (t - t0) / (t1 - t0)
        return a + (b - a) * (0.5 - 0.5 * math.cos(math.pi * u))
    arm = ramp(0.4, 1.2, 0.0, -math.pi / 2) if t < 4.3 else ramp(4.3, 5.0, -math.pi / 2, 0.0)
    pul = ramp(1.2, 1.8, 0.0, 0.10) if t < 2.0 else ramp(2.0, 4.0, 0.10, -C.pul_L)
    suck = 1.0 if 1.8 <= t < 4.0 else 0.0
    return arm, pul, suck


def setup(mu_floor, bag_mass, *, rounded_nose=False):
    zb = C.L1["zbb"]                              # layer-1 beam height: lower position puts the shovel on the floor
    tip = B.YC + B.DY + C.sh_L
    y_front = tip + B.NOSE + 0.003                # just beyond the nose ramp
    x = C.stow_x + CART
    bag = B.bag_body("bag", x, y_front + BAG[1] / 2, 0.0, size=BAG, m=bag_mass)
    xml = B.robot_xml(bags=bag, zb=zb, rounded_nose=rounded_nose)
    m = mujoco.MjModel.from_xml_string(xml)
    m.geom_friction[mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_GEOM, "floor"), 0] = mu_floor
    if rounded_nose:
        # Keep the belt stopped during this comparison, as in the fixed-ramp baseline.
        tiles = B.belt_tiles(m)
        on_shovel = m.geom_pos[tiles, 1] >= 0
        m.geom_contype[tiles] *= on_shovel
        m.geom_rgba[tiles, 3] = on_shovel
    d = mujoco.MjData(m)
    q = lambda name: m.jnt_qposadr[mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_JOINT, name)]
    d.qpos[q("cart_R")] = CART
    d.qpos[q("link_R")] = -math.pi / 2           # four-bar from +45° to -45°: lower position
    d.qpos[q("linklo_R")] = -math.pi / 2
    d.qpos[q("drop_R")] = math.pi / 2            # the seat counter-rotates, so the shovel stays level
    mujoco.mj_forward(m, d)
    act = {mujoco.mj_id2name(m, mujoco.mjtObj.mjOBJ_ACTUATOR, i): i for i in range(m.nu)}
    for nm, jn in (("cart_R", "cart_R"), ("link_R", "link_R")):
        d.ctrl[act[nm]] = d.qpos[q(jn)]
    return m, d, act, q, y_front


def run(mu_floor=C.mu_bag, bag_mass=C.bag_m_max, record=False, *, rounded_nose=False):
    m, d, act, q, y_front = setup(mu_floor, bag_mass, rounded_nose=rounded_nose)
    bag = mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, "bag")
    pad = mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, "pad_R")
    sh = mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_GEOM, "shovel_R")
    rec = Recorder(m, cam=camera(lookat=(0.45, 1.3, 0.15), distance=1.7, azimuth=125, elevation=-28)) if record else None
    log = {"t": [], "pull": [], "bag_y": [], "pad_y": []}
    y0_bag = None
    steps = int(T_END / m.opt.timestep)
    for k in range(steps):
        t = d.time
        arm, pul, suck = schedule(t)
        d.ctrl[act["arm_R"]], d.ctrl[act["puller_R"]], d.ctrl[act["suck_R"]] = arm, pul, suck
        mujoco.mj_step(m, d)
        if k % 10 == 0:
            log["t"].append(t)
            log["pull"].append(-d.actuator_force[act["puller_R"]])
            log["bag_y"].append(d.xpos[bag][1])
            log["pad_y"].append(d.xpos[pad][1])
        if abs(t - 2.0) < m.opt.timestep / 2:
            y0_bag, y0_pad = d.xpos[bag][1], d.xpos[pad][1]
        if abs(t - 4.0) < m.opt.timestep / 2:
            y1_bag, y1_pad = d.xpos[bag][1], d.xpos[pad][1]
        if rec and k % 50 == 0:
            rec.snap(d)
    t = np.array(log["t"]); pull = np.array(log["pull"])
    drag = (t >= 2.0) & (t <= 4.0)
    moved_bag, moved_pad = y0_bag - y1_bag, y0_pad - y1_pad
    tip_y = d.geom_xpos[sh][1] + C.sh_L / 2
    shovel_top = d.geom_xpos[sh][2] + C.sh_t / 2
    if rounded_nose:
        # Evaluate the sloped belt height below the centre of the bag. The
        # contact test also requires support from the upper run at the end.
        along = np.clip(C.sh_L + d.xpos[bag][1] - tip_y, 0, B.BELT_TANGENT_Y)
        shovel_top -= along * math.tan(B.BELT_SLOPE)
    upright = d.xmat[bag][8]
    on_shovel = d.xpos[bag][1] < tip_y and (d.xpos[bag][2] - BAG[2] / 2) > shovel_top - 0.02 and upright > 0.95
    if rounded_nose:
        tiles = B.belt_tiles(m)
        bag_geom = m.body_geomadr[bag]
        on_shovel = on_shovel and any(
            contact.efc_address >= 0
            and bag_geom in contact.geom
            and any(tiles.start <= geom < tiles.stop for geom in contact.geom)
            for contact in d.contact
        )
    res = dict(mu=mu_floor, mass=bag_mass, peak=pull[drag].max(), mean=pull[drag].mean(),
               moved_bag=moved_bag, moved_pad=moved_pad, slip=moved_pad - moved_bag, on_shovel=on_shovel,
               overhang=d.xpos[bag][1] + BAG[1] / 2 - tip_y)
    return res, log, rec


def main():
    nominal, log, rec = run(record=True)
    gif = rec.save_gif(ROOT / "docs" / "gifs" / "sim_suck_drag.gif", ms=50)
    print("gif:", gif)
    grid = [run(mu, mass)[0] for mass in (20.0, C.bag_m_max) for mu in (0.4, 0.6, 0.8, 1.0)]

    md = ["# Suck – drag – catch in MuJoCo", "",
          f"Suction pull (adhesion actuator) = vac_p × pad area × vac_eff = **{B.F_SUCK:.0f} N** (same as `check_b2.py`).",
          f"Trolley stroke {C.pul_L:.2f} m in 2 s. Belt friction {C.mu_belt}, pad ring friction {C.mu_ring}. Bag {BAG[0]}×{BAG[1]}×{BAG[2]} m.", "",
          "| Floor μ | Bag mass (kg) | Peak pull (N) | Mean pull (N) | Bag moved (m) | Pad slip on bag (mm) | Bag ends on the shovel |",
          "|---|---|---|---|---|---|---|"]
    for r in grid:
        md.append(f"| {r['mu']:.1f} | {r['mass']:.0f} | {r['peak']:.0f} | {r['mean']:.0f} | {r['moved_bag']:.3f} | {r['slip']*1000:.0f} | {'yes' if r['on_shovel'] else 'no'} |")
    md += ["", f"Analytic check in `check_b2.py`: pull needed = μ_bag × g × 32 kg = {C.mu_bag * 9.81 * C.bag_m_max:.0f} N against {B.F_SUCK:.0f} N available (×{B.F_SUCK/(C.mu_bag*9.81*C.bag_m_max):.2f}).",
           "Simplifications: belt not driven, nose roller modelled as a short ramp, rigid box bag, only the bag being pulled (no neighbours pressing on it)."]
    md += [
        "",
        "## Rounded nose sensitivity",
        "",
        "The two 32 kg cases use the same bag start position and pull sequence. "
        "The rounded nose follows the sloped upper run, and the belt is held stationary during the pull "
        "as in the fixed-ramp comparison.",
        "",
        "| Floor μ | Fixed ramp peak (N) | Rounded peak (N) | Fixed ramp pad slip (mm) | "
        "Rounded pad slip (mm) | Fixed ramp up | Rounded up |",
        "|---|---|---|---|---|---|---|",
    ]
    for baseline in grid:
        if baseline["mass"] == C.bag_m_max and baseline["mu"] in (0.6, 0.8):
            rounded, _, _ = run(baseline["mu"], rounded_nose=True)
            md.append(
                f"| {baseline['mu']:.1f} | {baseline['peak']:.0f} | {rounded['peak']:.0f} | "
                f"{baseline['slip']*1000:.0f} | {rounded['slip']*1000:.0f} | "
                f"{'yes' if baseline['on_shovel'] else 'no'} | {'yes' if rounded['on_shovel'] else 'no'} |"
            )
    (OUT / "suck_drag.md").write_text("\n".join(md) + "\n", encoding="utf-8")
    for r in grid:
        print(f"mu {r['mu']:.1f} m {r['mass']:.0f}: peak {r['peak']:.0f} N, moved {r['moved_bag']:.3f} m, slip {r['slip']*1000:.0f} mm, on shovel {r['on_shovel']}")

    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    t = np.array(log["t"])
    fig, (a1, a2) = plt.subplots(2, 1, figsize=(6.4, 4.6), dpi=110, sharex=True)
    a1.plot(t, log["pull"], label="trolley pull force")
    a1.axhline(B.F_SUCK, ls="--", c="r", lw=1, label=f"suction limit {B.F_SUCK:.0f} N")
    a1.axhline(C.mu_bag * 9.81 * C.bag_m_max, ls=":", c="k", lw=1, label="μ·m·g on the floor")
    a1.set_ylabel("N"); a1.legend(fontsize=7); a1.set_title("Nominal case: floor μ 0.6, 32 kg bag", fontsize=9)
    a2.plot(t, log["bag_y"], label="bag centre y"); a2.plot(t, log["pad_y"], label="pad y")
    for t0, lab in ((1.8, "suction on"), (4.0, "suction off")):
        a1.axvline(t0, c="grey", lw=0.6); a2.axvline(t0, c="grey", lw=0.6)
    a2.set_ylabel("y (m)"); a2.set_xlabel("time (s)"); a2.legend(fontsize=7)
    fig.tight_layout(); fig.savefig(OUT / "suck_drag.png")


if __name__ == "__main__":
    main()
