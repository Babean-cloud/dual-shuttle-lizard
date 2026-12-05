import math, os, sys, pathlib
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Polygon

DES = pathlib.Path(__file__).resolve().parents[2] / "design"
OUT = pathlib.Path(sys.argv[1])
OUT.mkdir(parents=True, exist_ok=True)

# run the verification script in a namespace, without rewriting the parameter file
src = (DES / "check_b2.py").read_text(encoding="utf-8").replace("SK.write_text(", "(lambda *a, **k: None)(")
sys.path.insert(0, str(DES))
cwd = os.getcwd(); os.chdir(DES)
g = {"__file__": str(DES / "check_b2.py"), "__name__": "chk"}
exec(compile(src, "check_b2.py", "exec"), g)
os.chdir(cwd)

NAVY, TEAL, ORANGE, GRAY, RED, LIGHT = "#2b4a6f", "#1f8a7a", "#e08a2c", "#8a9399", "#c0392b", "#d9e2e8"
plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 9, "axes.spines.top": False, "axes.spines.right": False,
                     "axes.titlesize": 10, "axes.titleweight": "bold", "axes.labelsize": 9, "legend.fontsize": 8, "legend.frameon": False})


def save(fig, name):
    fig.savefig(OUT / name, dpi=220, bbox_inches="tight")
    plt.close(fig)


# ---------- F1 concept screening ----------
fig, ax = plt.subplots(figsize=(6.4, 2.6))
names = ["A  tilting\nbatch table", "B  single\nshuttle", "C  slewing\narm", "B2  dual-shuttle\n(selected)"]
load = [3.9, 5.0, 5.4, 2.75]
unload = [3.0, 6.1, 6.0, 3.8]
x = range(4)
ax.bar([i - 0.18 for i in x], load, 0.34, color=NAVY, label="Loading (s/bag)")
ax.bar([i + 0.18 for i in x], unload, 0.34, color=ORANGE, label="Unloading (s/bag)")
ax.axhline(5.0, color=RED, lw=1.2, ls="--"); ax.text(3.45, 5.08, "12 bags/min = 5.0 s/bag", color=RED, ha="right", fontsize=8)
ax.set_xticks(list(x)); ax.set_xticklabels(names); ax.set_ylabel("Cycle time per bag (s)"); ax.set_ylim(0, 7.6)
for i, (a, b) in enumerate(zip(load, unload)):
    ax.text(i - 0.18, a + 0.1, f"{a:.1f}", ha="center", fontsize=7.5); ax.text(i + 0.18, b + 0.1, f"{b:.1f}", ha="center", fontsize=7.5)
ax.text(0, 5.35, "floor peak ≈ 660\n(fails)", ha="center", fontsize=7, color=RED)
ax.text(2, 6.75, "arm + slewing bearing\nin bending", ha="center", fontsize=7, color=RED)
ax.legend(loc="upper right")
ax.set_title("Concept screening: cycle-time estimate against the 12 bags/min target")
save(fig, "f1_concepts.png")

# ---------- F2 design iterations ----------
fig, ax = plt.subplots(figsize=(6.4, 2.7))
it = ["Tray + lead\nballast", "Belt shovel,\nsteel + lead", "Aluminium,\nno ballast", "+ parallel\nfour-bar", "Final\n(belt flush)"]
mass = [316, 479, 180, 197, 195]
peak = [576, None, 1700, 590, 592]
cols = [GRAY, GRAY, GRAY, TEAL, NAVY]
ax.bar(range(5), mass, color=cols, width=0.55)
ax.axhline(200, color=NAVY, lw=1, ls=":"); ax.text(1.75, 207, "mass target 200 kg", ha="center", fontsize=7.5, color=NAVY)
for i, m in enumerate(mass):
    ax.text(i, m + 8, f"{m} kg", ha="center", fontsize=7.5)
ax.set_xticks(range(5)); ax.set_xticklabels(it); ax.set_ylabel("Machine mass (kg)"); ax.set_ylim(0, 560)
a2 = ax.twinx(); a2.spines["top"].set_visible(False)
xs = [i for i, p in enumerate(peak) if p]; ys = [p for p in peak if p]
a2.plot(xs, ys, "o-", color=RED, lw=1.5, ms=4)
a2.errorbar([2], [1700], yerr=[[200], [200]], color=RED, capsize=3, lw=1)
for i, p in zip(xs, ys):
    a2.text(i + 0.12, p - 130 if i >= 3 else p + 50, f"{p}", color=RED, fontsize=7.5)
