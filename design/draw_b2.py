"""B2 v4 三视图 + 铲板剖面详图（尺寸 mm）。参数来自 params.load()。输出 B2_三视图.png
用法：python -I draw_b2.py"""
import sys, pathlib, math
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from params import load, x_end, half_wall
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, Polygon, Circle

plt.rcParams["font.sans-serif"] = ["Microsoft YaHei", "SimHei"]
plt.rcParams["axes.unicode_minus"] = False
p = load()
g = p.get
OUT = pathlib.Path(__file__).resolve().parent / "B2_三视图.png"
C_STR, C_MOV, C_BAG, C_HOLD, C_DIM, C_FOLD, C_RP = "#5F5E5A", "#1D9E75", "#EF9F27", "#222222", "#185FA5", "#7F77DD", "#888780"
bh = g("bag_h_max")
zb3, zb1 = 2 * bh + g("lip_gap"), g("lip_gap")          # 铲底：第 3 层（铲上位，横梁底 = 铲底）、第 1 层（铲下位）
zbb1 = zb1 + g("drp")                                    # 第 1 层横梁底
cart_y1 = g("bm_y0") + g("bm_d") + g("sc_d")
xe3 = x_end(p, zb3)
r3 = min(half_wall(p, 2 * bh) - g("clr") - g("sh_w") / 2, xe3 - g("sc_w") / 2)
mm = lambda v: f"{v*1000:.0f}"


def box(ax, x0, y0, w, h, c, fill=True, ls="-", lw=1.0, alpha=0.35, z=2):
    if fill:
        ax.add_patch(Rectangle((x0, y0), w, h, fc=c, ec="none", alpha=alpha, zorder=z))
    ax.add_patch(Rectangle((x0, y0), w, h, fc="none", ec=c, ls=ls, lw=lw, zorder=z + 0.1))


def dim(ax, a, b, off, txt, vert=False, fs=7):
    (x1, y1), (x2, y2) = a, b
    kw = dict(color=C_DIM, lw=0.4)
    if vert:
        xs = (max(x1, x2) + off) if off > 0 else (min(x1, x2) + off)
        ax.plot([x1, xs], [y1, y1], **kw); ax.plot([x2, xs], [y2, y2], **kw)
        ax.annotate("", (xs, y1), (xs, y2), arrowprops=dict(arrowstyle="<->", color=C_DIM, lw=0.6))
        ax.text(xs + (0.015 if off > 0 else -0.015), (y1 + y2) / 2, txt, color=C_DIM, fontsize=fs, rotation=90, va="center", ha="left" if off > 0 else "right")
    else:
        ys = (max(y1, y2) + off) if off > 0 else (min(y1, y2) + off)
        ax.plot([x1, x1], [y1, ys], **kw); ax.plot([x2, x2], [y2, ys], **kw)
        ax.annotate("", (x1, ys), (x2, ys), arrowprops=dict(arrowstyle="<->", color=C_DIM, lw=0.6))
        ax.text((x1 + x2) / 2, ys + (0.012 if off > 0 else -0.012), txt, color=C_DIM, fontsize=fs, ha="center", va="bottom" if off > 0 else "top")


fig = plt.figure(figsize=(16.5, 11.7))
axF = fig.add_axes([0.03, 0.50, 0.46, 0.46])
axS = fig.add_axes([0.52, 0.50, 0.46, 0.46])
axT = fig.add_axes([0.03, 0.03, 0.46, 0.44])
axD = fig.add_axes([0.52, 0.18, 0.46, 0.29])
axN = fig.add_axes([0.52, 0.01, 0.46, 0.15]); axN.axis("off")
hb, ht, hh = g("hold_b"), g("hold_t"), g("hold_h")
sl = (ht - hb) / 2
y_tip = g("sh_y0") + g("sh_L")
yc0 = g("col_y1") - g("col_d")

# ================= 正视 =================
ax = axF
ax.add_patch(Polygon([(-hb/2, 0), (hb/2, 0), (ht/2, sl), (ht/2, hh), (-ht/2, hh), (-ht/2, sl)], closed=True, fc="none", ec=C_HOLD, lw=1.4))
for i in (1, 2, 3):
    z = i * bh
    ax.plot([-half_wall(p, z), half_wall(p, z)], [z, z], color="#999", lw=0.5, ls=":")
    ax.text(-ht/2 + 0.02, z - 0.035, f"第{i}层顶 {mm(z)}", fontsize=6, color="#777")
