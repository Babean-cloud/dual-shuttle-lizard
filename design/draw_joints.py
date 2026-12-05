"""B2 活动连接（运动副）总览示意图。输出 design/B2_运动副示意.png
① 侧视：全部运动副的位置、轴向与零位（横梁底 = zb_rcv、四杆上位 +45°、铲水平）
② 正视：沿 X 的运动副（横移、四杆销轴）与左右镜像
③ 运动链树：谁挂在谁上（节点 = 刚体 / Part Studio，边 = 运动副 Jxx，括号 = 骨架 §2.4 任务号）
④ 一览表：J01–J18 类型、轴、两端、驱动、任务归属
示意用；数值以 design/B2_骨架.md 参数表为准。用法：
  python -I design/draw_joints.py
（conda base 没装 matplotlib；test_env 的会在保存时崩，别用）"""
import sys, pathlib, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from params import load
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Circle, Polygon, Arc

plt.rcParams["font.sans-serif"] = ["Microsoft YaHei", "SimHei", "DejaVu Sans"]   # 最后一个兜底 → / ⊗ 等符号
plt.rcParams["axes.unicode_minus"] = False
p = load(); g = p.get
OUT = pathlib.Path(__file__).resolve().parent / "B2_运动副示意.png"

C_STR, C_MOV, C_RP, C_BAG = "#5F5E5A", "#1D9E75", "#B0602A", "#EF9F27"
C_J = "#C0392B"        # 运动副标记（红）
TRK, BM, CD, SH = g("trk_y0"), g("bm_y0"), g("cart_y1"), g("sh_y0")
ZR, BMH, TKH, CTOP = g("zb_rcv"), g("bm_h"), g("trk_h"), g("col_top")
XEO = (g("bm_h") / 2)


def rbox(ax, x0, y0, w, h, ec, fc=None, ls="-", lw=1.0, alpha=1.0, z=2):
    if fc is not None:
        ax.add_patch(Rectangle((x0, y0), w, h, fc=fc, ec="none", alpha=alpha, zorder=z))
    ax.add_patch(Rectangle((x0, y0), w, h, fc="none", ec=ec, ls=ls, lw=lw, zorder=z + 0.1))


def jdot(ax, x, y, r=0.011, z=8):            # 销轴（转动副，轴垂直纸面）
    ax.add_patch(Circle((x, y), r, fc="white", ec=C_J, lw=1.3, zorder=z))
    ax.plot([x], [y], marker=".", ms=2.6, color=C_J, zorder=z)


def jcross(ax, x, y, r=0.014, z=8):           # 轴垂直纸面（X 向滑动/转动）
    ax.add_patch(Circle((x, y), r, fc="white", ec=C_J, lw=1.3, zorder=z))
    d = r * 0.72
    ax.plot([x - d, x + d], [y - d, y + d], color=C_J, lw=1.1, zorder=z)
    ax.plot([x - d, x + d], [y + d, y - d], color=C_J, lw=1.1, zorder=z)


def slide(ax, p1, p2, c=C_J, lw=1.5, z=8):    # 滑动副：双向箭头
    ax.annotate("", p1, p2, arrowprops=dict(arrowstyle="<->", color=c, lw=lw, shrinkA=0, shrinkB=0), zorder=z)


def rotz(ax, x, y, r=0.032, c=C_J, z=8):      # 绕竖直轴水平转动
    ax.add_patch(Arc((x, y), 2 * r, 2 * r, angle=0, theta1=40, theta2=320, color=c, lw=1.4, zorder=z))
    a = math.radians(40)
    ax.annotate("", (x + r * math.cos(a - 0.3), y + r * math.sin(a - 0.3)), (x + r * math.cos(a), y + r * math.sin(a)),
                arrowprops=dict(arrowstyle="-|>", color=c, lw=1.1), zorder=z)


def ball(ax, x, y, r=0.013, c=C_J, z=8):      # 球铰
    ax.add_patch(Circle((x, y), r, fc="white", ec=c, lw=1.3, zorder=z))
    ax.add_patch(Circle((x, y), r * 0.35, fc=c, ec="none", zorder=z))