a2.axhline(600, color=RED, lw=1, ls="--"); a2.set_ylim(0, 2100); a2.set_ylabel("Worst floor pressure (kg/m²)", color=RED)
a2.tick_params(axis="y", colors=RED)
ax.set_title("Design iterations: mass vs. worst-case floor pressure (limit 600 kg/m²)")
save(fig, "f2_iterations.png")

# ---------- F3 floor pressure: cases + map ----------
case_lbl = ["Traverse,\nL3 both", "Pair asym.\n(design)", "Single\nbag", "Centre\nreceive", "Rule\nfailure", "Shuttle\nfwd L3", "Shuttle\nfwd L1", "Shuttle\nreverse", "Empty\nstowed"]
pk, av = [], []
for nm, c, axx in g["cases"]:
    M, pmax, pavg, fr = g["pressure"](g["masses"](c), axx)
    pk.append(pmax); av.append(pavg)
fig, ax = plt.subplots(figsize=(6.8, 2.8))
cl = [NAVY] * len(pk); cl[1] = TEAL; cl[4] = "#f2b8b0"
bars = ax.bar(range(len(pk)), pk, color=cl, width=0.6, label="Peak (track contact)")
ax.bar(range(len(av)), av, color=LIGHT, width=0.3, label="Average")
ax.axhline(600, color=RED, ls="--", lw=1.2); ax.text(8.4, 615, "limit 600", color=RED, ha="right", fontsize=8)
for i, p in enumerate(pk):
    ax.text(i, p + 12, f"{p:.0f}", ha="center", fontsize=7.5, color=(RED if p > 600 else "black"))
ax.text(4, 380, "blocked by\ninterlock", ha="center", fontsize=7, color=RED)
ax.set_xticks(range(len(pk))); ax.set_xticklabels(case_lbl, fontsize=7.5); ax.set_ylabel("kg/m²"); ax.set_ylim(0, 760)
ax.legend(loc="upper right", bbox_to_anchor=(1.0, 0.98))
ax.set_title("Floor pressure under all operating cases (32 kg bags, dynamic factor applied)")
save(fig, "f3_floor_cases.png")


def pressure_map(ms, axx=0.0):
    G = g["G"]; trk_xc, trk_w, trk_y0, trk_y1, trk_end = g["trk_xc"], g["trk_w"], g["trk_y0"], g["trk_y1"], g["trk_end"]
    M = sum(a[0] for a in ms)
    xg = sum(a[0] * a[1] for a in ms) / M; yg = sum(a[0] * a[2] for a in ms) / M; zg = sum(a[0] * a[3] for a in ms) / M
    yg = yg + axx * zg / G
    xcs = [-trk_xc, 0.0, trk_xc]
    y0, y1 = trk_y0 + trk_end, trk_y1 - trk_end
    nx, ny = 6, 40
    cells = [(c - trk_w / 2 + trk_w * (i + .5) / nx, y0 + (y1 - y0) * (j + .5) / ny) for c in xcs for i in range(nx) for j in range(ny)]
    dA = trk_w / nx * (y1 - y0) / ny
    import numpy as np
    act = list(range(len(cells)))
    P = np.array(cells)
    for _ in range(40):
        A = np.c_[np.ones(len(act)), P[act]]
        lhs = A.T @ A; rhs = np.array([M / dA, M * xg / dA, M * yg / dA])
        sol = np.linalg.solve(lhs, rhs)
        p = sol[0] + sol[1] * P[:, 0] + sol[2] * P[:, 1]
        new = [k for k in range(len(cells)) if p[k] > 0]
        if new == act:
            break
        act = new
    p = np.where(p > 0, p, 0)
    return P, p, nx, ny, (xg, yg)