for xc in (-g("trk_xc"), 0, g("trk_xc")):
    box(ax, xc - g("trk_w")/2, 0, g("trk_w"), g("trk_h"), C_STR)
for s in (-1, 1):
    cx = s * g("col_x")
    box(ax, cx - g("col_b")/2, g("trk_h"), g("col_b"), g("col_top") - g("trk_h"), C_STR)
    cz = zb3 + g("car_drop")
    box(ax, cx - g("col_b")/2 - 0.012, cz, g("col_b") + 0.024, g("car_span"), C_MOV)
    ax.plot([cx, cx], [zb3 + g("bm_h"), cz], color=C_MOV, lw=2.5)
box(ax, -g("bm_L")/2, zb3, g("bm_L"), g("bm_h"), C_MOV)
for s in (-1, 1):
    box(ax, g("bm_L")/2 if s > 0 else -xe3, zb3, xe3 - g("bm_L")/2, g("bm_h"), C_FOLD)
    hx = s * g("bm_L")/2
    ax.add_patch(Circle((hx, zb3 + g("bm_h")), 0.012, fc="w", ec=C_FOLD, zorder=5))
for xs in (-r3, r3):
    box(ax, xs - g("sc_w")/2, zb3, g("sc_w"), g("bm_h"), C_MOV, fill=False, ls="--", lw=0.6)
    box(ax, xs - g("sh_w")/2, zb3, g("sh_w"), g("sh_t"), C_MOV, alpha=0.6)
    box(ax, xs - g("bag_w_max")/2, zb3 + g("sh_t"), g("bag_w_max"), bh, C_BAG)
crest_r = g("zb_rcv") + g("bm_h") + 0.01
box(ax, -g("dk_w")/2, crest_r - 0.04, g("dk_w"), 0.04, C_RP, alpha=0.5)
ax.text(0, crest_r + 0.02, "单道甲板头部（固定，在横梁后方）", ha="center", fontsize=6)
ax.text(xe3 - 0.02, zb3 - 0.04, "翻折段放平", fontsize=6, color=C_FOLD, ha="right")
dim(ax, (-hb/2, 0), (hb/2, 0), -0.08, f"舱底宽 {mm(hb)}")
dim(ax, (-ht/2, hh), (ht/2, hh), 0.05, f"舱全宽 {mm(ht)}")
dim(ax, (ht/2, 0), (ht/2, hh), 0.05, f"舱高 {mm(hh)}", vert=True)
dim(ax, (-g("trk_xc") - g("trk_w")/2, 0), (g("trk_xc") + g("trk_w")/2, 0), -0.18, f"履带外缘 {mm(2*g('trk_xc')+g('trk_w'))}（3 条 × {mm(g('trk_w'))}，高 {mm(g('trk_h'))}）")
dim(ax, (-g("col_x"), g("trk_h")), (g("col_x"), g("trk_h")), -0.40, f"立柱中心距 {mm(2*g('col_x'))}")
dim(ax, (-g("bm_L")/2, zb3), (g("bm_L")/2, zb3), -0.10, f"横梁主段 {mm(g('bm_L'))}")
dim(ax, (-xe3, zb3), (xe3, zb3), -0.20, f"翻折段放平后 {mm(2*xe3)}")
dim(ax, (-ht/2, 0), (-ht/2, g("col_top")), -0.05, f"立柱顶 {mm(g('col_top'))}", vert=True)
dim(ax, (r3, zb3 + g("sh_t") + bh), (0, zb3 + g("sh_t") + bh), 0.04, f"第3层最远 {mm(r3)}", fs=6)
ax.set_title(f"正视（从车尾看向墙）· 第3层成对作业（铲上位），横梁底高 {mm(zb3)}", fontsize=10)

