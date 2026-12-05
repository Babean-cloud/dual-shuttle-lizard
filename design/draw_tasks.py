"""本次交付三件（T09 过渡带 / T11 摆臂 / T12 吸盘）的位置与作用示意。
① 全机侧视（标出三件在哪）② T09 详图（FPC 到甲板的搭接）③ T11 俯视（4 个工作位）
④ T12 正视（结构分层）⑤ 文字：三件的作用与状态。
示意用；数值以 design/B2_骨架.md 与 cad/FS_B2_*.fs 为准。用法：
  python -I design/draw_tasks.py
"""
import sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from params import load
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Circle, Polygon, Ellipse

plt.rcParams["font.sans-serif"] = ["Microsoft YaHei", "SimHei"]
plt.rcParams["axes.unicode_minus"] = False
p = load(); g = p.get
OUT = pathlib.Path(__file__).resolve().parent / "B2_三件示意.png"

C_STR, C_MOV, C_RP, C_BAG = "#5F5E5A", "#1D9E75", "#B0602A", "#EF9F27"
C_T = "#8E44AD"                       # 本次交付
C_1, C_2, C_3, C_4 = "#D85A30", "#1D6FBF", "#2E8B57", "#9A9A95"

ZRC, BMH, FCZ = g("zb_rcv"), g("bm_h"), g("fpc_z")     # 0.14 / 0.085 / 0.20
CREST = ZRC + BMH + 0.010                              # 甲板头部带面 0.235
BRL = g("br_L")                                        # 1.2


def zb(y):   # 过渡带带面高（零位：鼻口 y=0）
    zN = FCZ + (CREST - FCZ) * (0 - g("dk_y0")) / (g("bm_y0") - g("dk_y0")) + g("br_lip")
    return FCZ + (zN - FCZ) * (y + BRL) / BRL


def zd(y):   # 甲板带面高
    return FCZ + (CREST - FCZ) * (y - g("dk_y0")) / (g("bm_y0") - g("dk_y0"))


def rbox(ax, x0, y0, w, h, ec, fc=None, ls="-", lw=1.0, alpha=1.0, z=2):
    if fc is not None:
        ax.add_patch(Rectangle((x0, y0), w, h, fc=fc, ec="none", alpha=alpha, zorder=z))
    ax.add_patch(Rectangle((x0, y0), w, h, fc="none", ec=ec, ls=ls, lw=lw, zorder=z + 0.1))


def note(ax, x, y, s, fs=6.2, c="#333", ha="left", va="center", z=10, box=True):
    ax.text(x, y, s, fontsize=fs, color=c, ha=ha, va=va, zorder=z,
            bbox=dict(fc="white", ec="none", alpha=0.85, pad=0.5) if box else None)


def callout(ax, xy, xytext, txt, c="#333", fs=6.1, ha="left", z=9):
    ax.annotate(txt, xy=xy, xytext=xytext, fontsize=fs, color=c, ha=ha, va="center", zorder=z,
                bbox=dict(fc="white", ec="none", alpha=0.88, pad=0.5),
                arrowprops=dict(arrowstyle="-", color=c, lw=0.6, shrinkA=0, shrinkB=2))


def slide(ax, p1, p2, c=C_T, lw=1.4, z=8):
    ax.annotate("", p1, p2, arrowprops=dict(arrowstyle="<->", color=c, lw=lw, shrinkA=0, shrinkB=0), zorder=z)


def dimv(ax, x, z1, z2, txt, fs=6.0, dx=0.008, ha="left", z=9, col=C_T):
    ax.annotate("", (x, z1), (x, z2), arrowprops=dict(arrowstyle="<->", color=col, lw=0.7, shrinkA=0, shrinkB=0), zorder=z)
    ax.text(x + dx, (z1 + z2) / 2, txt, color=col, fontsize=fs, ha=ha, va="center", zorder=z)


def dimh(ax, z, x1, x2, txt, fs=6.0, dz=0.006, z_=9, col=C_T):
    ax.annotate("", (x1, z), (x2, z), arrowprops=dict(arrowstyle="<->", color=col, lw=0.7, shrinkA=0, shrinkB=0), zorder=z_)
    ax.text((x1 + x2) / 2, z + dz, txt, color=col, fontsize=fs, ha="center", va="bottom", zorder=z_)


fig = plt.figure(figsize=(17.5, 10), dpi=100)

