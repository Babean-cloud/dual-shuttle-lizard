"""Generate the README GIFs from the parameter table (design/B2_骨架.md via design/params.py).

    python -I docs/anim/make_gifs.py

Schematic kinematics only: geometry comes from the parameter table, motions are simplified.
Outputs: docs/gifs/front_loading.gif, docs/gifs/fourbar.gif, docs/gifs/suck_drag.gif
"""
import math
import pathlib
import sys

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from matplotlib.patches import Polygon, Rectangle, Circle
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "design"))
from params import load, half_wall  # noqa: E402

P = load()
OUT = ROOT / "docs" / "gifs"
OUT.mkdir(parents=True, exist_ok=True)

C_FRAME, C_SHOVEL, C_BAG, C_BAG2 = "#3a5f8a", "#9aa3ad", "#d9a441", "#c98f2e"
C_TRACK, C_HOLD, C_PAD = "#2b2b2b", "#7a7f86", "#c0392b"
BAG_W, BAG_H, GAP = 0.45, 0.33, 0.02


def ease(t):
    return 0.5 - 0.5 * math.cos(math.pi * min(max(t, 0), 1))


def lerp(a, b, t):
    return a + (b - a) * ease(t)


def rect(ax, x0, z0, w, h, c, a=1.0, z=2, ec=None, lw=0.6):
    ax.add_patch(Rectangle((x0, z0), w, h, fc=c, ec=ec or c, alpha=a, lw=lw, zorder=z))


def save_gif(frames, path, ms):
    pal = [f.convert("P", palette=Image.ADAPTIVE, colors=64) for f in frames]
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=ms, loop=0, optimize=True, disposal=2)
    print(f"{path.name}: {len(frames)} frames, {path.stat().st_size / 1024:.0f} KB")


def grab(fig):
    fig.canvas.draw()
    return Image.fromarray(np.asarray(fig.canvas.buffer_rgba())).convert("RGB")