# ================= 侧视 =================
ax = axS
ax.plot([g("trk_y0") - 0.6, y_tip + 1.0], [0, 0], color=C_HOLD, lw=1.4)
ax.plot([g("trk_y0") - 0.6, y_tip + 1.0], [hh, hh], color=C_HOLD, lw=0.8, ls="--")
ax.text(g("trk_y0") - 0.55, hh + 0.02, "舱顶（截面代理）", fontsize=6)
box(ax, g("trk_y0"), 0, g("trk_y1") - g("trk_y0"), g("trk_h"), C_STR, alpha=0.3)
box(ax, g("y_bat") - 0.08, 0.02, 0.16, 0.08, "#444", alpha=0.5)
ax.text(g("y_bat"), -0.05, "电池 + 提升电机 + 履带驱动\n（车尾，兼作配重）", fontsize=5.5, ha="center", va="top")
ax.plot([g("y_lift"), yc0 + g("col_d")/2], [0.10, g("trk_h") + 0.03], color=C_STR, lw=0.8, ls=":")
box(ax, yc0, g("trk_h"), g("col_d"), g("col_top") - g("trk_h"), C_STR)
ax.plot([yc0 + g("col_d")/2, g("brace_y")], [g("col_top") - 0.03, g("trk_h")], color=C_STR, lw=2.2)
hp, dl = g("drp_hp"), g("drp_l") * math.sqrt(0.5)
for zb, zbb, ls in ((zb3, zb3, "-"), (zb1, zbb1, "--")):
    fill = ls == "-"
    cz = zbb + g("car_drop")
    box(ax, g("col_y1"), cz, g("car_d"), g("car_span"), C_MOV, fill=fill, ls=ls)
    box(ax, g("col_y1"), zbb, g("car_d"), g("car_drop"), C_MOV, fill=False, ls=ls, lw=0.8)
    box(ax, g("bm_y0"), zbb, g("bm_d"), g("bm_h"), C_MOV, fill=fill, ls=ls)
    box(ax, g("bm_y0") + g("bm_d"), zbb - 0.01, g("sc_d"), g("bm_h") + 0.01, C_MOV, fill=fill, ls=ls)
    for k in (0, 1):   # 平行四杆：小车前面 → 铲根座；上位 +45°，下位 −45°
        zr = zb + g("drp_root_zlo") + k * hp
        zc = zr - dl if zb == zbb else zr + dl
        ax.plot([cart_y1, g("sh_y0")], [zc, zr], color=C_FOLD, lw=1.6, ls=ls)
    ax.add_patch(Polygon([(g("sh_y0"), zb), (y_tip, zb), (y_tip, zb + g("sh_lip")), (y_tip - 0.10, zb + g("sh_t")), (g("sh_y0"), zb + g("sh_t"))], closed=True, fc=C_MOV if fill else "none", alpha=0.6 if fill else 1, ec=C_MOV, ls=ls))
    box(ax, g("sh_y0"), zb + g("sh_t"), g("bag_L_max"), bh, C_BAG, fill=fill, ls=ls, alpha=0.3 if fill else 1)
crest = g("zb_rcv") + g("bm_h") + 0.01
ax.plot([g("dk_y0"), g("bm_y0")], [g("fpc_z"), crest], color=C_RP, lw=5, alpha=0.6, solid_capstyle="round")
ang = math.degrees(math.atan((crest - g("fpc_z")) / (g("bm_y0") - g("dk_y0"))))
ax.text(g("dk_y0") + 0.05, crest + 0.04, f"单道固定甲板（{ang:.1f}°，不随横梁升降）", fontsize=6.5)
ax.text(0.95, 0.42, "紫线：铲根平行四杆\n实线 = 第3层（上位）\n虚线 = 第1层（下位，横梁不落地）", fontsize=6, color=C_FOLD)
yn_max, yn_min = g("bm_y0") - 0.15, g("dk_y0") + 0.05          # 过渡带鼻口行程（机器坐标）
dkz = lambda y: g("fpc_z") + (crest - g("fpc_z")) * (y - g("dk_y0")) / (g("bm_y0") - g("dk_y0"))
for yn, ls, lw in ((yn_max, "-", 3), (yn_min, ":", 1.2)):
    ax.plot([yn - g("br_L"), yn], [g("fpc_z"), dkz(yn) + g("br_lip")], color="#B0602A", lw=lw, ls=ls, alpha=0.8)
ax.plot([yn_max - g("br_L") - 0.5, yn_max - g("br_L")], [g("fpc_z")] * 2, color=C_RP, lw=4, alpha=0.4)
ax.text(yn_max - g("br_L") - 0.48, g("fpc_z") + 0.03, "FPC 链（一片之内不动）", fontsize=6)
ax.text(yn_max - g("br_L"), g("fpc_z") - 0.07, f"可拆卸过渡带 {mm(g('br_L'))}：实线 = 压到最短，点线 = 拉到最长（鼻口行程 {mm(yn_max-yn_min)}）", fontsize=5.5, color="#B0602A")
for i in range(2):
    box(ax, y_tip + 0.19, i * bh, g("bag_L_max"), bh, C_BAG, alpha=0.2)
