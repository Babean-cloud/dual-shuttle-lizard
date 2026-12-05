"""T04 / T05 铲根平行四杆示意图（尺寸 mm）。参数来自 params.load()，输出 design/B2_四杆示意.png
① 侧视：四杆的位置与动作（上位 / 中位 / 下位，传力）  ② 正视：每只铲一对连杆 + 驱动轴 + 横向连接件
③ 文字：功能与任务边界。这是给用户看功能、决定任务分配的示意，不是建模基准（数值以 B2_骨架.md 为准）。
用法：python -I design/draw_link.py"""
import sys, pathlib, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from params import load
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Circle, Polygon
from matplotlib.lines import Line2D

plt.rcParams["font.sans-serif"] = ["Microsoft YaHei", "SimHei"]
plt.rcParams["axes.unicode_minus"] = False
p = load(); g = p.get
OUT = pathlib.Path(__file__).resolve().parent / "B2_四杆示意.png"

C_1, C_2 = "#D85A30", "#1D6FBF"              # T04 上连杆组 / T05 下连杆组
C_GREY, C_DIM, C_SH = "#9A9A95", "#185FA5", "#6FAE7F"

# ---- 四杆几何（零位：横梁底 = zb_rcv、四杆上位 +45°）----
fy, my = g("j04_fixed_y"), g("j04_moving_y")
L, hp, dd, drp = g("drp_l"), g("drp_hp"), g("drp_d"), g("drp")
za, zbm = g("j04a_z"), g("j04b_z")
rr = g("drp_root_zlo")                        # 下铰心离铲底 15 mm
sh_L, sh_t, sh_lip = g("sh_L"), g("sh_t"), g("sh_lip")
ZR, BMY0, BMD, BMH = g("zb_rcv"), g("bm_y0"), g("bm_d"), g("bm_h")
BMY1, CARY1 = BMY0 + BMD, g("cart_y1")
TKY0, TKY1, TKH = g("trk_y0"), g("trk_y1"), g("trk_h")
SHW, STOW = g("sh_w"), g("stow_x")


def state(k):
    """k = 0 上位 +45° / 1 中位 0° / 2 下位 −45°。返回活动边 (Cy, Cz, Dy, Dz)"""
    a = math.radians(45 * (1 - k))
    cy, cz = fy + L * math.cos(a), za + L * math.sin(a)
    return cy, cz, cy, cz - hp


UP, MID, DOWN = state(0), state(1), state(2)

# ================================================================ 画图小工具
fig = plt.figure(figsize=(17, 6.5), dpi=100)


def rbox(ax, x0, y0, w, h, ec, fc=None, ls="-", lw=1.0, alpha=1.0, z=2):
    if fc is not None:
        ax.add_patch(Rectangle((x0, y0), w, h, fc=fc, ec="none", alpha=alpha, zorder=z))
    ax.add_patch(Rectangle((x0, y0), w, h, fc="none", ec=ec, ls=ls, lw=lw, zorder=z + 0.1))


def link(ax, y0, z0, y1, z1, c, lw=12, alpha=1.0, ls="-", z=5):
    ax.plot([y0, y1], [z0, z1], color=c, lw=lw, ls=ls, alpha=alpha, solid_capstyle="round", zorder=z)


def rtext(ax, x, y, s, ang=0, fs=6.4, color="#333", box=True, z=9, ha="center"):
    ax.text(x, y, s, rotation=ang, rotation_mode="anchor", fontsize=fs, color=color, ha=ha, va="center", zorder=z,
            bbox=dict(fc="white", ec="none", alpha=0.8, pad=0.7) if box else None)


def callout(ax, xy, xytext, txt, color="#333", fs=6.4, ha="left", z=9):
    ax.annotate(txt, xy=xy, xytext=xytext, fontsize=fs, color=color, ha=ha, va="center", zorder=z,
                bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.7),
                arrowprops=dict(arrowstyle="-", color=color, lw=0.6, shrinkA=0, shrinkB=2))


def dimh(ax, z, y1, y2, txt, fs=6.3, dz=0.008, z_=9):
    ax.annotate("", (y1, z), (y2, z), arrowprops=dict(arrowstyle="<->", color=C_DIM, lw=0.7, shrinkA=0, shrinkB=0), zorder=z_)
    ax.text((y1 + y2) / 2, z + dz, txt, color=C_DIM, fontsize=fs, ha="center", va="bottom", zorder=z_,
            bbox=dict(fc="white", ec="none", alpha=0.75, pad=0.5))