# ================================================================ ① 全机侧视
axA = fig.add_axes([0.02, 0.565, 0.52, 0.396])
axA.axis("off"); axA.set_aspect("equal")
axA.set_xlim(-1.48, 1.78); axA.set_ylim(-0.12, 1.30)
axA.plot([-1.48, 1.78], [0, 0], color="#444", lw=1.3, zorder=1)
TRK, TKY1, TKH = g("trk_y0"), g("trk_y1"), g("trk_h")
rbox(axA, TRK, 0, TKY1 - TRK, TKH, "#9A9A95", "#EDEAE4")
note(axA, TRK + 0.11, -0.055, "履带 ×3（T01）", 6.0)
CY1, CD, CTOP = g("col_y1"), g("col_d"), g("col_top")
rbox(axA, CY1 - CD, TKH, CD, CTOP - TKH, C_STR, "#E6E3DD")
axA.plot([CY1 - CD / 2, g("brace_y")], [CTOP - 0.03, TKH], color=C_STR, lw=2.0, zorder=2)
note(axA, CY1 + 0.05, 0.60, "立柱 + 斜撑（T01）", 6.0)
BMY0, BMY1 = g("bm_y0"), g("bm_y1")
rbox(axA, BMY0, ZRC, BMY1 - BMY0, BMH, C_MOV, "#DCF0E6")
note(axA, BMY1 + 0.14, 0.30, "横梁 + 小车（T02/T03）", 6.0)
CARY1, SHY0, SHL = g("cart_y1"), g("sh_y0"), g("sh_L")
axA.plot([CARY1, SHY0], [g("j04a_z"), g("j04c_z")], color=C_MOV, lw=2.2, zorder=4)
axA.plot([CARY1, SHY0], [g("j04b_z"), g("j04d_z")], color=C_MOV, lw=2.2, zorder=4)
tip = SHY0 + SHL
axA.add_patch(Polygon([(SHY0, ZRC), (tip, ZRC), (tip, ZRC + g("sh_lip")), (tip - 0.10, ZRC + g("sh_t")), (SHY0, ZRC + g("sh_t"))],
                      closed=True, fc="#DCF0E6", ec=C_MOV, lw=1.1, zorder=3))
axA.plot([g("dk_y0"), BMY0], [zd(g("dk_y0")), zd(BMY0)], color=C_RP, lw=4.0, alpha=0.85, zorder=3)
note(axA, 0.34, 0.305, "单道甲板（T01，固定）", 6.1)
rbox(axA, -1.48, 0.18, 0.20, 0.04, "#888", "#CCC")
note(axA, -1.38, 0.245, "FPC 链（旧系统）", 6.0, ha="center")
# 过渡带
axA.add_patch(Polygon([(-BRL, zb(-BRL)), (0, zb(0)), (0, zb(0) - 0.076), (-BRL, zb(-BRL) - 0.076)],
                      closed=True, fc="#F6E0CE", ec=C_RP, lw=1.2, alpha=0.9, zorder=5))