ax.text(y_tip + 0.6, 0.75, "已码墙", fontsize=7, ha="center")
dim(ax, (g("trk_y0"), 0), (g("trk_y1"), 0), -0.07, f"履带 {mm(g('trk_y1')-g('trk_y0'))}")
dim(ax, (g("trk_y0"), 0), (y_tip, 0), -0.19, f"履带后端→铲尖 {mm(y_tip-g('trk_y0'))}")
dim(ax, (g("sh_y0"), zb1), (y_tip, zb1), -0.04, f"铲 {mm(g('sh_L'))}", fs=6)
dim(ax, (g("trk_y0"), 0), (g("trk_y0"), g("col_top")), -0.08, f"立柱顶 {mm(g('col_top'))}", vert=True)
dim(ax, (yc0 - 0.12, zbb1), (yc0 - 0.12, zb3), -0.001, f"横梁底 {mm(zbb1)}–{mm(zb3)}", vert=True, fs=6)
ax.set_title("侧视（右为墙）· 实线 = 第3层，虚线 = 第1层（铲降到下位贴地）", fontsize=10)

# ================= 俯视 =================
ax = axT
for xx, ls in ((hb/2, "-"), (ht/2, "--")):
    for s in (-1, 1):
        ax.plot([s*xx]*2, [g("trk_y0") - 0.35, y_tip + 0.35], color=C_HOLD, lw=0.8, ls=ls)
ax.text(hb/2 + 0.02, g("trk_y0") - 0.3, "地板边", fontsize=6)
ax.text(-ht/2 + 0.02, g("trk_y0") - 0.3, "舱壁（上部）", fontsize=6)
for xc in (-g("trk_xc"), 0, g("trk_xc")):
    box(ax, xc - g("trk_w")/2, g("trk_y0"), g("trk_w"), g("trk_y1") - g("trk_y0"), C_STR, alpha=0.15)
box(ax, -g("dk_w")/2, g("dk_y0"), g("dk_w"), g("bm_y0") - g("dk_y0"), C_RP, alpha=0.3)
ax.text(0, (g("dk_y0") + g("bm_y0"))/2, "单道固定甲板\n（正反转，无分道）", ha="center", fontsize=7)
for s in (-1, 1):
    box(ax, s * g("trk_xc") - 0.08, g("y_bat") - 0.08, 0.16, 0.16, "#444", alpha=0.35, ls="--")
yb0 = g("bm_y0") - 0.15 - g("br_L")
box(ax, -g("br_w")/2, yb0, g("br_w"), g("br_L"), "#B0602A", alpha=0.12, ls="--")
ax.text(0, yb0 + 0.08, "可拆卸过渡带（压到最短；鼻口在甲板导轨上沿 Y 滑）", ha="center", fontsize=6, color="#B0602A")
box(ax, -g("fpc_cw")/2, yb0 - 0.4, g("fpc_cw"), 0.38, C_RP, alpha=0.15)
ax.text(0, yb0 - 0.36, "FPC 链（单道）", ha="center", fontsize=6)
for s in (-1, 1):
    box(ax, s*g("col_x") - g("col_b")/2, yc0, g("col_b"), g("col_d"), C_STR, alpha=0.8)
box(ax, -g("bm_L")/2, g("bm_y0"), g("bm_L"), g("bm_d"), C_MOV)
for s in (-1, 1):
    box(ax, g("bm_L")/2 if s > 0 else -xe3, g("bm_y0"), xe3 - g("bm_L")/2, g("bm_d"), C_FOLD)
for xs in (-r3, r3):
    box(ax, xs - g("sc_w")/2, g("bm_y0") + g("bm_d"), g("sc_w"), g("sc_d"), C_MOV, alpha=0.7)
    box(ax, xs - g("sh_w")/2, g("sh_y0"), g("sh_w"), g("sh_L"), C_MOV, alpha=0.25)
    box(ax, xs - g("bag_w_max")/2, g("sh_y0"), g("bag_w_max"), g("bag_L_max"), C_BAG, alpha=0.3)