def tag(ax, x, y, s, fs=6.6, c=C_J, ha="center", va="center", z=10, box=True):
    ax.text(x, y, s, fontsize=fs, color=c, ha=ha, va=va, zorder=z,
            bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.6) if box else None)


def note(ax, x, y, s, fs=6.4, c="#333", ha="left", va="center", z=10):
    ax.text(x, y, s, fontsize=fs, color=c, ha=ha, va=va, zorder=z,
            bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.6))


def callout(ax, xy, xytext, txt, c="#333", fs=6.2, ha="left", z=9):
    ax.annotate(txt, xy=xy, xytext=xytext, fontsize=fs, color=c, ha=ha, va="center", zorder=z,
                bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.6),
                arrowprops=dict(arrowstyle="-", color=c, lw=0.6, shrinkA=0, shrinkB=2))


fig = plt.figure(figsize=(17.5, 9.8), dpi=100)

# ================================================================ ① 侧视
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
    ax.add_patch(Circle((0.71, zc), 0.002, fc="#9A9A95", ec="none", zorder=z + 0.3))


axA = fig.add_axes([0.012, 0.495, 0.545, 0.485])
axA.axis("off"); axA.set_aspect("equal")
axA.set_xlim(-1.16, 1.70); axA.set_ylim(-0.115, 1.22)
axA.plot([-1.16, 1.70], [0, 0], color="#444", lw=1.4, zorder=1)                    # 地板
rbox(axA, -1.16, -0.055, 2.86, 0.055, "none", "#EEE", alpha=0.7, z=1)

rbox(axA, TRK, 0, g("trk_y1") - TRK, TKH, C_STR, "#EDEAE4", z=1)                   # 履带
note(axA, TRK + 0.05, -0.032, "J01 履带 ×3（T01）", 6.4)
rbox(axA, g("y_bat") - 0.08, 0.015, 0.16, 0.09, "#666", "#999", alpha=0.6, z=2)    # 电池
note(axA, g("y_bat"), 0.145, "电池 + 车尾驱动（T01，配重）", 6.0, ha="center")
rbox(axA, g("col_y1") - g("col_d"), TKH, g("col_d"), CTOP - TKH, C_STR, "#E6E3DD", z=2)   # 立柱
axA.plot([g("col_y1") - g("col_d") / 2, g("brace_y")], [CTOP - 0.03, TKH], color=C_STR, lw=2.2, zorder=2)
slide(axA, (g("col_y1") + 0.045, TKH + 0.02), (g("col_y1") + 0.045, CTOP - 0.05))   # J07
tag(axA, g("col_y1") + 0.045, 0.75, "J07", 7.2)
note(axA, g("col_y1") + 0.075, 0.60, "升降 Z（T01 导轨 / T02 滑块）", 6.2)
axA.plot([g("col_y1") - 0.008] * 2, [TKH, CTOP], color="#7A5AC8", lw=1.6, ls=(0, (2, 1.6)), zorder=3)   # J08 链
note(axA, g("col_y1") - 0.025, 0.44, "J08 提升链 + 车尾抱闸电机（T01/T02，传动）", 6.2, ha="right")

beam_profile(axA, g("bm_y0"), g("bm_y1"), "#DCF0E6", C_MOV, 4)                     # 横梁（D19 型材截面）
note(axA, 0.687, 0.150, "横梁（T02）", 6.4, ha="left")
rbox(axA, g("bm_y1") - 0.020, ZR + BMH, 0.020, 0.010, "#C0A000", "#E8D060", z=4)   # J11 齿条（顶面前缘）
tag(axA, 0.742, 0.256, "J11", 6.6)
note(axA, 0.752, 0.256, "齿条（前缘，T02/T03）", 6.0, ha="left")
note(axA, 0.735, 0.236, "越梁滚轮 ×7（T02）", 6.0, ha="left")
jdot(axA, g("j09_y"), g("j09_z"), 0.013)                                           # J09
callout(axA, (g("j09_y"), g("j09_z")), (1.06, 0.42), "J09 翻折段铰 ×2（Y 转，两端）· T02/T08")