import numpy as np
nm, c, axx = g["cases"][1]
P, p, nx, ny, cg = pressure_map(g["masses"](c), axx)
fig, ax = plt.subplots(figsize=(5.2, 3.4))
tw, ty0, ty1 = g["trk_w"], g["trk_y0"] + g["trk_end"], g["trk_y1"] - g["trk_end"]
for k, xc in enumerate((-g["trk_xc"], 0.0, g["trk_xc"])):
    blk = p[k * nx * ny:(k + 1) * nx * ny].reshape(nx, ny).T
    sc = ax.pcolormesh(np.linspace(xc - tw / 2, xc + tw / 2, nx + 1), np.linspace(ty0, ty1, ny + 1), blk, cmap="viridis", vmin=0, vmax=600, shading="flat")
    ax.add_patch(Rectangle((xc - tw / 2, ty0), tw, ty1 - ty0, fill=False, ec="black", lw=0.6))
ax.plot(*cg, "x", color=RED, ms=8, mew=2); ax.text(cg[0] + 0.05, cg[1] + 0.02, "CoG", color=RED, fontsize=8)
ax.set_aspect("equal"); ax.set_xlabel("x across hold (m)"); ax.set_ylabel("y into hold (m)")
cb = fig.colorbar(sc, ax=ax, shrink=0.85); cb.set_label("contact pressure (kg/m²)")
ax.set_title(f"Track contact pressure, design case\npeak {p.max():.0f} kg/m², contact {np.mean(p>0)*100:.0f}% of footprint", fontsize=9)
save(fig, "f3b_pressure_map.png")

# ---------- F4 cycle-time breakdown ----------
tm, layers, pairs_of, tvert = g["tm"], g["layers"], g["pairs_of"], g["tvert"]
vX, aX, t_set, t_ovl, t_rcv, t_swap, t_cr = g["vX"], g["aX"], g["t_set"], g["t_ovl"], g["t_rcv"], g["t_swap"], g["t_cr"]
comp = {"Receive at centreline": 0, "Lift / traverse to target": 0, "Return to receive height": 0, "Chassis shuttle (lay)": 0, "Slice change": g["t_slice"]}
for L in layers:
    for pr in pairs_of(L["xs"]):
        xm = max(abs(x) for x in pr)
        comp["Return to receive height"] += max(max(tvert(L), tm(xm, vX, aX)) + t_set - t_ovl, 0)
        comp["Receive at centreline"] += t_rcv + (t_swap + t_rcv if len(pr) == 2 else 0)
        comp["Lift / traverse to target"] += max(tvert(L), tm(xm, vX, aX)) + t_set
        comp["Chassis shuttle (lay)"] += 2 * t_cr
n = g["n_slice"]
per = {k: v / n for k, v in comp.items()}
fig, ax = plt.subplots(figsize=(6.4, 1.9))
left = 0; colsq = [NAVY, TEAL, "#6fb7a8", ORANGE, GRAY]
for (k, v), cc in zip(per.items(), colsq):
    ax.barh(0, v, left=left, color=cc, height=0.5, label=f"{k}  {v:.2f} s")
    left += v
ax.axvline(5.0, color=RED, ls="--"); ax.text(5.05, -0.2, "5.0 s target", color=RED, fontsize=8)
ax.text(left + 0.05, 0, f"{left:.2f} s/bag → {60/left:.1f} bags/min", va="center", fontsize=8.5, fontweight="bold")
ax.set_yticks([]); ax.set_xlim(0, 7.2); ax.set_xlabel("Average time per bag, loading (s)")
ax.legend(loc="upper center", bbox_to_anchor=(0.45, -0.45), ncol=3, fontsize=7.3)
ax.set_title(f"Loading cycle per bag (pairs of bags, {n} bags per slice: 3 / 4 / 4 by layer)")
save(fig, "f4_cycle.png")

# ---------- F5 joint safety factors ----------
J = [("J01 track traction", 1.2), ("J10 cart guide rollers", 2.1), ("J17 vacuum pad pull", 1.6), ("J11 rack drive", 1.6), ("J13 manual fold force", 2.8),
     ("J16 swing arm", 3.4), ("J04 four-bar pins", 4.8), ("J15 puller rail", 5.0), ("J18 bridge nose wheels", 5.0), ("J02 FPC tow pin", 9.0),
     ("J07 column carriages", 11.0), ("J09 fold hinge", 11.8), ("J12 shovel hinge", 17.0), ("J08 lift chain", 20.0)]