for xs, lab in ((0.0, "中线接件"), (-g("wait_x"), "等待位\n（下位贴地）")):
    box(ax, xs - g("sh_w")/2, g("sh_y0"), g("sh_w"), g("sh_L"), C_MOV, fill=False, ls=":", lw=0.7)
    ax.text(xs, g("sh_y0") + g("sh_L") / 2, lab, ha="center", fontsize=6, color=C_MOV)
dim(ax, (-g("trk_xc") - g("trk_w")/2, g("trk_y0")), (g("trk_xc") + g("trk_w")/2, g("trk_y0")), -0.08, f"{mm(2*g('trk_xc')+g('trk_w'))}", fs=6)
dim(ax, (-g("dk_w")/2, g("dk_y0")), (g("dk_w")/2, g("dk_y0")), -0.20, f"甲板 {mm(g('dk_w'))}", fs=6)
dim(ax, (r3 - g("sh_w")/2, y_tip + g("bag_L_max") - g("sh_L")), (r3 + g("sh_w")/2, y_tip + g("bag_L_max") - g("sh_L")), 0.04, f"铲宽 {mm(g('sh_w'))}", fs=6)
dim(ax, (-g("wait_x"), g("sh_y0")), (0, g("sh_y0")), -0.12, f"等待位 {mm(g('wait_x'))}", fs=6)
dim(ax, (1.0, g("trk_y0")), (1.0, g("trk_y1")), 0.05, f"履带 {mm(g('trk_y1')-g('trk_y0'))}（伸到横梁下）", vert=True, fs=6)
ax.set_title("俯视（上为墙）· 两铲在第3层两侧最外；点线是中线接件位和等待位", fontsize=10)

# ================= 铲板剖面详图（铲坐标：Y 向右为铲尖方向，Z 向上，原点 = 铲根底面） =================
ax = axD
L, t, lip, rh = g("sh_L"), g("sh_t"), g("sh_lip"), g("sh_root_h")
ax.add_patch(Polygon([(0, 0), (L, 0), (L, lip), (L - 0.10, t), (0, t)], closed=True, fc="#cfd8d3", ec=C_MOV, lw=1))
box(ax, -0.07, 0, 0.07, rh + 0.01, C_STR, alpha=0.5)
ax.text(-0.035, rh + 0.03, "根部块（钢）", ha="center", fontsize=6)
ax.add_patch(Circle((0.005, rh + 0.005), 0.008, fc="w", ec="k", zorder=6))
ax.annotate("上缘铰轴（折叠轴）", (0.005, rh + 0.005), (0.06, 0.12), fontsize=6, arrowprops=dict(arrowstyle="->", lw=0.5))
box(ax, -0.075, 0.0, 0.006, 0.025, "#B03030", alpha=0.8)
ax.annotate("下缘止推面（工作载荷压在这里）", (-0.072, 0.012), (-0.14, -0.115), fontsize=6, arrowprops=dict(arrowstyle="->", lw=0.5))
ax.add_patch(Circle((-0.033, 0.034), g("drum_r"), fc="#888", ec="k", zorder=6))
ax.annotate("Ø50 电动滚筒（装在根部块里，驱动主带）", (-0.033, 0.034), (0.06, -0.085), fontsize=6, arrowprops=dict(arrowstyle="->", lw=0.5))
ax.add_patch(Circle((L - 0.006, lip/2), 0.006, fc="#888", ec="k", zorder=6))
ax.annotate(f"Ø12 鼻辊，唇口 {mm(lip)}", (L - 0.006, lip/2), (0.66, -0.095), fontsize=6, arrowprops=dict(arrowstyle="->", lw=0.5))
ax.plot([0.03, L - 0.006], [t + 0.002, t + 0.002], color="k", lw=1.5)
ax.plot([0.03, L - 0.10], [0.008, 0.008], color="k", lw=1, ls="--")
ax.text(0.30, t + 0.012, "皮带（三条，带两道缝；表面糙面高摩擦）", fontsize=6)
box(ax, 0.02, -0.004, L - 0.12, 0.004, "#3060B0", alpha=0.8)
ax.annotate("UHMW 底滑板（贴着下层滑动）", (0.3, -0.002), (0.30, -0.055), fontsize=6, arrowprops=dict(arrowstyle="->", lw=0.5))
pz, ph, pl = g("pad_z"), g("pad_h"), g("pul_L")
ax.plot([0.02, L], [t * 0.55, t * 0.55], color=C_FOLD, lw=2, alpha=0.6)
ax.text(0.33, t * 0.55 - 0.012, "远心侧梁里的拖车线轨（画在铲后面）", fontsize=5, color=C_FOLD, ha="center", va="top")
for yy, ls, lab in ((L + 0.005, "-", "拉动前"), (L + 0.005 - pl, "--", "拉动后")):
    ax.add_patch(Rectangle((yy - 0.012, t + pz - ph / 2), 0.012, ph, fc="#CECBF6", ec=C_FOLD, ls=ls, lw=1, zorder=5))
    ax.add_patch(Rectangle((yy, t + pz - ph / 2), 0.006, ph, fc="#3060B0", ec="none", alpha=0.6, zorder=5))
    ax.text(yy - 0.006, t + pz + ph / 2 + 0.008, lab, fontsize=5, ha="center", color=C_FOLD)