rbox(axA, g("bm_y0") + g("bm_d"), ZR, g("sc_d"), 0.30, C_MOV, "#DCF0E6", z=4)      # 小车
callout(axA, (g("bm_y1") + 0.02, ZR + 0.26), (1.06, 0.54), "小车 R/L（T03）：拉/推轮 + 承重/防抬轮 + 伺服")
jcross(axA, g("bm_y1"), g("j10_z"))                                                # J10
tag(axA, g("bm_y1") - 0.035, g("j10_z") + 0.012, "J10", 6.6, ha="right")
note(axA, g("bm_y1") - 0.055, g("j10_z") + 0.012, "横移 X（竖轴滚轮组，轴入纸面）", 6.0, ha="right")

# 四杆（零位上位 +45°）
A, B, C, D = (0.82, g("j04a_z")), (0.82, g("j04b_z")), (g("j04_moving_y"), g("j04c_z")), (g("j04_moving_y"), g("j04d_z"))
axA.plot([A[0], C[0]], [A[1], C[1]], color=C_MOV, lw=2.6, zorder=6)
axA.plot([B[0], D[0]], [B[1], D[1]], color=C_MOV, lw=2.6, zorder=6)
for pt in (A, B, C, D):
    jdot(axA, pt[0], pt[1])
tag(axA, 0.855, 0.168, "J04", 6.8)
callout(axA, (0.855, 0.168), (1.10, 0.30), "J04 平行四杆 ×4 销（X 转，±45° 硬限位）· T03–T06")

rbox(axA, 0.872, 0.150, 0.030, 0.062, "#888", "#CCC", z=5)                         # 铲根座
callout(axA, (0.890, 0.165), (1.10, 0.225), "J04c/d 活动铰 + J12 铲根铰 / 止推面；J13 推杆（只画座）· T06/T07")
tag(axA, 0.884, 0.228, "J12", 6.4)

ZB, TIP = ZR, SH + g("sh_L")
axA.add_patch(Polygon([(SH, ZB), (TIP, ZB), (TIP, ZB + g("sh_lip")), (TIP - 0.10, ZB + g("sh_t")), (SH, ZB + g("sh_t"))],
                      closed=True, fc="#DCF0E6", ec=C_MOV, lw=1.2, zorder=5))      # 皮带铲
callout(axA, (1.30, ZB + 0.02), (1.06, 0.12), "皮带铲 R/L（T07）")
axA.annotate("", (0.98, ZB + 0.052), (1.46, ZB + 0.052), arrowprops=dict(arrowstyle="<->", color=C_J, lw=1.2), zorder=8)
tag(axA, 1.16, ZB + 0.075, "J14 主带（不做动画，T07）", 6.0)
slide(axA, (0.96, ZB + 0.024), (1.42, ZB + 0.024), lw=1.2)
tag(axA, 1.05, ZB - 0.030, "J15 拖车滑移 Y（T07/T10）", 6.0)
rotz(axA, SH + 0.42, ZB + g("pad_z"))
axA.plot([SH + 0.05, SH + 0.42], [ZB + g("pad_z")] * 2, color="#666", lw=2.0, zorder=6)
ball(axA, SH + 0.05, ZB + g("pad_z"))
tag(axA, SH + 0.42, ZB + g("pad_z") + 0.082, "J16 摆臂（Z 转，停放位）", 6.0)
note(axA, SH + 0.05, ZB + g("pad_z") + 0.030, "J17 球铰（T11/T12）", 6.0, ha="left")
axA.plot([0.878, 0.915], [0.208, 0.182], color=C_J, lw=1.0, ls=(0, (2, 1.4)), zorder=7)
tag(axA, 0.935, 0.207, "J13", 6.4)