def dimv(ax, y, z1, z2, txt=None, fs=6.3, rot=90, dx=0.007, ha="left", z_=9):
    ax.annotate("", (y, z1), (y, z2), arrowprops=dict(arrowstyle="<->", color=C_DIM, lw=0.7, shrinkA=0, shrinkB=0), zorder=z_)
    if txt:
        ax.text(y + dx, (z1 + z2) / 2, txt, color=C_DIM, fontsize=fs, ha=ha, va="center", rotation=rot, zorder=z_,
                bbox=dict(fc="white", ec="none", alpha=0.75, pad=0.5))


def beam_profile(ax, y0, y1, fc, ec, z):
    """横梁截面（D19 型材）：前缘顶、底各一道内凹槽，顶唇带钩；顶面一排越梁被动滚轮"""
    LP, HK = 0.006, 0.008                                    # LIP_T、HOOK（T02 假设常量）
    yr, zt0, zb1 = y1 - g("cf_rec"), ZR + BMH - LP - g("cf_slot"), ZR + LP + g("cf_slot")
    pts = [(y0, ZR), (y1, ZR), (y1, ZR + LP), (yr, ZR + LP), (yr, zb1), (y1, zb1),
           (y1, zt0), (yr, zt0), (yr, ZR + BMH - LP), (y1 - LP, ZR + BMH - LP),
           (y1 - LP, ZR + BMH - LP - HK), (y1, ZR + BMH - LP - HK), (y1, ZR + BMH), (y0, ZR + BMH)]
    ax.add_patch(Polygon(pts, closed=True, fc=fc, ec="none", zorder=z))
    ax.add_patch(Polygon(pts, closed=True, fc="none", ec=ec, lw=1.0, zorder=z + 0.1))
    zc = ZR + BMH + 0.003 - 0.010                            # 滚轮：轴线沿 X，高出梁顶 3 mm
    ax.add_patch(Circle((0.71, zc), 0.010, fc="#EDEBE6", ec="#9A9A95", lw=0.8, zorder=z + 0.3))
    ax.plot([0.71], [zc], marker=".", ms=2.5, color="#9A9A95", zorder=z + 0.3)


# ================================================================ ① 侧视
ax = fig.add_axes([0.028, 0.045, 0.545, 0.90])
ax.axis("off")
ax.set_aspect("equal")
ax.set_xlim(0.56, 1.62)
ax.set_ylim(-0.175, 0.535)

ax.plot([0.56, 1.62], [0, 0], color="#555", lw=1.1, zorder=1)                       # 地板
rbox(ax, TKY0, 0, TKY1 - TKY0, TKH, "#C9C6C0", "#EDEAE4", z=1)                      # 履带
beam_profile(ax, BMY0, BMY1, "#DCD9D3", "#C9C6C0", 2)                               # 横梁（D19 型材截面）
rbox(ax, BMY1, ZR, CARY1 - BMY1, 0.31, "#C9C6C0", "#DCD9D3", z=2)                   # 小车板


def draw_state(st, c1, c2, cd, cs, a, ls, lw, z):
    cy, cz, dy, dz = st
    link(ax, fy, za, cy, cz, c1, lw, a, ls, z)                                      # 上连杆
    link(ax, fy, zbm, dy, dz, c2, lw, a, ls, z)                                     # 下连杆
    ax.plot([cy, cy], [dz - 0.012, cz + 0.028], color=cd, lw=8, alpha=a, ls=ls,
            solid_capstyle="round", zorder=z)                                       # 铲根座
    zb, tip = dz - rr, cy + sh_L
    poly = [(cy, zb), (tip, zb), (tip, zb + sh_lip), (tip - 0.10, zb + sh_t), (cy, zb + sh_t)]
    ax.add_patch(Polygon(poly, closed=True, fc=cs, ec="none", alpha=0.25 * a, zorder=z))
    ax.add_patch(Polygon(poly, closed=True, fc="none", ec=cs, lw=1.1, ls=ls, alpha=a, zorder=z + 0.1))


draw_state(MID, "#B5B2AC", "#B5B2AC", "#B5B2AC", "#B5B2AC", 0.85, ":", 7, 3)        # 中位（示意）
draw_state(DOWN, C_1, C_2, "#9A9A95", C_SH, 0.50, (0, (5, 2)), 11, 4)              # 下位
draw_state(UP, C_1, C_2, "#9A9A95", C_SH, 1.0, "-", 13, 5)                         # 上位

for y, z in ((fy, za), (fy, zbm), (UP[0], UP[1]), (UP[0], UP[3])):                  # 铰
    ax.add_patch(Circle((y, z), 0.011, fc="white", ec="#222", lw=1.0, zorder=7))