ax.annotate("", (L - pl + 0.02, t + pz), (L - 0.02, t + pz), arrowprops=dict(arrowstyle="->", color=C_FOLD, lw=1))
ax.text(L + 0.03, 0.03, f"吸盘拖车：吸盘 {mm(g('pad_w'))}×{mm(ph)}（静止泡沫密封，蓝色）\n装在摆臂端头；摆臂绕竖直轴从铲远心侧水平摆入，吸盘对准铲中线\n贴住行李前表面吸住后，拖车沿铲往回拉 {mm(pl)}\n包滑过铲尖落到主带上；松开后摆臂向后摆，贴着铲远心侧停放", fontsize=6, color="#4B2E83")
ax.add_patch(Rectangle((0.0, t + 0.004), g("bag_L_max") - 0.2, 0.05, fc=C_BAG, alpha=0.15, ec=C_BAG, ls="--"))
ax.text(0.25, t + 0.075, f"行李（长 ≤ {mm(g('bag_L_max'))}，后端齐铲根，前端可悬出铲尖）", fontsize=6)
dim(ax, (0, 0), (L, 0), -0.10, f"铲长 {mm(L)}", fs=6)
dim(ax, (L + 0.02, 0), (L + 0.02, t), 0.02, f"{mm(t)}", vert=True, fs=6)
ax.set_xlim(-0.15, 1.05); ax.set_ylim(-0.13, 0.26); ax.set_aspect("equal"); ax.tick_params(labelsize=6)
ax.set_title("铲板剖面详图（铲坐标，右为铲尖）", fontsize=10)

for a in (axF, axS, axT):
    a.set_aspect("equal"); a.tick_params(labelsize=6); a.grid(alpha=0.15)
axF.set_xlim(-1.45, 1.45); axF.set_ylim(-0.48, 1.32)
axS.set_xlim(g("dk_y0") - 1.75, y_tip + 0.9); axS.set_ylim(-0.3, 1.25)
axT.set_xlim(-1.45, 1.45); axT.set_ylim(g("bm_y0") - 0.15 - g("br_L") - 0.45, y_tip + 0.4)
M = sum(g(k) for k in ("m_trk", "m_drv", "m_bat", "m_frame", "m_car", "m_bm", "m_dk", "m_lift", "m_misc", "m_aux")) + 2 * (g("m_sc") + g("m_drp") + g("m_sh"))
notes = [
    f"B2 v4 · 单位 mm · 参数出处 design/B2_骨架.md · 本图由 draw_b2.py 生成　　整机约 {M:.0f} kg（无铅配重）",
    "颜色：灰 = 固定结构　绿 = 运动件　紫 = 翻折段 / 铲根平行四杆　橙 = 行李　浅灰 = 甲板",
    "作业自由度：横梁升降（两侧电机电子同步）· 小车横移 ×2 · 铲根四杆 ×2 · 铲带 ×2 · 甲板（正反转）· 底盘",
    "吸盘自由度：拖车 ×2 · 摆臂 ×2 · 风机 ×2　　辅助（只在过门、换层时动）：铲板折叠 ×2 · 翻折段 ×2（自锁推杆）",
    "传力：包 → 铲 → 根部止推面 + 铰轴 → 四杆（上杆拉、下杆压）→ 小车 V 导轮（上下导轨力偶）→ 横梁",
    "　　　→ 下挂支架 → 滑架滑块（力偶）→ 立柱 + 后斜撑 → 履带架 → 地板",
]
axN.text(0, 1, "\n".join(notes), va="top", fontsize=8.5)
fig.savefig(OUT, dpi=150)
print("ok")
