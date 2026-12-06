"""Floor-pressure cross-check in MuJoCo.

design/check_b2.py computes track pressure analytically (rigid plate, linear pressure, no tension).
This script takes the SAME mass lists and load cases from check_b2, puts the masses on a free rigid
body whose track footprint is split into the same 6 x 40 cells per track, lets it settle on the floor
under gravity (plus the braking inertia force where the case has one) and reads the contact force on
every cell.

    python -I sim/floor_pressure.py        (in the conda env that has mujoco, numpy, matplotlib)

Writes sim/results/floor_pressure.md and sim/results/floor_pressure.png.
"""
import math
import os
import pathlib
import sys

import mujoco
import numpy as np

ROOT = pathlib.Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "design"))
OUT = ROOT / "sim" / "results"
OUT.mkdir(parents=True, exist_ok=True)

_so, sys.stdout = sys.stdout, open(os.devnull, "w", encoding="utf-8")
try:
    import check_b2 as C          # runs the checks once (rewrites the same CHECK block, no change)
finally:
    sys.stdout.close()
    sys.stdout = _so

G = 9.81
NX, NY = 6, 40                    # same grid as check_b2.pressure()
PAD_T = 0.004                     # pad thickness (m)


def footprint():
    xcs = [-C.trk_xc, 0.0, C.trk_xc] if int(C.trk_n) == 3 else [-C.trk_xc, C.trk_xc]
    y0, y1 = C.trk_y0 + C.trk_end, C.trk_y1 - C.trk_end
    dx, dy = C.trk_w / NX, (y1 - y0) / NY
    cells = [(c - C.trk_w / 2 + dx * (i + .5), y0 + dy * (j + .5)) for c in xcs for i in range(NX) for j in range(NY)]
    return cells, dx, dy


def mass_geoms(ms):
    return "\n".join(
        f'<geom type="sphere" size="0.01" pos="{x:.4f} {y:.4f} {z:.4f}" mass="{m:.4f}" contype="0" conaffinity="0"/>'
        for m, x, y, z in ms if m > 0)


def build(ms, *, moving_parts="", timestep=0.001):
    cells, dx, dy = footprint()
    pads = "\n".join(
        f'<geom name="pad{k}" type="box" size="{dx/2:.5f} {dy/2:.5f} {PAD_T/2}" pos="{x:.5f} {y:.5f} {PAD_T/2}" mass="0" rgba=".2 .2 .2 1"/>'
        for k, (x, y) in enumerate(cells))
    lumps = mass_geoms(ms)
    xml = f"""
<mujoco>
  <option timestep="{timestep:g}" gravity="0 0 -{G}" cone="elliptic" impratio="10"/>
  <size memory="200M"/>
  <default><geom friction="1.2 0.01 0.001" solref="0.004 1" solimp="0.95 0.99 0.001"/></default>
  <worldbody>
    <geom name="floor" type="plane" size="5 5 .1"/>
    <body name="robot" pos="0 0 0.0005"><freejoint/>
      {pads}
      {lumps}
      {moving_parts}
    </body>
  </worldbody>
</mujoco>"""
    return mujoco.MjModel.from_xml_string(xml), cells, dx * dy


def run_case(ms, ax):
    m, cells, dA = build(ms)
    d = mujoco.MjData(m)
    bid = mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, "robot")
    M = sum(a[0] for a in ms)
    pad0 = mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_GEOM, "pad0")
    acc = np.zeros(len(cells))
    n_avg, f6 = 0, np.zeros(6)
    for step in range(3000):                       # 3 s
        if ax:
            # braking inertia force M*ax along +Y at the centre of mass (xfrc acts at the body CoM)
            d.xfrc_applied[bid, :3] = [0, M * ax, 0]
        mujoco.mj_step(m, d)
        if step >= 2500:                           # average the last 0.5 s
            for i in range(d.ncon):
                con = d.contact[i]
                g = con.geom2 if con.geom1 == 0 else con.geom1
                k = g - pad0
                if 0 <= k < len(cells):
                    mujoco.mj_contactForce(m, d, i, f6)
                    acc[k] += f6[0]
            n_avg += 1
    p = acc / n_avg / (G * dA)                     # kg/m^2
    tilt = math.degrees(math.acos(min(1.0, d.xmat[bid][8])))
    return M, p, tilt


def main():
    rows, maps = [], []
    for nm, case, ax in C.cases:
        ms = C.masses(case)
        M, p_ana, p_avg_ana, fr_ana = C.pressure(ms, ax)
        Ms, p, tilt = run_case(ms, ax)
        lim = C.floor_lim
        rows.append((nm, M, p_ana, p.max(), (p > 1e-3).mean(), fr_ana, tilt, lim))
        maps.append((nm, p))
        print(f"{p_ana:6.0f} vs {p.max():6.0f} kg/m2  {nm}")

    md = ["# Floor-pressure cross-check: analytic (check_b2) vs MuJoCo contact", "",
          "Same mass lists and load cases as `design/check_b2.py`; track footprint split into the same 6 × 40 cells per track.",
          "Analytic = rigid plate, linear pressure, no tension. MuJoCo = free rigid body on a compliant floor contact, averaged over the last 0.5 s of a 3 s settle.", "",
          "| Case | Mass (kg) | Analytic peak (kg/m²) | MuJoCo peak (kg/m²) | Difference | Contact area (analytic / MuJoCo) | Limit |",
          "|---|---|---|---|---|---|---|"]
    for nm, M, pa, ps, fs, fa, tilt, lim in rows:
        diff = (ps - pa) / pa * 100
        flag = "" if ps <= lim else " ⚠"
        md.append(f"| {nm} | {M:.0f} | {pa:.0f} | {ps:.0f}{flag} | {diff:+.1f} % | {fa*100:.0f} % / {fs*100:.0f} % | {lim:.0f} |")
    md += ["", "Cases are named as in the CHECK block of `design/B2_骨架.md` (Chinese). The \"rule broken\" case is information only: it shows what happens if the waiting shovel does not rest its bag on the floor."]
    (OUT / "floor_pressure.md").write_text("\n".join(md) + "\n", encoding="utf-8")

    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        cells, dx, dy = footprint()
        worst = max(maps, key=lambda t: t[1].max() if "失效" not in t[0] else 0)
        p = worst[1]
        fig, ax = plt.subplots(figsize=(6, 4.2), dpi=110)
        xs = np.array([c[0] for c in cells]); ys = np.array([c[1] for c in cells])
        sc = ax.scatter(xs, ys, c=p, s=14, marker="s", cmap="viridis", vmin=0, vmax=C.floor_lim)
        fig.colorbar(sc, label="pressure (kg/m²)")
        ax.set_aspect("equal"); ax.set_xlabel("x (m)"); ax.set_ylabel("y (m, toward the wall)")
        ax.set_title(f"MuJoCo track pressure, worst checked case: peak {p.max():.0f} kg/m²", fontsize=9)
        fig.tight_layout(); fig.savefig(OUT / "floor_pressure.png")
    except ImportError:
        pass
    print("written", OUT / "floor_pressure.md")


if __name__ == "__main__":
    main()