# 甲板 / 过渡带 / FPC
dky, fz, crest = g("dk_y0"), g("fpc_z"), ZR + BMH + 0.01
axA.plot([dky, g("bm_y0")], [fz, crest], color=C_RP, lw=4.5, alpha=0.8, solid_capstyle="round", zorder=3)
note(axA, -0.30, fz + 0.032, "J03 单道甲板带（正反转 / T01；头部 = 爬坎辊）", 6.2, ha="center")
rbox(axA, -1.02, 0.183, 0.42, 0.042, C_RP, "#F3E2D6", ls=(0, (4, 2)), z=3)         # 过渡带（示意截断）
note(axA, -0.81, 0.250, "过渡带（T09，可拆；长 1.2，示意截断）", 6.0, ha="center")
slide(axA, (-0.655, 0.204), (-0.505, 0.204), lw=1.3)
tag(axA, -0.58, 0.238, "J18 鼻口 Y 滑动（T01/T09）", 6.0)
rbox(axA, -1.145, 0.190, 0.115, 0.02, "#888", "#CCC", z=3)                         # FPC
note(axA, -1.13, 0.245, "FPC 链（外部）", 6.0, ha="left")
tag(axA, -1.00, 0.204, "J02", 6.4)

# 图例
lg = [("slide", "双箭头 = 滑动（只能沿箭头来回）"), ("cross", "圆圈× = 运动轴垂直纸面（X 向）"),
      ("dot", "⊙ = 销轴（转动）"), ("rot", "双弧 = 绕竖直轴水平摆动"), ("ball", "黑点环 = 球铰")]
lx, ly = -1.12, 1.155
for i, (k, s) in enumerate(lg):
    yy = ly - i * 0.075
    if k == "slide":
        slide(axA, (lx, yy), (lx + 0.07, yy))
    elif k == "cross":
        jcross(axA, lx + 0.035, yy)
    elif k == "dot":
        jdot(axA, lx + 0.035, yy)
    elif k == "rot":
        rotz(axA, lx + 0.035, yy, 0.028)
    else:
        ball(axA, lx + 0.035, yy)
    note(axA, lx + 0.10, yy, s, 6.2)
axA.text(-1.12, 1.30, "① 侧视（右 = 舱壁方向）· 零位：横梁底 = zb_rcv、四杆上位 +45°、铲水平",
         fontsize=9.5, ha="left", va="center")
axA.text(1.68, 1.16, "已码墙 →", fontsize=6.5, color="#444", ha="right", va="center")

# ================================================================ ② 正视
axC = fig.add_axes([0.012, 0.035, 0.545, 0.415])
axC.axis("off"); axC.set_aspect("equal")
axC.set_xlim(-0.86, 0.86); axC.set_ylim(-0.09, 1.42)
axC.plot([-0.86, 0.86], [0, 0], color="#444", lw=1.2, zorder=1)
for xc in (-g("trk_xc"), 0, g("trk_xc")):
    rbox(axC, xc - g("trk_w") / 2, 0, g("trk_w"), TKH, C_STR, "#EDEAE4", z=1)
note(axC, 0, -0.045, "J01 履带 ×3；两侧履带架内装电池 / 提升电机（T01）", 6.2, ha="center")
for s in (-1, 1):
    rbox(axC, s * g("col_x") - g("col_b") / 2, TKH, g("col_b"), CTOP - TKH, C_STR, "#E6E3DD", z=2)