J.sort(key=lambda a: a[1])
fig, ax = plt.subplots(figsize=(6.4, 3.0))
ax.barh([a[0] for a in J], [a[1] for a in J], color=[ORANGE if a[1] < 2 else NAVY for a in J], height=0.6)
ax.set_xscale("log"); ax.axvline(1.0, color=RED, lw=1.2); ax.axvline(1.5, color=RED, lw=1, ls=":")
ax.text(1.02, len(J) - 0.3, "1.0", color=RED, fontsize=7.5); ax.text(1.53, len(J) - 0.3, "1.5", color=RED, fontsize=7.5)
for i, a in enumerate(J):
    ax.text(a[1] * 1.06, i, f"×{a[1]:g}", va="center", fontsize=7.5)
ax.set_xlabel("Safety factor (capacity / design load, log scale)"); ax.set_xlim(0.9, 40)
ax.set_title("Joint-by-joint load check (32 kg bag, dynamic factor), lowest margins in orange")
save(fig, "f5_joints.png")

# ---------- F6 door turn ----------
parts = [("Tracks", 0.969, 0.976), ("Column", 0.814, 1.035), ("Beam + raised folds", 1.056, 1.165), ("Cart + four-bar", 0.851, 1.081), ("Folded shovel", 0.963, 1.165), ("Deck tail", 0.793, 1.044)]
fig, ax = plt.subplots(figsize=(6.4, 2.3))
yy = range(len(parts))
ax.barh([i + 0.18 for i in yy], [p[2] for p in parts], 0.34, color=LIGHT, label="allowed radius at that height")
ax.barh([i - 0.18 for i in yy], [p[1] for p in parts], 0.34, color=NAVY, label="swept radius")
for i, p in enumerate(parts):
    ax.text(p[2] + 0.01, i + 0.18, f"margin {1000*(p[2]-p[1]):.0f} mm", va="center", fontsize=7.5)
ax.set_yticks(list(yy)); ax.set_yticklabels([p[0] for p in parts]); ax.set_xlim(0.6, 1.35); ax.set_xlabel("radius about the turning centre (m)")
ax.legend(loc="upper center", bbox_to_anchor=(0.5, -0.22), ncol=2); ax.set_title("90° in-place turn at the door: every component checked at its own height")
save(fig, "f6_door_turn.png")

# ---------- F7 corner bag sweep ----------
G = g["G"]; W_b = G * g["bag_m_max"]; cap = g["shear_cap"] / 1.2
angs, req = [], []
bw, bh, pw, ph = g["bag_w_max"], g["bag_h_max"], g["pad_w"], g["pad_h"]
for a in range(int(g["wall_ang_min"]), int(g["wall_ang_max"]) + 1):
    r = math.radians(a)
    dx = (bw / 2) * math.cos(r) - (bh / 2) * math.sin(r)
    if dx <= 0:
        continue
    best = None
    for ui in range(5, 46):
        for vi in range(5, 31):
            u, v = ui / 100, vi / 100
            eu = (pw / 2) * math.cos(r) + (ph / 2) * math.sin(r); ev = (pw / 2) * math.sin(r) + (ph / 2) * math.cos(r)
            if u - eu < 0 or u + eu > bw or v - ev < 0 or v + ev > bh:
                continue
            px = g["Ax"] + u * math.cos(r) - v * math.sin(r)
            pz = u * math.sin(r) + v * math.cos(r)
            zb_p = pz - g["pad_z"] - g["sh_t"]
            if zb_p < g["lip_gap"]:
                continue
            cc_ = px - g["sh_w"] / 2 - g["arm_off"]
            if not (cc_ <= g["xe"](zb_p) - g["sc_w"] / 2 and cc_ <= g["cmax"](zb_p) and cc_ + g["sh_w"] / 2 <= g["hw"](zb_p) - g["clr"] and px + g["pad_d"] <= g["hw"](pz) - g["clr"] + 0.25):
                continue
            F = W_b * dx / pz
            if best is None or F < best:
                best = F
    if best:
        angs.append(a); req.append(best)
