import math, sys, pathlib
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Polygon, FancyArrowPatch, Circle

OUT = pathlib.Path(sys.argv[1]); OUT.mkdir(parents=True, exist_ok=True)
NAVY, TEAL, ORANGE, GRAY, RED, BAG, BAGE, RUB, PAD = "#2b4a6f", "#1f8a7a", "#e08a2c", "#8a9399", "#c0392b", "#e9b27a", "#8a5420", "#3b3f42", "#1f7fbf"
plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 8.5, "axes.titlesize": 9, "axes.titleweight": "bold"})


def arrow(ax, a, b, c=TEAL, lw=1.8):
    ax.add_patch(FancyArrowPatch(a, b, arrowstyle="-|>", mutation_scale=11, color=c, lw=lw))


def rot(p, o, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); x, y = p[0] - o[0], p[1] - o[1]
    return (o[0] + x * c - y * s, o[1] + x * s + y * c)


# ---------- S1 four-bar, side view ----------
def side_machine(ax, th, alpha=1.0, ls="-", bag=False, lab=False):
    zb = 140
    ax.add_patch(Rectangle((670, zb), 100, 85, fc=NAVY, alpha=alpha, ec="none"))
    ax.add_patch(Rectangle((772, zb - 60), 50, 150, fc="#a9b3b8", ec="black", lw=0.5, alpha=alpha))
    L = 120.2; a = math.radians(th)
    A, B = (822, zb - 10), (822, zb - 40)
    C = (A[0] + L * math.cos(a), A[1] + L * math.sin(a)); D = (B[0] + L * math.cos(a), B[1] + L * math.sin(a))
    for p, q in ((A, C), (B, D)):
        ax.plot([p[0], q[0]], [p[1], q[1]], color="black", lw=2.6, alpha=alpha, ls=ls, solid_capstyle="round")
    for p in (A, B, C, D):
        ax.add_patch(Circle(p, 5, color=TEAL, alpha=alpha))
    H = (C[0] + 5, C[1] + 5)
    sh = [(H[0] + 5, H[1] - 50), (H[0] + 615, H[1] - 50), (H[0] + 615, H[1] - 35), (H[0] + 69, H[1] + 10), (H[0] + 5, H[1] + 10)]
    ax.add_patch(Polygon(sh, fc="#c9d1d4", ec="black", lw=0.6, alpha=alpha, ls=ls))
    ax.plot([H[0] + 69, H[0] + 615], [H[1] + 11, H[1] - 34], color=RUB, lw=2.5, alpha=alpha)
    if bag:
        ax.add_patch(Rectangle((H[0] + 120, H[1] - 25), 420, 230, fc=BAG, ec=BAGE, lw=0.8, alpha=alpha))
    return H


fig, ax = plt.subplots(figsize=(6.4, 2.7))
ax.plot([550, 1650], [0, 0], color=GRAY, lw=2)
ax.add_patch(Rectangle((550, 0), 250, 120, fc=RUB, alpha=0.25, ec="none")); ax.text(560, 50, "track", fontsize=7.5)
H1 = side_machine(ax, 45, 1.0)
H2 = side_machine(ax, -45, 0.45, "--")
ax.text(700, 240, "beam (never lowered)", fontsize=7.5, color=NAVY)
ax.text(H1[0] + 300, H1[1] + 25, "upper position +45°: shovel belt flush with beam top\n(receive at centreline, layers 2–3)", fontsize=7.5)
ax.text(H2[0] + 300, H2[1] + 40, "lower position −45°: shovel bottom on the floor (layer 1)", fontsize=7.5, color="#555")
arrow(ax, (1600, 250), (1600, 80), RED); ax.text(1610, 160, "170 mm", color=RED, fontsize=8)
ax.text(560, -45, "two parallel links (120 mm): shovel stays level; upper link in tension, lower in compression", fontsize=7.5, color=TEAL)
ax.set_xlim(540, 1700); ax.set_ylim(-60, 330); ax.set_aspect("equal"); ax.axis("off")
ax.set_title("Parallel four-bar at the shovel root (side view)")
fig.savefig(OUT / "s1_fourbar.png", dpi=220, bbox_inches="tight"); plt.close(fig)


# ---------- top-view helpers ----------
def shovel_top(ax, dx=0, s15=0, al=0, pad_face=None):
    x0 = 20 + dx
    ax.add_patch(Rectangle((x0, 905), 460, 620, fc="#c9d1d4", ec="black", lw=0.6))
    for k in range(3):
        ax.add_patch(Rectangle((x0 + 21 + k * 141, 985), 134, 530, fc=RUB, ec="none"))
    ax.add_patch(Rectangle((x0 + 460, 989), 10, 528, fc="black", ec="none"))
    ax.add_patch(Rectangle((x0 + 461, 991 + s15), 93, 80, fc=NAVY, ec="black", lw=0.5))
    P = (530 + dx, 1015 + s15)
    a = math.radians(al); vx, vy = math.sin(a) * 1, -math.cos(a)
    vx, vy = -(-1) * math.sin(a), (-1) * math.cos(a)
    E = (P[0] + 280 * vx, P[1] + 280 * vy); ball = (P[0] + 298 * vx, P[1] + 298 * vy)
    ax.plot([P[0], E[0]], [P[1], E[1]], color="black", lw=3)
    k = min(1, max(0, -al / 90)); na = math.pi + (math.pi / 2 - math.pi) * k
    if pad_face is not None:
        na = pad_face
    n = (math.cos(na), math.sin(na)); tg = (-n[1], n[0])
    c0 = (ball[0] + 20 * n[0], ball[1] + 20 * n[1])
    q = lambda u, w: (c0[0] + u * tg[0] + w * n[0], c0[1] + u * tg[1] + w * n[1])
    ax.add_patch(Polygon([q(-110, 0), q(110, 0), q(110, 30), q(-110, 30)], fc=PAD, ec="none"))
    ax.add_patch(Polygon([q(-110, 30), q(110, 30), q(110, 50), q(-110, 50)], fc=RUB, ec="none"))
    ax.add_patch(Circle(P, 9, color=TEAL))