callout(axC, (g("col_x"), 0.55), (0.30, 1.30), "立柱 + HGR20 导轨（T01）")
slide(axC, (0.02, 0.32), (0.02, 1.02))
tag(axC, 0.02, 0.72, "J07 升降 Z", 6.4, c=C_J)
rbox(axC, -g("bm_L") / 2, ZR, g("bm_L"), BMH, C_MOV, "#DCF0E6", z=3)
note(axC, 0, ZR + BMH + 0.10, "横梁主段（T02，两端还有翻折段）", 6.4, ha="center")
slide(axC, (-0.70, ZR + BMH + 0.055), (0.70, ZR + BMH + 0.055))
tag(axC, 0.16, ZR + BMH + 0.055, "J10 横移 X（两小车各自独立）", 6.4)
for s in (-1, 1):
    xm = s * g("stow_x")
    rbox(axC, xm - g("sc_w") / 2, ZR, g("sc_w"), 0.30, C_MOV, "#DCF0E6", z=4)
    rbox(axC, xm - g("sh_w") / 2, ZR - 0.012, g("sh_w"), 0.012, C_MOV, "#DCF0E6", ls=(0, (3, 2)), z=4)
    jdot(axC, xm, 0.115, 0.013)
    axC.text(xm, ZR + 0.245, "小车 + 铲（T03/T07）", fontsize=6.0, ha="center", color="#333", zorder=9,
             bbox=dict(fc="white", ec="none", alpha=0.8, pad=0.5))
tag(axC, -g("stow_x") - 0.16, 0.115, "J04 销 ×4", 6.4)
note(axC, -g("stow_x"), -0.045, "连接器原点在此（±stow_x）；连杆实体在两侧 ±60（T04/T05）", 6.0, ha="center")
axC.text(-0.84, 1.395, "② 正视（从车尾看）· 左右件由同一 feature 的 Left side 选项镜像生成，连接器 z 轴朝外",
         fontsize=9.5, ha="left", va="center")

# ================================================================ ③ 运动链树
axB = fig.add_axes([0.565, 0.505, 0.425, 0.475])
axB.axis("off"); axB.set_xlim(0, 1); axB.set_ylim(0, 1)


def node(ax, x, y, w, h, t1, t2="", fc="#EAF0F8", ec="#5F7FA8", fs1=6.5, fs2=6.0):
    ax.add_patch(Rectangle((x - w / 2, y - h / 2), w, h, fc=fc, ec=ec, lw=0.9, zorder=3))
    ax.text(x, y + (h * 0.17 if t2 else 0), t1, fontsize=fs1, ha="center", va="center", zorder=4)
    if t2:
        ax.text(x, y - h * 0.24, t2, fontsize=fs2, ha="center", va="center", color="#555", zorder=4)


def edge(ax, x, y1, y2, txt, c=C_J, fs=6.2):
    ax.plot([x, x], [y1, y2], color=c, lw=1.1, zorder=2)
    ax.annotate("", (x, y1), (x, y2), arrowprops=dict(arrowstyle="-|>", color=c, lw=1.0, shrinkA=0, shrinkB=0), zorder=2)
    ax.text(x + 0.012, (y1 + y2) / 2, txt, fontsize=fs, color=c, ha="left", va="center", zorder=4,
            bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.5))


XC, WC = 0.215, 0.315
NODES = [
    (0.965, "舱地板 / 地面", "", "#F2F2F2", "#888"),
    (0.875, "B2_base 底盘", "T01  履带×3 + 车架 + 立柱 + 甲板 + 车尾电机", "#EAF0F8", "#5F7FA8"),
    (0.775, "B2_lift 升降架", "T02（已有）  滑架 + 横梁 + V 导轨", "#EAF0F8", "#5F7FA8"),
    (0.675, "B2_cart_R/L 小车", "T03  导向滚轮组 + 齿轮 + 四杆电机", "#DCF0E6", "#3E8E6A"),
    (0.575, "B2_link / linklo 四杆连杆", "T04 / T05  上、下连杆各两对", "#DCF0E6", "#3E8E6A"),
    (0.475, "B2_drop 铲根座", "T06  活动边 + 止推块 + 推杆座", "#DCF0E6", "#3E8E6A"),
    (0.375, "B2_shovel 皮带铲", "T07  铲框 + 主带 + 鼻辊 + 拖车导轨", "#DCF0E6", "#3E8E6A"),
    (0.275, "B2_puller 吸盘拖车", "T10  滑块×2 + 摆臂轴座 + 分度盘", "#DCF0E6", "#3E8E6A"),
    (0.175, "B2_arm 摆臂", "T11  钢方管臂", "#DCF0E6", "#3E8E6A"),
    (0.075, "B2_pad 吸盘", "T12  背板 + 泡沫圈 + 摩擦圈", "#DCF0E6", "#3E8E6A"),
]
for yy, t1, t2, fc, ec in NODES:
    node(axB, XC, yy, WC, 0.082, t1, t2, fc, ec)