fig, ax = plt.subplots(figsize=(6.4, 2.4))
ax.plot(angs, req, color=NAVY, lw=2, label="friction force needed to tip the bag inward")
ax.axhline(cap, color=TEAL, ls="--", label=f"friction-ring capacity / 1.2 = {cap:.0f} N")
ax.fill_between(angs, req, cap, where=[r <= cap for r in req], color=TEAL, alpha=0.12)
ax.set_xlabel("hold side-wall angle (°)"); ax.set_ylabel("force (N)"); ax.set_ylim(0, 260)
ax.legend(loc="lower left"); ax.set_title("Corner bag, step ②: sweep over side-wall angles 25°–60°")
save(fig, "f7_corner_sweep.png")

# ---------- F8 cross-section: planned loading wall vs. hand-stacked wall ----------
import random
hw = g["hw"]; HH = g["hold_h"]
random.seed(7)


def rect_pts(o, ua, w, h):
    a = math.radians(ua); u = (math.cos(a), math.sin(a)); v = (-u[1], u[0])
    return [o, (o[0] + w * u[0], o[1] + w * u[1]), (o[0] + w * u[0] + h * v[0], o[1] + w * u[1] + h * v[1]), (o[0] + h * v[0], o[1] + h * v[1])]


def draw_bag(ax, pts, soft=False, hl=False):
    fc = "#d9a066" if not soft else "#c9b18a"
    ax.add_patch(Polygon(pts, closed=True, fc=fc, ec=("#c0392b" if hl else "#7a4a1c"), lw=(1.4 if hl else 0.8), joinstyle="round", hatch=("////" if soft else None)))


def hold(ax):
    zs = np.linspace(0, HH, 120); xr = [hw(z) for z in zs]
    ax.plot(xr, zs, color=GRAY, lw=2); ax.plot([-x for x in xr], zs, color=GRAY, lw=2)
    ax.plot([-hw(0), hw(0)], [0, 0], color=GRAY, lw=2)
    ax.plot([-hw(HH), hw(HH)], [HH, HH], color=GRAY, lw=1, ls=":")
    ax.set_aspect("equal"); ax.set_xlim(-1.45, 1.45); ax.set_ylim(-0.05, 1.22); ax.set_xticks([-1, 0, 1]); ax.set_yticks([0, 0.5, 1.0])


fig, axs = plt.subplots(1, 2, figsize=(7.2, 2.9)); fig.subplots_adjust(wspace=0.05)


def wall_z(x):   # height of the hold boundary under x (0 on the flat floor, rising on the slanted walls)
    ax_ = abs(x)
    if ax_ <= hw(0):
        return 0.0
    for z in np.linspace(0, HH, 400):
        if hw(z) >= ax_:
            return z
    return HH


def support(x0, x1, placed):
    zs_ = [wall_z(x) for x in np.linspace(x0, x1, 9)]
    zs_ += [p[2] for p in placed if p[0] < x1 - 0.03 and p[1] > x0 + 0.03]
    return max(zs_) + 0.004


# left: planned loading wall (3 / 4 / 4), mixed sizes packed edge to edge
ax = axs[0]; hold(ax)
placed = []
for L in layers:
    xs = sorted(L["xs"])
    below = list(placed); row = []
    for j, xc in enumerate(xs):
        lim = min([abs(xc - xs[k]) for k in (j - 1, j + 1) if 0 <= k < len(xs)] + [0.6])
        w = min(random.uniform(0.44, 0.54), lim - 0.015)
        h = random.uniform(0.25, 0.31)
        x0, x1 = xc - w / 2, xc + w / 2
        zb = support(x0, x1, below)
        draw_bag(ax, rect_pts((x0, zb), random.uniform(-2.5, 2.5), w, h), soft=random.random() < 0.35)
        row.append((x0, x1, zb + h))
    placed += row