# 尺寸
dimv(ax, 0.802, zbm, za, "45")
dimh(ax, -0.055, fy, my, "drp_d 70")
dimv(ax, 1.53, 0.0, drp, "drp 140")
n = (-math.sin(math.pi / 4), math.cos(math.pi / 4))
p1 = (fy + n[0] * 0.026, za + n[1] * 0.026)
p2 = (UP[0] + n[0] * 0.026, UP[1] + n[1] * 0.026)
ax.annotate("", p1, p2, arrowprops=dict(arrowstyle="<->", color=C_DIM, lw=0.7, shrinkA=0, shrinkB=0), zorder=9)
rtext(ax, (p1[0] + p2[0]) / 2 + n[0] * 0.018, (p1[1] + p2[1]) / 2 + n[1] * 0.018, "杆长 99（铰心距）", 45, 6.2, C_DIM)

# 杆上的传力标注
mt = ((fy + UP[0]) / 2, (za + UP[1]) / 2)
mb = ((fy + UP[2]) / 2, (zbm + UP[3]) / 2)
rtext(ax, mt[0], mt[1], "T04 上杆（拉）", 45, 6.4, "#8A2E12")
rtext(ax, mb[0], mb[1], "T05 下杆（压）", 45, 6.4, "#0E3F73")

# 说明与外框
callout(ax, (0.68, 0.155), (0.575, 0.345), "横梁（T02 已有）")
rtext(ax, 0.732, 0.236, "越梁滚轮 ×7（T02）", fs=6.0, ha="left")
callout(ax, (0.795, 0.44), (0.575, 0.455), "小车（T03）")
ax.text(0.575, 0.052, "履带（T01）：伸到横梁和小车下面", fontsize=6.0, color="#333", ha="left", va="center", zorder=8)
callout(ax, (0.82, 0.09), (0.575, -0.02), "J04a / J04b 固定铰座（T03）")
callout(ax, (0.898, 0.17), (1.02, 0.455), "J04c / J04d 活动铰（连 T06 铲根座）")
callout(ax, (0.87, 0.19), (1.02, 0.395), "铲低头弯矩 → 上杆受拉 / 下杆受压（力臂 45）")
callout(ax, (1.15, 0.175), (1.02, 0.30), "上位 +45°：铲底 = 横梁底（接件 / 第 2、3 层）")
callout(ax, (1.15, 0.03), (1.02, -0.095), "下位 −45°：铲底低 140（第 1 层 / 等待位贴地）")
callout(ax, (1.35, 0.088), (1.28, 0.205), "中位（示意）：铲板仍水平")
ax.text(1.60, 0.47, "→ 舱壁 / 已码墙方向", fontsize=6.5, color="#444", ha="right", va="center")
ax.text(1.60, 0.012, "地板 z = 0", fontsize=6.0, color="#444", ha="right", va="center")

handles = [Line2D([], [], color=C_1, lw=5, solid_capstyle="round", label="T04 上连杆组（主动）★本任务"),
           Line2D([], [], color=C_2, lw=5, solid_capstyle="round", label="T05 下连杆组（从动）★本任务"),
           Line2D([], [], color="#9A9A95", lw=5, solid_capstyle="round", label="铲根座（T06）/ 皮带铲（T07）· 不在本任务"),
           Line2D([], [], color="#B5B2AC", lw=2, ls=":", label="中位 0°（示意）：铲板仍水平")]
ax.legend(handles=handles, loc="upper left", fontsize=6.2, framealpha=0.9, borderpad=0.5, handlelength=1.6)
ax.set_title("① 侧视（Y 向舱壁；mm）—— 实线 = 上位，虚线 = 下位，点线 = 中位示意", fontsize=9.5, loc="left")

# ================================================================ ② 正视
axB = fig.add_axes([0.575, 0.520, 0.415, 0.435])
axB.axis("off")
axB.set_aspect("equal")
axB.set_xlim(-0.52, 0.52)
axB.set_ylim(-0.025, 0.485)
axB.plot([-0.52, 0.52], [0, 0], color="#555", lw=1.0, zorder=1)