def bag(ax, x0, x1, y0, y1, hl=False):
    ax.add_patch(Rectangle((x0, y0), x1 - x0, y1 - y0, fc=BAG, ec=(RED if hl else BAGE), lw=(1.5 if hl else 0.8)))


def panel(ax, title):
    ax.set_xlim(-200, 1000); ax.set_ylim(850, 2200); ax.set_aspect("equal"); ax.axis("off"); ax.set_title(title, fontsize=8, loc="left")


# ---------- S2 suck-drag-receive ----------
fig, axs = plt.subplots(1, 4, figsize=(9.6, 3.4)); fig.subplots_adjust(wspace=0.08)
panel(axs[0], "① puller runs to the tip"); shovel_top(axs[0], s15=435); bag(axs[0], 50, 450, 1530, 2080)
panel(axs[1], "② arm swings in, pad meets\nthe bag front, vacuum on"); shovel_top(axs[1], s15=435, al=-90); bag(axs[1], 50, 450, 1522, 2072, True)
panel(axs[2], "③ puller pulls back;\nbag slides onto the belt"); shovel_top(axs[2], s15=200, al=-90); bag(axs[2], 50, 450, 1287, 1837, True); arrow(axs[2], (720, 1500), (720, 1250))
panel(axs[3], "④ release, arm parks;\nbelt carries the bag"); shovel_top(axs[3], s15=0, al=0); bag(axs[3], 50, 450, 1087, 1637)
for a in axs:
    a.plot([960, 960], [850, 2200], color=GRAY, lw=2)
axs[0].text(970, 2120, "wall", fontsize=7, color=GRAY)
fig.suptitle("Suck–drag–receive unloading (top view, one shovel): the shovel never enters the bag wall", fontsize=9, fontweight="bold", y=1.02)
fig.savefig(OUT / "s2_suck_drag.png", dpi=220, bbox_inches="tight"); plt.close(fig)

# ---------- S3 wall bag ----------
fig, axs = plt.subplots(1, 4, figsize=(9.6, 3.4)); fig.subplots_adjust(wspace=0.08)
panel(axs[0], "① arm forward, pad on the\nfront of the wall-side bag"); shovel_top(axs[0], dx=130, s15=280, al=-180); bag(axs[0], 540, 940, 1663, 2113, True)
panel(axs[1], "② pull back while the cart\nmoves the shovel inward"); shovel_top(axs[1], dx=-170, s15=142, al=-180); bag(axs[1], 240, 640, 1525, 1975, True)
arrow(axs[1], (300, 1200), (0, 1200)); axs[1].text(-80, 1120, "cart −300 mm", fontsize=7, color=TEAL)
panel(axs[2], "③ release; shovel re-centres\nunder the bag"); shovel_top(axs[2], dx=190, s15=0, al=-180); bag(axs[2], 240, 640, 1525, 1975)
arrow(axs[2], (0, 1200), (300, 1200))
panel(axs[3], "④ normal suck–drag–receive"); shovel_top(axs[3], dx=190, s15=200, al=-90); bag(axs[3], 240, 640, 1290, 1740, True)
for a in axs:
    a.plot([960, 960], [850, 2200], color=GRAY, lw=2)
fig.suptitle("Bags against the side wall: drag them away from the wall first, then pick them up normally", fontsize=9, fontweight="bold", y=1.02)
fig.savefig(OUT / "s3_wall_bag.png", dpi=220, bbox_inches="tight"); plt.close(fig)

# ---------- S4 bridge ----------
fig, ax = plt.subplots(figsize=(6.4, 2.4))
zf = lambda z: (z - 150) * 6
ax.plot([-570, 660], [zf(189), zf(235)], color="#5f5e5a", lw=7, solid_capstyle="butt", label="deck with C-rails (≈2° slope)")
ax.plot([-1800, -680], [zf(204), zf(204)], color=GRAY, lw=9, solid_capstyle="butt", label="FPC conveyor surface, 204 mm (stationary within a slice)")
for yn, col, lab in ((520, ORANGE, "bridge, nose fully forward (+520 mm): 2.1°"), (-505, TEAL, "bridge, nose fully back (−505 mm): 0.3°")):
    dk = 189 + (235 - 189) * (yn + 570) / 1230
    ax.plot([yn - 1200, yn], [zf(204), zf(dk + 18)], color=col, lw=4, label=lab)
    ax.add_patch(Circle((yn - 40, zf(dk + 5)), 22, fc="white", ec=col, lw=2))
    ax.add_patch(Circle((yn - 1200, zf(204)), 18, color="black"))
ax.annotate("rear pin on the FPC:\nrotates, never lifts", xy=(-1705, zf(204)), xytext=(-1800, zf(150) - 40), fontsize=7.5, arrowprops=dict(arrowstyle="-", lw=0.6))
ax.annotate("nose wheel rolling\nin the C-rail", xy=(480, zf(234)), xytext=(-150, zf(150) - 40), fontsize=7.5, arrowprops=dict(arrowstyle="-", lw=0.6))
ax.legend(loc="upper left", fontsize=7.2, frameon=False)
ax.set_xlim(-1850, 760); ax.set_ylim(zf(150) - 110, zf(300)); ax.axis("off")
ax.set_title("Detachable bridge between FPC and deck (side view, heights × 6)")
fig.savefig(OUT / "s4_bridge.png", dpi=220, bbox_inches="tight"); plt.close(fig)
print("ok")