# ---------------------------------------------------------------- 1. front view: layer-by-layer loading
def front_loading():
    hb, ht, H, ch = P["hold_b"] / 2, P["hold_t"] / 2, P["hold_h"], 0.438
    lip, drp, bm_h = P["lip_gap"], P["drp"], P["bm_h"]
    layers = []
    for k in range(3):
        base = k * BAG_H
        hw = half_wall(P, base) - P["clr"]
        n = int((2 * hw + GAP) // (BAG_W + GAP))
        x0 = -(n * (BAG_W + GAP) - GAP) / 2 + BAG_W / 2
        xs = [x0 + i * (BAG_W + GAP) for i in range(n)]
        lower = k == 0
        zb = base + lip + (drp if lower else 0.0)
        layers.append((base, xs, lower, zb))

    # state timeline: (zb, lower, xR, xL, bagR, bagL, placed)
    states, placed = [], []
    home = P["stow_x"]
    zb_prev, lower_prev = layers[0][3], True
    for base, xs, lower, zb in layers:
        for i in range(10):
            states.append((lerp(zb_prev, zb, i / 9), lower_prev if i < 5 else lower, home, -home, True, True, list(placed)))
        zb_prev, lower_prev = zb, lower
        right = sorted([x for x in xs if x > 1e-6], reverse=True)
        left = sorted([x for x in xs if x < -1e-6])
        mid = [x for x in xs if abs(x) <= 1e-6]
        pairs = list(zip(right, left)) + [(m, None) for m in mid]
        for xr, xl in pairs:
            for i in range(10):
                t = i / 9
                states.append((zb, lower, lerp(home, xr, t), lerp(-home, xl, t) if xl is not None else -home, True, True, list(placed)))
            placed += [(xr, base)] + ([(xl, base)] if xl is not None else [])
            for i in range(3):
                states.append((zb, lower, xr, xl if xl is not None else -home, False, xl is None, list(placed)))
            for i in range(8):
                t = i / 7
                states.append((zb, lower, lerp(xr, home, t), lerp(xl, -home, t) if xl is not None else -home, False, xl is None, list(placed)))
            for i in range(2):
                states.append((zb, lower, home, -home, True, True, list(placed)))
    for i in range(12):
        states.append(states[-1])

    fig, ax = plt.subplots(figsize=(6.4, 3.4), dpi=90)
    frames = []
    for zb, lower, xR, xL, bR, bL, pl in states:
        ax.clear()
        ax.set_xlim(-1.35, 1.35); ax.set_ylim(-0.05, 1.3); ax.set_aspect("equal"); ax.axis("off")
        ax.add_patch(Polygon([(-hb, 0), (hb, 0), (ht, ch), (ht, H), (-ht, H), (-ht, ch)], closed=True, fc="#f4f5f7", ec=C_HOLD, lw=1.2, zorder=0))
        for x, base in pl:
            rect(ax, x - BAG_W / 2, base, BAG_W, BAG_H, C_BAG2, 0.9, 1, "#8a6420")
        for xc in (-P["trk_xc"], 0, P["trk_xc"]):
            rect(ax, xc - P["trk_w"] / 2, 0, P["trk_w"], P["trk_h"], C_TRACK, 1, 3)
        for s in (-1, 1):
            rect(ax, s * P["col_x"] - P["col_b"] / 2, P["trk_h"], P["col_b"], P["col_top"] - P["trk_h"], C_FRAME, 0.55, 2)
        half = P["bm_L"] / 2
        rect(ax, -half, zb, 2 * half, bm_h, C_FRAME, 1, 4)
        for s in (-1, 1):
            if zb >= P["zb_fold"]:
                rect(ax, s * half if s > 0 else -half - P["fold_L"], zb, P["fold_L"], bm_h, C_FRAME, 0.85, 4)
            else:
                rect(ax, s * half - (bm_h if s > 0 else 0), zb + bm_h, bm_h, P["fold_L"], C_FRAME, 0.85, 4)
        zs = zb - (P["drp"] if lower else 0.0)
        for x, hasbag in ((xR, bR), (xL, bL)):
            rect(ax, x - P["sc_w"] / 2, zb - 0.02, P["sc_w"], bm_h + 0.04, "#5c7fa8", 1, 5)
            rect(ax, x - P["sh_w"] / 2, zs, P["sh_w"], P["sh_t"], C_SHOVEL, 1, 6, "#555")
            if hasbag:
                rect(ax, x - BAG_W / 2, zs + P["sh_t"], BAG_W, BAG_H, C_BAG, 1, 7, "#8a6420")
        ax.text(0, 1.24, "Front view: two shuttles place bags in pairs, layer by layer", ha="center", fontsize=8.5, color="#333")
        ax.text(0, -0.04, "shovels in LOWER position (four-bar) for layer 1" if lower else "shovels in UPPER position for layers 2-3",
                ha="center", va="top", fontsize=7.5, color="#555")
        frames.append(grab(fig))
    plt.close(fig)
    save_gif(frames, OUT / "front_loading.gif", 70)


# ---------------------------------------------------------------- 2. side view: shovel-root parallel four-bar
def fourbar():
    L, hp, zb, bm_h = P["drp_l"], P["drp_hp"], 0.30, P["bm_h"]
    yb0, yb1 = P["bm_y0"], P["bm_y0"] + P["bm_d"]
    yc = yb1 + P["sc_d"]
    zl = zb + 0.03 - L * math.sin(math.radians(45))
    zu = zl + hp
    angles = [45 - 90 * ease(i / 24) for i in range(25)] + [-45] * 8 + [-45 + 90 * ease(i / 24) for i in range(25)] + [45] * 8

    def pose(th):
        c, s = math.cos(math.radians(th)), math.sin(math.radians(th))
        yd = yc + L * c
        return yd, zl + L * s, zu + L * s

    fig, ax = plt.subplots(figsize=(6.4, 3.0), dpi=90)
    frames = []
    for th in angles:
        ax.clear()
        ax.set_xlim(0.45, 1.75); ax.set_ylim(-0.02, 0.66); ax.set_aspect("equal"); ax.axis("off")
        ax.plot([0.45, 1.75], [0, 0], color=C_HOLD, lw=1.5)
        ax.text(1.72, 0.01, "floor", ha="right", va="bottom", fontsize=7, color="#666")
        for ghost in (45, -45):
            yd, zle, zue = pose(ghost)
            rect(ax, yd + 0.01, zle - 0.03, P["sh_L"], P["sh_t"], C_SHOVEL, 0.18, 1)
        rect(ax, yb0, zb, P["bm_d"], bm_h, C_FRAME, 1, 3)
        ax.plot([yb0 - 0.1, 1.75], [zb, zb], ls=":", color=C_FRAME, lw=0.8)
        ax.text(yb0 - 0.09, zb + 0.005, "beam bottom", fontsize=7, color=C_FRAME, va="bottom")
        rect(ax, yb1, zl - 0.04, P["sc_d"], zb + bm_h + 0.02 - (zl - 0.04), "#5c7fa8", 1, 3)
        yd, zle, zue = pose(th)
        for z0, z1 in ((zl, zle), (zu, zue)):
            ax.plot([yc, yd], [z0, z1], color="#e67e22", lw=4, solid_capstyle="round", zorder=5)
            for p in ((yc, z0), (yd, z1)):
                ax.add_patch(Circle(p, 0.008, fc="white", ec="#333", lw=0.8, zorder=6))
        rect(ax, yd - 0.005, zle - 0.035, 0.02, zue - zle + 0.05, "#444", 1, 4)
        rect(ax, yd + 0.01, zle - 0.03, P["sh_L"], P["sh_t"], C_SHOVEL, 1, 4, "#555")
        rect(ax, yd + 0.06, zle - 0.03 + P["sh_t"], 0.5, 0.12, C_BAG, 1, 4, "#8a6420")
        label = "UPPER: shovel bottom = beam bottom" if th > 0 else "LOWER: shovel drops %d mm to the floor" % round(P["drp"] * 1000)
        ax.text(1.1, 0.63, "Side view: parallel four-bar at the shovel root", ha="center", fontsize=8.5, color="#333")
        ax.text(1.1, 0.585, f"link angle {th:+.0f} deg  -  shovel stays level.  {label}", ha="center", fontsize=7.5, color="#555")
        frames.append(grab(fig))
    plt.close(fig)
    save_gif(frames, OUT / "fourbar.gif", 60)


# ---------------------------------------------------------------- 3. top view: suck - drag - catch
def suck_drag():
    hw, sl = P["sh_w"] / 2, P["sh_L"]
    off, pul = P["arm_off"], P["pul_L"]
    px = hw + off                       # arm pivot x (far side of the shovel)
    arm = px                            # arm reaches the shovel centreline
    bw, bl = 0.425, 0.70
    y_front = sl + 0.04                 # bag front face, just beyond the shovel tip
    p_touch = y_front - 0.025           # pad centre when touching

    seq = []
    for i in range(14):   # swing from park to inward
        seq.append(("swing in", -90 - 90 * ease(i / 13), p_touch, y_front, False))
    for i in range(5):
        seq.append(("vacuum on", -180, p_touch, y_front, True))
    for i in range(22):   # drag back
        t = ease(i / 21)
        seq.append(("drag back", -180, p_touch - pul * t, y_front - pul * t, True))
    for i in range(4):
        seq.append(("release", -180, p_touch - pul, y_front - pul, False))
    for i in range(14):   # swing back to park, belt pulls the bag on
        t = i / 13
        seq.append(("belt takes over, arm parks", -180 + 90 * ease(t), p_touch - pul, y_front - pul - (y_front - pul - 0.0) * ease(t), False))
    for i in range(12):
        seq.append(("bag on the shovel", -90, p_touch - pul + (pul) * ease(i / 11), 0.0, False))
    seq += [seq[-1]] * 10

    fig, ax = plt.subplots(figsize=(5.2, 4.0), dpi=90)
    frames = []
    for phase, phi, p, yb, vac in seq:
        ax.clear()
        ax.set_xlim(-0.75, 0.75); ax.set_ylim(-0.32, 1.55); ax.set_aspect("equal"); ax.axis("off")
        for xo in (-0.47, 0.47):
            rect(ax, xo - bw / 2, y_front, bw, bl, C_BAG2, 0.35, 1, "#8a6420")
        rect(ax, -hw, 0, 2 * hw, sl, C_SHOVEL, 1, 2, "#555")
        for x in (-hw / 3, hw / 3):
            ax.plot([x, x], [0.02, sl - 0.02], color="#6f7780", lw=0.8, zorder=3)
        rect(ax, -bw / 2, yb, bw, bl, C_BAG, 1, 4, "#8a6420")
        rect(ax, hw, p - 0.05, 0.035, 0.1, "#5c7fa8", 1, 5)
        c, s = math.cos(math.radians(phi)), math.sin(math.radians(phi))
        ex, ey = px + arm * c, p + arm * s
        ax.plot([px, ex], [p, ey], color="#444", lw=3, solid_capstyle="round", zorder=6)
        ax.add_patch(Circle((px, p), 0.015, fc="white", ec="#333", zorder=7))
        pw, pd = P["pad_w"], P["pad_d"]
        if abs(phi + 180) < 1:
            rect(ax, ex - pw / 2, ey, pw, pd / 2, C_PAD if vac else "#555", 1, 7)
        else:
            ax.add_patch(Polygon([(ex - pd / 4 * s - pw / 2 * c, ey + pd / 4 * c - pw / 2 * s),
                                  (ex - pd / 4 * s + pw / 2 * c, ey + pd / 4 * c + pw / 2 * s),
                                  (ex + pd / 4 * s + pw / 2 * c, ey - pd / 4 * c + pw / 2 * s),
                                  (ex + pd / 4 * s - pw / 2 * c, ey - pd / 4 * c - pw / 2 * s)], fc="#555", zorder=7))
        ax.text(0, 1.5, "Top view: suck - drag - catch", ha="center", fontsize=9, color="#333")
        ax.text(0, 1.43, phase, ha="center", fontsize=8, color=C_PAD if vac else "#555")
        ax.text(-hw - 0.02, sl / 2, "shovel", rotation=90, ha="right", va="center", fontsize=7, color="#555")
        ax.text(0.45, -0.28, "toward the robot", ha="center", fontsize=7, color="#777")
        frames.append(grab(fig))
    plt.close(fig)
    save_gif(frames, OUT / "suck_drag.gif", 70)


if __name__ == "__main__":
    front_loading()
    fourbar()
    suck_drag()