E = ["J01 履带（平面）", "J07 升降 Z 滑动 / J08 提升链（＋J09 翻折在右）", "J10 横梁导向（竖轴滚轮）+ J11 齿条",
     "J04a/b X 转（蜗轮电机在 T03）", "J04c/d X 转（闭环保持水平）", "J12 X 转 / J13 推杆座",
     "J15 Y 滑动（同步带）", "J16 Z 转（＋分度锁销）", "J17 球铰（±50°，被动）"]
for i, txt in enumerate(E):
    edge(axB, XC, NODES[i][0] - 0.041, NODES[i + 1][0] + 0.041, txt)

XR = 0.775
node(axB, XR, 0.975, 0.33, 0.052, "FPC 链（外部）", "旧系统：拖曳双耳 + 48 V / CAN", "#F2F2F2", "#888")
node(axB, XR, 0.875, 0.33, 0.082, "B2_bridge 过渡带", "T09  可拆卸：鼻辊 + 鼻口轮×4 + 落地轮", "#FDF3E7", "#B0602A")
node(axB, XR, 0.775, 0.33, 0.082, "B2_fold_R/L 翻折梁", "T08  短箱梁 + 承压面 + 斜接导轨", "#FDF3E7", "#B0602A")
# J02：过渡带后端接 FPC 最前一节（无箭头：过渡带同时挂在 FPC 和甲板上）
axB.plot([XR, XR], [0.916, 0.949], color="#888", lw=1.1, zorder=2)
axB.text(XR + 0.010, 0.933, "J02 双耳（FPC 接口）", fontsize=6.2, color="#666", ha="left", va="center", zorder=4,
         bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.5))
# J18：过渡带鼻口骑在甲板 C 形导轨上（相对 B2_base，被动滑动）
axB.plot([XC + WC / 2 + 0.002, XR - 0.167], [0.875, 0.875], color=C_RP, lw=1.1, ls=(0, (3, 2)), zorder=2)
axB.text(0.44, 0.906, "J18 鼻口 Y 滑动（被动，可拆）", fontsize=6.2, color=C_RP, ha="center", va="center", zorder=4,
         bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.5))
# J09：翻折梁铰在升降架端部（相对 B2_lift，Y 转，两端各一）
axB.plot([XC + WC / 2 + 0.002, XR - 0.167], [0.775, 0.775], color=C_RP, lw=1.1, zorder=2)
axB.text(0.44, 0.798, "J09 翻折 Y 转（两端）", fontsize=6.2, color=C_RP, ha="center", va="center", zorder=4,
         bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.5))
axB.text(0.015, 1.015, "③ 运动链树：箭头 = 谁挂在谁上；每条边 = 一个运动副（J 编号）",
         fontsize=9.5, ha="left", va="center")
axB.text(0.015, 0.005, "传动（算内部，不另加自由度）：J03 甲板带正反转、J08 提升链、J11 齿轮齿条、J14 铲主带；\n"
                       "辅助（本轮只画安装座，不画跨铰接的杆）：J13 铲板折叠推杆、翻折段推杆。J05 / J06 已随 v4 作废。",
         fontsize=6.2, ha="left", va="bottom", color="#444", zorder=4)