axA.add_patch(Circle((-BRL + 0.025, zb(-BRL + 0.025) - 0.027), 0.025, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
axA.add_patch(Circle((-1.10, 0.04), 0.04, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
axA.add_patch(Circle((-0.006, zb(-0.006) - 0.008), 0.006, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
axA.add_patch(Ellipse((-0.60, 0.185), 1.30, 0.30, fill=False, ec=C_T, lw=1.6, ls=(0, (5, 2)), zorder=9))
note(axA, -0.60, 0.375, "T09 过渡带（本次）", 7.0, c=C_T, ha="center")
axA.add_patch(Ellipse((1.19, 0.163), 0.78, 0.26, fill=False, ec=C_T, lw=1.6, ls=(0, (5, 2)), zorder=9))
note(axA, 1.19, 0.335, "T11 摆臂 + T12 吸盘（本次）", 7.0, c=C_T, ha="center")
slide(axA, (-0.38, 0.258), (0.16, 0.258))
note(axA, 0.20, 0.258, "J18 鼻口滑动", 6.0, c=C_T)
rbox(axA, 1.60, 0.0, 0.16, 0.33, C_BAG, "#F7E3C8", alpha=0.9)
rbox(axA, 1.60, 0.33, 0.16, 0.33, C_BAG, "#F7E3C8", alpha=0.9)
note(axA, 1.68, 0.72, "已码墙 →", 6.2, ha="center")
axA.text(0, 1.01, "① 全机侧视（右 = 舱壁）：本次三件的位置", fontsize=9.5, ha="left", va="bottom", transform=axA.transAxes)

# ================================================================ ② T09 详图（侧视条）
axB = fig.add_axes([0.56, 0.685, 0.42, 0.151])
axB.axis("off"); axB.set_aspect("equal")
axB.set_xlim(-1.44, 0.24); axB.set_ylim(-0.045, 0.30)
axB.plot([-1.44, 0.24], [0, 0], color="#444", lw=1.0, zorder=1)
rbox(axB, -1.44, 0.18, 0.20, 0.04, "#888", "#CCC")
note(axB, -1.35, 0.235, "FPC", 6.0, ha="center")
# 侧梁 + 带面
axB.add_patch(Polygon([(-BRL, zb(-BRL)), (0, zb(0)), (0, zb(0) - 0.076), (-BRL, zb(-BRL) - 0.076)],
                      closed=True, fc="#F6E0CE", ec=C_RP, lw=1.1, zorder=4))
axB.plot([-BRL, 0], [zb(-BRL) + 0.002, zb(0) + 0.002], color=C_RP, lw=2.2, zorder=5)
axB.add_patch(Circle((-BRL + 0.025, zb(-BRL + 0.025) - 0.027), 0.025, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
axB.add_patch(Circle((-1.10, 0.04), 0.04, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
rbox(axB, -1.208, 0.07, 0.016, 0.065, C_RP, "#F1E0D4")
axB.add_patch(Circle((-1.2, 0.09), 0.010, fc="white", ec=C_RP, lw=0.8, zorder=7))
axB.add_patch(Circle((-0.006, zb(-0.006) - 0.008), 0.006, fc="#EDEBE6", ec=C_RP, lw=0.8, zorder=6))
for ya in (-0.08, -0.20):
    axB.add_patch(Circle((ya, zb(ya) - 0.028), 0.020, fc="#EDEBE6", ec=C_RP, lw=0.9, zorder=6))
    axB.add_patch(Circle((ya, zb(ya) - 0.028), 0.004, fc="#888", ec="none", zorder=7))
rbox(axB, -0.155, zb(-0.14) - 0.045, 0.030, 0.030, "#999", "#DDD")
rbox(axB, -1.05, 0.110, 0.49, 0.025, "#999", "#E3E3DD", alpha=0.9)
note(axB, -0.50, 0.122, "短拖链", 5.8, ha="left")
# 甲板 + C 形导轨（T01，待对位）
axB.plot([g("dk_y0"), 0.24], [zd(g("dk_y0")), zd(0.24)], color=C_RP, lw=2.6, alpha=0.7, zorder=3)
axB.plot([g("dk_y0"), 0.24], [0.212, 0.212], color="#999", lw=0.8, ls=(0, (3, 2)), zorder=3)
axB.plot([g("dk_y0"), 0.24], [0.188, 0.188], color="#999", lw=0.8, ls=(0, (3, 2)), zorder=3)
note(axB, 0.235, 0.152, "甲板 C 形导轨（T01）", 5.8, ha="right", c="#666")
slide(axB, (-0.45, 0.268), (0.20, 0.268))
note(axB, 0.00, 0.290, "J18 鼻口滑动（被动）", 6.2, c=C_T, ha="center")
dimv(axB, 0.045, 0.2161, 0.2311, "15", fs=5.8)
callout(axB, (-1.196, 0.088), (-1.42, 0.255), "后端双耳接 FPC（销 Ø20）")
callout(axB, (-1.175, 0.175), (-1.43, 0.290), "尾部滚筒 Ø50", ha="left")
callout(axB, (-1.10, 0.045), (-0.86, -0.028), "落地轮 Ø80 ×2（拆装时在地上滚）")
callout(axB, (-0.14, 0.198), (0.235, 0.075), "鼻口轮 Ø40 ×4 骑在导轨上", ha="right")
callout(axB, (-0.14, 0.19), (-0.32, 0.03), "PH 快拆锁销（占位）")
axB.text(0, 1.02, "② T09 过渡带（本次）详图：FPC 与甲板之间的可拆卸搭接（长 1200）", fontsize=9.5, ha="left", va="bottom", transform=axB.transAxes)

# ================================================================ ③ T11 俯视
axC = fig.add_axes([0.02, 0.035, 0.36, 0.47])
axC.axis("off"); axC.set_aspect("equal")
axC.set_xlim(0.66, 1.66); axC.set_ylim(0.0, 0.76)
SHX, SHW = g("stow_x"), g("sh_w")          # 0.25 / 0.46
rbox(axC, SHY0, SHX - SHW / 2, SHL, SHW, C_MOV, "#DCF0E6")
rbox(axC, SHY0, SHX + SHW / 2 - 0.04, SHL, 0.04, "#3E8E6A", "#BFE3D0")
note(axC, SHY0 + SHL + 0.01, SHX + SHW / 2 - 0.02, "远心侧梁（T07）", 5.9, ha="right")
axC.plot([SHY0, SHY0 + SHL], [SHX, SHX], ls=(0, (4, 3)), color="#888", lw=0.8, zorder=2)
note(axC, SHY0 + 0.02, SHX - 0.10, "铲中线 x = 250", 5.9)
X_PIV, Y_PIV = SHX + SHW / 2 + g("arm_off"), SHY0 + 0.11      # 530 / 1000
ARM_L = X_PIV - SHX                                            # 280
rbox(axC, Y_PIV - 0.05, X_PIV - 0.035, 0.10, 0.07, C_T, "#F1E3F7", alpha=0.9)
ARMS = [(Y_PIV, X_PIV - ARM_L, C_1, "-", "向里（吸盘落在铲中线）"),
        (Y_PIV + 0.198, X_PIV - 0.198, C_3, "-", "斜向（包心略偏外）"),
        (Y_PIV + ARM_L, X_PIV, C_2, "-", "前向（吸盘伸到铲缘以外：贴壁 / 角落包）"),
        (Y_PIV - ARM_L, X_PIV, C_4, (0, (3, 2)), "停放（贴远心侧向后）")]
for ex, ey, cc, ls, lb in ARMS:
    axC.plot([Y_PIV, ex], [X_PIV, ey], color=cc, lw=4.5, ls=ls, alpha=0.9, zorder=5, solid_capstyle="round")
    axC.plot([ex], [ey], marker="o", ms=3, color=cc, zorder=6)
# 吸盘示意（宽 220 沿 X、厚 50 沿 Y）
rbox(axC, Y_PIV - 0.025, SHX - 0.11, 0.05, 0.22, C_1, "#F6DDD2", alpha=0.9, z=6)
rbox(axC, Y_PIV + 0.198 - 0.030, X_PIV - 0.198 - 0.030, 0.06, 0.06, C_3, "#DFF0E6", z=6)
rbox(axC, Y_PIV + ARM_L - 0.025, X_PIV - 0.11, 0.05, 0.22, C_2, "#D8E6F7", z=6)
rbox(axC, Y_PIV - ARM_L - 0.025, X_PIV - 0.11, 0.05, 0.22, C_4, "#ECECEA", z=6)
axC.add_patch(Circle((Y_PIV, X_PIV), 0.02, fc="white", ec=C_T, lw=1.3, zorder=7))
callout(axC, (Y_PIV, X_PIV + 0.03), (1.30, 0.685), "J16 转轴（装在拖车上；拖车沿 J15 滑）", c=C_T)
note(axC, 0.86, 0.30, "向里", 6.1, c=C_1, ha="right")
note(axC, 1.30, 0.335, "斜向", 6.1, c=C_3)
note(axC, 1.36, 0.52, "前向", 6.1, c=C_2)
note(axC, 0.70, 0.60, "停放", 6.1, c=C_4, ha="right")
note(axC, 0.68, 0.045, "臂长 280（转轴到铲中线）；前向拉包时拉力沿臂轴线 → 臂只受拉；工作位扭矩由分度锁销承担（销盘 T07/T10）", 5.9)
axC.text(0, 1.01, "③ T11 摆臂（本次，俯视：右 = 舱壁，上 = +X 侧）：把吸盘送到 4 个工作位", fontsize=9.5, ha="left", va="bottom", transform=axC.transAxes)
axC.set_ylim(0.0, 0.80)

# ================================================================ ④ T12 正视
axD = fig.add_axes([0.395, 0.03, 0.245, 0.475])
axD.axis("off"); axD.set_aspect("equal")
axD.set_xlim(-0.16, 0.15); axD.set_ylim(-0.105, 0.205)
rbox(axD, -0.11, -0.075, 0.22, 0.15, "#3A3A3A", "#3A3A3A", alpha=0.95)          # 摩擦圈（最外）
rbox(axD, -0.102, -0.067, 0.204, 0.134, "#8A8A8A", "#7A7A7A")                  # 泡沫圈
rbox(axD, -0.080, -0.045, 0.160, 0.090, "#EFEFEA", "#BBBBBB")                  # 负压腔 / 背板
rbox(axD, -0.018, 0.045, 0.036, 0.030, "#555", "#D6D6D1", alpha=0.95)          # 钩指（压在板面）
rbox(axD, -0.018, 0.075, 0.036, 0.028, "#555", "#C9C9C4")                      # 钩座
dimh(axD, 0.118, -0.11, 0.11, "220")
dimv(axD, 0.132, -0.075, 0.075, "150")
callout(axD, (-0.05, 0.03), (-0.155, 0.155), "负压腔（贴住行李前表面）")
callout(axD, (-0.09, -0.073), (-0.158, -0.100), "摩擦圈（最外圈 8）")
callout(axD, (-0.06, 0.035), (0.148, -0.100), "泡沫密封圈（整圈 22）", ha="right")
callout(axD, (0.0, 0.088), (0.02, 0.185), "被动钩（看到提手先挂）")
note(axD, 0.05, -0.005, "吸盘面 → +Y", 6.0, c="#666")
axD.text(0, 1.01, "④ T12 吸盘（本次，正视）", fontsize=9.5, ha="left", va="bottom", transform=axD.transAxes)

# ================================================================ ⑤ 文字
axE = fig.add_axes([0.655, 0.03, 0.335, 0.615])
axE.axis("off"); axE.set_xlim(0, 1); axE.set_ylim(0, 1)
L = [
    ("head", "本次交付：T09 过渡带 · T11 摆臂 · T12 吸盘（三个新文件）"),
    ("body", "FS_B2_bridge.fs（b2Bridge，单件）· FS_B2_arm.fs（b2Arm，左右）· FS_B2_pad.fs（b2Pad，左右）"),
    ("blank", ""),
    ("head", "T09 过渡带 —— 在 FPC 与底盘甲板之间（图①左、②）"),
    ("body", "· 让 FPC 一片之内不用动：底盘每对行李往复 0.8 m，只有鼻口在甲板导轨上来回滑"),
    ("body", "· 把 FPC 输送面搭到甲板：交接落差 15 mm（要求 ≤ 20）"),
    ("body", "· 可拆：进舱、门区转向时不装；转好后地勤扣鼻口轮 + 插快拆销 + 双耳接 FPC"),
    ("body", "· 卸货往里走时，导轨两端止挡拖着它和 FPC 一起走"),
    ("blank", ""),
    ("head", "T11 摆臂 —— 在皮带铲远心侧的拖车上（图①右、③）"),
    ("body", "· 一台蜗轮电机把吸盘送到 4 个工作位：向里 / 斜向 / 前向 / 停放"),
    ("body", "· 前向位让吸盘伸到铲缘以外 → 贴壁、角落包不用伸缩段；拉包时臂只受拉"),
    ("body", "· 拉包扭矩由分度锁销承担（销盘在拖车上），执行器不受力；停放不挡行李"),
    ("blank", ""),
    ("head", "T12 吸盘 —— 在摆臂末端（图①右、④；现画在铲中线工作位）"),
    ("body", "· 负压吸住行李前表面；被动球铰 ±50° 自动贴平"),
    ("body", "· 泡沫圈整圈密封；吸住后和行李一起平移，密封面不受剪（规则：先托后拉）"),
    ("body", "· 外缘摩擦圈扛与面平行的力（角落包翻倒那步，按摩擦系数 0.8 校核）"),
    ("body", "· 上沿被动钩：看到外露提手先挂钩再拉；风机放在小车上（T03）"),
    ("body", "· 尺寸：220 × 150，厚 50（背板 25 + 泡沫 25，可压缩 40%）"),
    ("blank", ""),
    ("note", "状态：三件都是占位遍 —— 未建连接器（J15–J18 位置未统一）；"),
    ("note", "鼻口轮与甲板导轨对位、臂转轴最终位置等留待整合。"),
]
y = 0.985
axE.text(0.005, 1.015, "⑤ 三件的作用与状态", fontsize=9.5, ha="left", va="bottom")
for kind, s in L:
    if kind == "head":
        axE.text(0.005, y, s, fontsize=7.2, color="#1A1A1A", ha="left", va="top", weight="bold")
        y -= 0.052
    elif kind == "body":
        axE.text(0.012, y, s, fontsize=6.3, color="#333", ha="left", va="top")
        y -= 0.042
    elif kind == "note":
        axE.text(0.005, y, s, fontsize=6.1, color="#777", ha="left", va="top")
        y -= 0.038
    else:
        y -= 0.016

fig.savefig(OUT, facecolor="white")
print(f"已生成 {OUT}")