ax.set_title(f"Loading plan: {n} bags per 0.8 m slice", fontsize=8.5)
# right: hand-stacked wall as found when unloading
ax = axs[1]; hold(ax)
x0f = hw(0.0)
draw_bag(ax, rect_pts((-x0f - 0.01, 0.004), 45, 0.24, 0.56), False, True)          # leaning on the left wall
cor = rect_pts((x0f - 0.03, 0.0), 45, 0.50, 0.22)                                   # lying in the right floor corner
draw_bag(ax, cor, True, True)
placed = [(-1.2, -0.62, 0.30), (0.62, 1.1, 0.45)]
for xc, w, h, ua, soft in [(-0.42, 0.40, 0.30, 0, False), (0.0, 0.36, 0.22, 0, True), (0.36, 0.34, 0.26, 0, False),
                           (-0.62, 0.42, 0.25, 6, True), (-0.16, 0.48, 0.27, -4, False), (0.30, 0.40, 0.25, 3, False), (0.80, 0.36, 0.27, -6, True),
                           (-0.78, 0.40, 0.27, -3, False), (-0.30, 0.44, 0.24, 7, True), (0.16, 0.42, 0.28, -2, False), (0.66, 0.40, 0.24, 4, False)]:
    x0, x1 = xc - w / 2, xc + w / 2
    zb = support(x0, x1, placed)
    if zb + h > HH - 0.06:
        continue
    draw_bag(ax, rect_pts((x0, zb), ua, w, h), soft)
    placed.append((x0, x1, zb + h))
ax.text(-1.05, 0.06, "①", fontsize=9, color="#c0392b", fontweight="bold"); ax.text(0.98, 0.08, "②", fontsize=9, color="#c0392b", fontweight="bold")
ax.set_title("Unloading: hand-stacked wall as found", fontsize=8.5)
ax.set_yticklabels([])
for a_ in axs:
    a_.tick_params(labelsize=7)
fig.text(0.5, 0.1, "① bag leaning on the slanted wall: tipped upright, centred, then picked (§4.3)    ② bag lying in the floor corner: tipping step checked for 25°–60° walls (A5)    hatched = soft bag",
         ha="center", fontsize=6.8, color="#c0392b")
save(fig, "f8_section.png")
# ---------- F9 mass budget ----------
mb = [("Tracks + frames", g["m_trk"]), ("Track drives", g["m_drv"]), ("Battery", g["m_bat"]), ("Columns + braces", g["m_frame"]), ("Carriages", g["m_car"]),
      ("Beam + folds", g["m_bm"]), ("Deck", g["m_dk"]), ("Lift drives", g["m_lift"]), ("Misc / cabling", g["m_misc"]), ("Aux actuators", g["m_aux"]),
      ("2 × cart", 2 * g["m_sc"]), ("2 × four-bar", 2 * g["m_drp"]), ("2 × belt shovel + puller", 2 * g["m_sh"])]
mb.sort(key=lambda a: -a[1])
tot = sum(a[1] for a in mb)
fig, ax = plt.subplots(figsize=(6.4, 2.6))
left = 0
pal = [NAVY, TEAL, ORANGE, GRAY, "#6fb7a8", "#9fb3c8", "#e9b27a", "#5b7aa0", "#b7c4cc", "#c9dcd6", "#f0c99a", "#7d8a86", "#d9e2e8"]
for (k, v), cc in zip(mb, pal):
    ax.barh(0, v, left=left, color=cc, height=0.5)
    if v >= 9:
        ax.text(left + v / 2, 0, f"{v:.0f}", ha="center", va="center", fontsize=7, color="white" if cc in (NAVY, TEAL, GRAY, "#5b7aa0", "#7d8a86") else "black")
    left += v
ax.set_yticks([]); ax.set_xlim(0, 205); ax.axvline(200, color=RED, ls="--"); ax.text(198, -0.33, "200 kg", color=RED, fontsize=8, ha="right")
ax.set_xlabel(f"mass (kg), total {tot:.0f} kg, no lead ballast")
from matplotlib.patches import Patch
ax.legend(handles=[Patch(color=cc, label=f"{k} {v:.0f}") for (k, v), cc in zip(mb, pal)], loc="upper center", bbox_to_anchor=(0.5, -0.32), ncol=4, fontsize=7)
ax.set_title("Mass budget: heavy items placed at the rear as counterweight")
save(fig, "f9_mass.png")
print("rate", 60 / left if False else "", "n", n, "per", {k: round(v, 2) for k, v in per.items()}, "tot_mass", tot, "corner max", max(req), "cap", cap)