# ================================================================ ④ 一览表
axD = fig.add_axes([0.565, 0.028, 0.425, 0.465])
axD.axis("off"); axD.set_xlim(0, 1); axD.set_ylim(0, 1)
axD.text(0.005, 1.02, "④ 运动副一览表（编号与 design/B2_运动副.md 一致）", fontsize=9.5, ha="left", va="center")
XS = [0.005, 0.050, 0.270, 0.485, 0.720, 0.900]
HD = ["编号", "名称", "类型 / 轴", "谁挂谁（两端刚体）", "驱动", "任务"]
ROWS = [
    ("J01", "履带驱动 ×3", "平面（滚动 / 接地）", "舱地板 → B2_base", "车尾电机 + 抱闸", "T01"),
    ("J02", "FPC 拖曳双耳", "被动销（俯仰 / 偏摆）", "FPC → 过渡带后端", "—", "T09"),
    ("J03", "单道甲板带", "带（正反转，内部）", "甲板尾滚筒 → 头部滚筒", "尾部电动滚筒", "T01"),
    ("J04", "铲根平行四杆", "转动 X ×4，±45° 硬限位", "cart → link / linklo → drop", "蜗轮电机（T03）", "T03–T06"),
    ("J07", "立柱升降", "滑动 Z", "base 导轨 → lift 滑块 ×2", "提升电机 + 链 J08", "T01/T02"),
    ("J08", "提升链 ×2 + 水平链", "链（传动）", "base 链轮 → lift 链固定点", "车尾抱闸电机", "T01/T02"),
    ("J09", "翻折段铰 ×2", "转动 Y + 下缘承压", "lift 端部 → fold", "自锁推杆（只画座）", "T02/T08"),
    ("J10", "横梁导向 ×2", "滑动 X（拉/推轮竖轴；承重/防抬轮横轴）", "lift 横梁上下槽 → cart 滚轮组", "伺服 + 齿条 J11", "T02/T03"),
    ("J11", "齿轮齿条 ×2", "齿条（传动）", "横梁顶面前缘 → cart 小齿轮", "48 V 伺服", "T02/T03"),
    ("J12", "铲根铰 + 止推面", "转动 X + 承压", "drop 铰耳 / 止推块 → shovel 根部块", "—（推杆不承力）", "T06/T07"),
    ("J13", "铲板折叠推杆 ×2", "辅助（自锁，只画座）", "drop 推杆座 → shovel 耳座", "电推杆", "T06/T07"),
    ("J14", "铲主带 ×2", "带（内部）", "根部 Ø50 滚筒 → 鼻辊", "滚筒电机", "T07"),
    ("J15", "拖车滑台 ×2", "滑动 Y", "shovel 远心侧导轨 → puller 2 滑块", "GT2 同步带", "T07/T10"),
    ("J16", "摆臂摆动 ×2", "转动 Z + 分度锁销", "puller 转轴座 → arm 转轴", "蜗轮电机（自锁）", "T10/T11"),
    ("J17", "吸盘球铰 ×2", "球 ±50°（被动柔顺）", "arm 球座 → pad 球头", "—", "T11/T12"),
    ("J18", "过渡带鼻口", "滑动 Y（被动、可拆）", "甲板 C 形导轨 → bridge 鼻口轮 ×4", "—（止挡传力）", "T01/T09"),
]
rh = 0.052
axD.plot([0, 1], [0.958, 0.958], color="#999", lw=0.6)
for x, t in zip(XS, HD):
    axD.text(x, 0.980, t, fontsize=6.3, ha="left", va="center", zorder=3, color="#185FA5")
for i, (a, b, c, d, e, f) in enumerate(ROWS):
    yy = 0.928 - i * rh
    fc = "#F6F6F6" if i % 2 else "white"
    axD.add_patch(Rectangle((0, yy - rh * 0.5), 1, rh * 0.94, fc=fc, ec="none", zorder=1))
    for x, t, col in ((XS[0], a, C_J), (XS[1], b, "#222"), (XS[2], c, "#222"), (XS[3], d, "#222"), (XS[4], e, "#222"), (XS[5], f, "#185FA5")):
        axD.text(x, yy, t, fontsize=6.1, ha="left", va="center", zorder=3, color=col)
axD.text(0.005, 0.052, "示意用：只列活动连接；载荷、选型和余量见 B2_骨架.md 的 CHECK 块与 B2_运动副.md；J04 = a–d 四个销（见 ①②）。",
         fontsize=6.0, color="#666", ha="left", va="center")

fig.savefig(OUT, facecolor="white")
print(f"已生成 {OUT}")