def front_module(ax_, xc, hi):
    a = 1.0 if hi else 0.45
    q1 = C_1 if hi else "#C6C3BD"
    q2 = C_2 if hi else "#C6C3BD"
    rbox(ax_, xc - 0.10, ZR, 0.20, 0.30, "#C9C6C0", "#DCD9D3", alpha=0.75 * a, z=2)
    rbox(ax_, xc - SHW / 2, ZR, SHW, sh_t, C_SH, None, ls=(0, (4, 2)), lw=0.9, alpha=a, z=3)
    for sx in (-0.06, 0.06):
        rbox(ax_, xc + sx - 0.005, za, 0.010, UP[1] - za, q1, q1, alpha=0.85 * a, z=5)
        rbox(ax_, xc + sx - 0.005, zbm, 0.010, UP[3] - zbm, q2, None, ls=(0, (3, 1.5)), lw=1.2, alpha=a, z=6)
    rbox(ax_, xc - 0.065, za - 0.008, 0.130, 0.016, q1, q1, alpha=0.8 * a, z=4)
    rbox(ax_, xc - 0.060, 0.163, 0.120, 0.012, q1, q1, alpha=0.5 * a, z=4)
    rbox(ax_, xc - 0.060, 0.112, 0.120, 0.012, q2, q2, alpha=0.5 * a, z=4)


front_module(axB, STOW, True)
front_module(axB, -STOW, False)
callout(axB, (STOW + 0.06, 0.17), (0.355, 0.425), "T04 上连杆 ×2")
callout(axB, (STOW + 0.06, 0.10), (0.355, 0.36), "T05 下连杆 ×2（虚线）")
callout(axB, (STOW, 0.172), (0.355, 0.295), "驱动轴 + 横向连接件")
dimh(axB, 0.27, STOW - 0.06, STOW + 0.06, "占位 ±60")
axB.text(-0.515, -0.013, "J04 四对连接器原点都在小车中线 x = ±stow_x（右 +250），与铰耳的横向位置无关",
         fontsize=6.0, color="#444", ha="left", va="center")
axB.text(-0.515, 0.462, "左模块：同文件镜像生成（Left side 选项）", fontsize=6.0, color="#444", ha="left", va="center")
axB.set_title("② 正视（mm）—— 每只铲两对连杆；右模块 = T04 / T05 输出件，左模块镜像", fontsize=9.5, loc="left")

# ================================================================ ③ 文字
axC = fig.add_axes([0.575, 0.038, 0.415, 0.445])
axC.axis("off")
axC.set_xlim(0, 1)
axC.set_ylim(0, 1)
lines = [
    ("head", "③ 功能与任务边界"),
    ("body", "功能：让铲有两个高度档位——上位：铲底 = 横梁底（接件 / 第 2、3 层）；下位：铲底低 140"),
    ("body", "（第 1 层 / 等待位贴地）。横梁因此永远不落地 → 履带可以伸到横梁下面（T01 减重的前提）。"),
    ("body", "运动：上、下连杆等长（99）且两端铰心距相等（45）→ 平行四边形，摆动全程铲板保持水平。"),
    ("body", "传力：铲低头弯矩 → 上杆受拉、下杆受压（力臂 45）；下位时重力压向 −45° 硬限位（T03），电机不受力。"),
    ("blank", ""),
    ("head", "T04 铲根上连杆组（主动）　cad/FS_B2_link.fs / b2Link"),
    ("body", "· 左右两根上连杆：10 厚（沿 X）× 25 宽扁杆，杆长 99（铰心距），两端 Ø12 孔（销双剪）"),
    ("body", "· 组内横向连接件（把两杆连成一体；形式待补）+ 驱动轴占位（随上杆转；蜗轮电机在 T03 上）"),
    ("body", "· 连接器 MC_J04a_link_R/L、MC_J04c_link_R/L　（左右各一个 Part Studio）"),
    ("head", "T05 铲根下连杆组（从动）　cad/FS_B2_linklo.fs / b2Linklo"),
    ("body", "· 左右两根下连杆（规格同上；主要受压，屈曲余量 ×31）+ 组内横向连接件"),
    ("body", "· 连接器 MC_J04b_linklo_R/L、MC_J04d_linklo_R/L"),
    ("blank", ""),
    ("body", "不在本任务：小车铰座与下位硬限位（T03）、铲根座 + J12 止推块（T06）、皮带铲（T07）、电机外形（T03）"),
    ("body", "坐标已冻结在 params.py 派生量 j04_*，两侧共用 → 不需要我自定接口"),
    ("body", "占位待补：耳板横向间距（图② ±60 只是示意）、横向连接件形式、销的轴向固定"),
]
y = 0.985
for kind, s in lines:
    if kind == "head":
        axC.text(0.005, y, s, fontsize=7.6, color="#111", ha="left", va="top", weight="bold")
        y -= 0.072
    elif kind == "body":
        axC.text(0.005, y, s, fontsize=6.9, color="#333", ha="left", va="top")
        y -= 0.055
    else:
        y -= 0.028

fig.savefig(OUT, facecolor="white")
print(f"已生成 {OUT}")
