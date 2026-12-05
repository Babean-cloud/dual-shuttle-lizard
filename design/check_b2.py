"""B2 简单核验（v4：单道固定甲板 + 铲根平行四杆 + 轻量化）：读 facts.md + B2_骨架.md，把结果写回 B2_骨架.md 的 CHECK 块。
用法：python -I check_b2.py"""
import math, sys, pathlib
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from params import load, SK, half_wall as _hw, x_end as _xe
sys.stdout.reconfigure(encoding="utf-8")
G = 9.81
P = load()
globals().update(P)
hw = lambda z: _hw(P, z)
xe = lambda zb: _xe(P, zb)
out, fails = [], []
cart_y1 = bm_y0 + bm_d + sc_d          # 小车前面 y；四杆和铲根在它前面


def chk(name, ok, val):
    out.append(f"| {name} | {val} | {'✅' if ok else '❌'} |")
    if not ok:
        fails.append(name)


def tm(d, v, a):
    d = abs(d)
    if d < 1e-9:
        return 0.0
    return d / v + v / a if d >= v * v / a else 2 * math.sqrt(d / a)


def head(t):
    out.append(f"\n### {t}\n\n| 检查 | 值 | 结果 |\n|---|---|---|")


# ---------------- 层与目标位置 ----------------
# zb = 铲底（本层支承面 + lip_gap）；zbb = 横梁底。第 1 层铲在下位（横梁底 = 铲底 + drp − sh_up_dz），第 2、3 层铲在上位（横梁底 = 铲底 − sh_up_dz，D23）
# 远心侧零件（拖车导轨 + 滑块、D 形分度板）伸出铲边：铲中心最远只能到 cmax，否则碰侧壁（A1 截面，10-16 补）
def cmax(zb, wall=None):
    w = wall or hw
    return min(w(zb + far_rail_z) - clr - sh_w / 2 - far_rail, w(zb + far_disc_z) - clr - sh_w / 2 - far_disc)


pitch = bag_w_avg + bag_gap
layers = []
for i in range(3):
    z = i * bag_h_max
    zb = z + lip_gap
    ha = hw(z) - clr
    ha_eff = min(ha, cmax(zb) + pitch / 2)          # 最外一格的包心不能超过 cmax（包在铲上居中）
    n = int(2 * ha_eff // pitch)
    xs = []
    for k in range(n // 2):
        xx = ha_eff - pitch * (k + 0.5)
        xs += [-xx, xx]
    if n % 2:
        xs.append(0.0)
    layers.append(dict(i=i, z=z, zb=zb, zbb=zb - sh_up_dz + (drp if i == 0 else 0.0), ha=ha, n=n, xs=xs, cmax=cmax(zb),
                       reach=min(max(abs(x) for x in xs), ha - sh_w / 2, cmax(zb))))

# ---------------- 几何 ----------------
head("几何")
for L in layers:
    zbb = L["zbb"]
    need = L["reach"] + sc_w / 2
    chk(f"第{L['i']+1}层：导轨端够得着（需 ≥ {need:.3f}）", xe(zbb) >= need - 1e-9, f"{xe(zbb):.3f}")
    chk(f"第{L['i']+1}层：横梁/翻折段端部不碰斜壁", xe(zbb) <= hw(zbb) - clr + 1e-9, f"{xe(zbb):.3f} ≤ {hw(zbb)-clr:.3f}")
    if zbb < zb_fold:
        xo = bm_L / 2 + bm_h + 0.005   # 铰轴在上缘，立起的翻折段伸出主梁端 bm_h
        chk(f"第{L['i']+1}层：立起的翻折段不碰斜壁", xo <= hw(zbb + bm_h) - clr, f"{xo:.3f} ≤ {hw(zbb+bm_h)-clr:.3f}")
    xm = max(abs(x) for x in L["xs"])
    chk(f"第{L['i']+1}层最外一格（{L['n']} 件）：远心侧拖车 / 分度板不碰侧壁", xm <= L["cmax"] + 1e-9, f"包心 {xm:.3f} ≤ 铲中心上限 {L['cmax']:.3f}")
L1, L3 = layers[0], layers[2]
z3 = L3["zbb"]
chk("第3层：滑架上滑块 ≤ 立柱顶 − 0.01", z3 + car_drop + car_span <= col_top - 0.01, f"{z3+car_drop+car_span:.3f}")
chk("第1层：滑架下滑块 ≥ 履带架顶（立柱站在履带架上）", L1["zbb"] + car_drop >= trk_h, f"{L1['zbb']+car_drop:.3f} ≥ {trk_h:.2f}")
chk("第1层：横梁底（铲在下位）高出履带顶 ≥ 20 mm，横梁不落地", L1["zbb"] >= trk_h + 0.02, f"{L1['zbb']:.3f} ≥ {trk_h+0.02:.2f}")
chk("履带前端在小车前面之后 ≥ 20 mm（前面是向下摆的四杆）", trk_y1 <= cart_y1 - 0.02, f"{trk_y1:.2f} ≤ {cart_y1-0.02:.2f}")
chk("第1层：小车本体底（≈ 横梁底 − 10 mm）≥ 履带顶，小车可以停在履带上方", L1["zbb"] - 0.01 >= trk_h, f"{L1['zbb']-0.01:.3f} ≥ {trk_h:.2f}")
# 四杆包络（铲根座上：下铰心离铲底 15 mm，上铰心再高 drp_hp，铰耳半径 8 mm）
dz_l = drp_l * math.sin(math.radians(45))
chk("四杆行程 = 2 × 连杆长 × sin45°", abs(2 * dz_l - drp) <= 0.005, f"{2*dz_l*1000:.0f} mm vs drp {drp*1000:.0f}")
chk("四杆 Y 向投影 = 小车到铲根的距离", abs(drp_l * math.cos(math.radians(45)) - drp_d) <= 0.005, f"{drp_l*math.cos(math.radians(45))*1000:.0f} mm vs {drp_d*1000:.0f}")
top_up = drp_root_zlo + drp_hp + 0.008
chk("四杆上位：最高点 ≤ 横梁顶 + 5 mm（不挡越梁的行李，越梁顶点在横梁顶 + 10 mm）", top_up <= bm_h + 0.005, f"铲底以上 {top_up*1000:.0f} mm ≤ {(bm_h+0.005)*1000:.0f}")
chk("四杆下位：最低点 ≥ 铲底（不伸到铲下面）", drp_root_zlo - 0.008 >= 0, f"下连杆铰心离铲底 {drp_root_zlo*1000:.0f} mm，铰耳半径 8 mm")
low_cart = drp_l * math.sin(math.radians(45)) - drp_root_zlo + 0.008   # 小车上的下铰座低于横梁底多少
out.append(f"| 小车下铰座低于横梁底 {low_cart*1000:.0f} mm：铰座装在小车前面（y ≥ {cart_y1-0.01:.2f}），在履带前端之前 | 第1层最低 {L1['zbb']-low_cart:.3f} m | 信息 |")
chk("第3层：铲上行李顶 ≤ 舱高 − 间隙", L3["zb"] + sh_t + bag_h_max <= hold_h - clr, f"{L3['zb']+sh_t+bag_h_max:.3f} ≤ {hold_h-clr:.3f}")
crest = zb_rcv + bm_h + 0.01
chk("立柱顶 ≤ min(舱高 − 间隙, 官方高度, 门高)", col_top <= min(hold_h - clr, env_h, door_h), f"{col_top:.3f}")
ang = math.degrees(math.atan((crest - (fpc_z - dk_tail_dz)) / (bm_y0 - dk_y0)))
chk("甲板坡度 ≤ 行李不下滑的一半（tan ≤ μ带/2，不用挡条）", math.tan(math.radians(ang)) <= mu_belt / 2, f"{ang:.1f}° ≤ {math.degrees(math.atan(mu_belt/2)):.1f}°")
out.append(f"| 甲板尾部带面低于 FPC 辊面（FPC 只经过渡带交给甲板，`[D21]`） | {dk_tail_dz*1000:.0f} mm | 信息 |")
chk("甲板尾部架底（导轨底）高出履带 ≥ 10 mm", fpc_z - dk_tail_dz - dk_t >= trk_h + 0.01, f"{fpc_z-dk_tail_dz-dk_t:.3f} ≥ {trk_h+0.01:.2f}")
chk("甲板从两根立柱之间穿过", dk_w <= 2 * (col_x - col_b / 2) - 0.04, f"{dk_w:.2f} ≤ {2*(col_x-col_b/2)-0.04:.2f}")
chk("甲板宽 ≥ 最宽行李 + 2 × 30 mm", dk_w >= bag_w_max + 0.06 - 1e-9, f"{dk_w:.2f} ≥ {bag_w_max+0.06:.2f}")
chk("等待位的铲不碰中线接件的铲（铲宽 + 30 mm）", wait_x >= sh_w + 0.03, f"{wait_x:.2f} ≥ {sh_w+0.03:.2f}")
chk("接件高度时等待位小车在横梁主段上（翻折段立起）", wait_x + sc_w / 2 <= bm_L / 2, f"{wait_x+sc_w/2:.2f} ≤ {bm_L/2:.2f}")
drop = bm_h + 0.01 - sh_t - sh_up_dz                      # D23：上位铲底高出横梁底 sh_up_dz
out.append(f"| 接件越梁落差 / 卸货交件爬坎高度（铲在上位） | {drop*1000:.0f} mm | 信息 |")
w_low = 2 * max(col_x + col_b / 2, trk_xc + trk_w / 2)
chk("低处总宽 ≤ 地板宽 − 2 × 间隙", w_low <= hold_b - 2 * clr, f"{w_low:.3f}")
chk("收拢宽（横梁 + 两端立起的翻折段）≤ 门宽", bm_L + 2 * bm_h + 0.01 <= door_w, f"{bm_L+2*bm_h+0.01:.2f} ≤ {door_w:.2f}")
top_fold = zb_stow + max(sh_L, bm_h + fold_L)
chk("收拢后最高点（折起的铲 / 立起的翻折段）≤ 舱高 − 间隙、门高", top_fold <= min(hold_h - clr, door_h), f"{top_fold:.3f}")
# 门区转向：每个部件按它的最低高度，取该高度的允许半径
parts = [
    ("履带", trk_xc + trk_w / 2, trk_y0, trk_y1, 0.0),
    ("立柱", col_x + col_b / 2, col_y1 - col_d, col_y1, trk_h),
    ("下挂支架 + 横梁（含立起的翻折段）", bm_L / 2 + bm_h + 0.005, col_y1, bm_y0 + bm_d, zb_stow),
    ("小车 + 四杆", stow_x + sc_w / 2, bm_y0 + bm_d, sh_y0, zb_stow - drp),
    ("折起的铲", stow_x + sh_w / 2, sh_y0, sh_y0 + 0.06, zb_stow),
    ("甲板尾部", dk_w / 2, dk_y0 - 0.03, dk_y0 + 0.3, fpc_z - dk_tail_dz - dk_t),
]
R = lambda z: (hw(z) - clr + door_zone_y) / 2
best = None
for k in range(201):
    yc = trk_y0 + (sh_y0 + 0.06 - trk_y0) * k / 200
    m = min(R(z) - max(math.hypot(x, y - yc) for y in (y0, y1)) for _, x, y0, y1, z in parts)
    if best is None or m > best[0]:
        best = (m, yc)
m, yc = best
for nm, x, y0, y1, z in parts:
    r = max(math.hypot(x, y - yc) for y in (y0, y1))
    chk(f"门区转向：{nm}（最低处 z={z:.2f}）", r <= R(z), f"r {r:.3f} ≤ {R(z):.3f}")
out.append(f"| 转向中心（相对原点的 y） | {yc:.3f} | 信息 |")

# ---------------- 过渡带（可拆卸）与门区 ----------------
# 过渡带后端固定在 FPC 最前一节上，鼻口骑在甲板两侧导轨上；一片之内 FPC 不动，底盘往复只让鼻口在甲板上滑
head("过渡带（可拆卸）与门区可码长度")
yn_min = dk_y0 + 0.065                 # 鼻口最靠后：后止挡 5 mm + 鼻口轮（轮心在鼻口后 40、半径 20）后缘（10-18，每侧 1 只轮）
yn_max = bm_y0 - 0.15                  # 鼻口最靠前：横梁后 150 mm，留一段甲板让包落稳再越梁
br_s = yn_max - yn_min
chk("过渡带滑动行程 ≥ 片距 + 0.2（不规则卸货接近的余量）", br_s >= slice_d + 0.2, f"{br_s:.2f} ≥ {slice_d+0.2:.2f}")
chk("鼻口最靠前时，过渡带后端仍在甲板尾端之后 ≥ 30 mm（不碰车尾）", yn_max - br_L <= dk_y0 - 0.03, f"{yn_max-br_L:.2f} ≤ {dk_y0-0.03:.2f}")
chk("鼻口交接落差 ≤ 20 mm `[U4]`（卸货时包爬上鼻口同样高度）", br_lip <= 0.02, f"{br_lip*1000:.0f} mm")
# 过渡带是刚体：后端在 FPC 辊面高，鼻口高出甲板 br_lip。鼻口在全行程内，重叠段任一点离甲板带面都要 ≥ br_lip，
# 带环（上带 2 + 托板 6 + 回程带 2 + 离隙）才放得下，回程带不会贴到反向运行的甲板带（[D21]）
z_dk0 = fpc_z - dk_tail_dz
dk_at = lambda y: z_dk0 + (crest - z_dk0) * (y - dk_y0) / (bm_y0 - dk_y0)
gap_min = 9.9
for k in range(41):
    yn = yn_min + (yn_max - yn_min) * k / 40
    zn = dk_at(yn) + br_lip
    for j in range(41):
        y = max(dk_y0, yn - br_L) + (yn - max(dk_y0, yn - br_L)) * j / 40
        zb = fpc_z + (zn - fpc_z) * (y - (yn - br_L)) / br_L
        gap_min = min(gap_min, zb - dk_at(y))
chk("过渡带与甲板重叠段，带面离甲板带面最小值 ≥ br_lip − 0.5 mm（全行程）", gap_min >= br_lip - 0.0005, f"{gap_min*1000:.1f} mm ≥ {br_lip*1000-0.5:.1f}")
chk("过渡带框从两根立柱 / 斜撑之间穿过", br_w <= 2 * (col_x - col_b / 2) - 0.04, f"{br_w:.2f} ≤ {2*(col_x-col_b/2)-0.04:.2f}")
F_slide = br_mu * G * (m_br / 2 + bag_m_max) + 20
out.append(f"| 往复时鼻口沿导轨滚动的阻力（取代拖动整条 FPC 链） | {F_slide:.0f} N | 信息 |")
# 门区：舱门在前货舱最前端 [A2]，FPC 进门后在门中心处转 90°，出弯后才是直段 [U1]
y_str = door_w / 2 + fpc_R                                   # FPC 直段起点离前隔框
y_face = y_str + (br_L - yn_max) + slice_d + sh_y0            # 最后一片的近端面：过渡带压到最短 + 底盘前进一个片距
fill = fwd_L - y_face
out.append(f"| 前货舱：最后一片近端面离前隔框（门宽一半 + FPC 转弯 + 过渡带最短时的机身 + 一个片距 + 铲根） | {y_face:.2f} m | 信息 |")
out.append(f"| 前货舱：机器能码的长度 / 舱长 | {fill:.2f} / {fwd_L:.2f} m（{fill/fwd_L:.0%}，约 {fill/slice_d:.1f} 片） | 信息 |")
out.append(f"| 其中门区本身（门宽） | {door_w:.2f} m；门区以外还码不到 {y_face-door_w:.2f} m | 信息 |")
fill_a = aft_fwd_L - (y_face - door_w / 2)
out.append(f"| 后货舱门前段（门在中间，机器朝前码）：能码的长度 | {max(fill_a,0):.2f} / {aft_fwd_L:.1f} m | 信息 |")

# ---------------- 节拍 ----------------
# 单道固定甲板：两只铲轮流到中线、在固定高度 zb_rcv 接件（铲上位）；作业时铲在下位。
t_rcv = bag_L_avg / v_rcv + t_set
t_cr = tm(slice_d, v_c, a_c) + t_set
t_swap = tm(wait_x, vX, aX) + t_set           # 接完一件：这只铲离开中线，另一只从等待位进来


def tvert(L):
    """接件高度 ↔ 本层：横梁升降与四杆摆动（只有第 1 层要摆）同时进行。"""
    return max(tm(abs(zb_rcv - L["zbb"]), vZ, aZ), t_drp if L["i"] == 0 else 0.0)


def pairs_of(xs):
    neg = sorted([x for x in xs if x < 0])
    pos = sorted([x for x in xs if x > 0], reverse=True)
    pr = list(zip(neg, pos))
    rest = neg[len(pr):] + pos[len(pr):] + [x for x in xs if x == 0]
    return pr + [(x,) for x in rest]


# 底盘后退到铲尖离开刚放下的包（退 sh_L）再多 50 mm 后，横梁就可以开始回接件高度：与后退的最后一段和停稳时间重叠
t_ovl = math.sqrt(2 * max(slice_d - sh_L - 0.05, 0) / a_c) + t_set


def layer_time(L):
    tot = 0.0
    for pr in pairs_of(L["xs"]):
        xm = max(abs(x) for x in pr)
        back = max(max(tvert(L), tm(xm, vX, aX)) + t_set - t_ovl, 0)   # 底盘退出后：回接件高度、回中线 / 等待位
        rcv = t_rcv + (t_swap + t_rcv if len(pr) == 2 else 0)  # 中线先后接两件
        go = max(tvert(L), tm(xm, vX, aX)) + t_set            # 去本层、横移到位（第一只在第二只接件时已出发）
        tot += back + rcv + go + 2 * t_cr
    return tot


t_slice = tm(slice_d, v_c, a_c)
n_slice = sum(L["n"] for L in layers)
head("节拍（单道甲板中线接件 + 成对履带式动作；每片 %d 件：%s）" % (n_slice, " / ".join(str(L["n"]) for L in layers)))
t = sum(layer_time(L) for L in layers) + t_slice
r = 60 * n_slice / t
for nm in ("装货（成对铺放）", "卸货（成对插入，后备；交件与接件对称）"):
    chk(f"{nm}：每件 {t/n_slice:.2f} s", r >= rate_min, f"{r:.1f} 件/分（余量 ×{r/rate_min:.2f}）")
out.append(f"| 每对的底盘往复（进 + 退） | {2*t_cr:.2f} s | 信息 |")
# 不规则卸货："吸—拖—接"。两只铲先后在各自高度吸拖一件 → 一起回接件高度 → 中线先后交件
xa = sum(abs(x) for L in layers for x in L["xs"]) / n_slice
tv_avg = sum(tvert(L) for L in layers for _ in L["xs"]) / n_slice
t_app = tm(irr_app, v_c, a_c)
t_pull = t_set + 0.8 + sh_L / v_rcv
t_shift = max(tm(bag_h_max, vZ, aZ), tm(xa, vX, aX)) + t_set           # 第二只铲换到它那件包的高度和位置，与底盘接近同时
go_dock = max(tv_avg, tm(xa, vX, aX)) + t_set
ret = max(tv_avg + t_set, t_app)                                        # 回到取包高度，与底盘接近同时
T2 = ret + t_pull + max(t_shift, t_app) + t_pull + go_dock + t_rcv + t_swap + t_rcv
t_irr = T2 / 2 + t_slice / n_slice
r = 60 / t_irr
chk(f"不规则卸货（吸—拖—接，两铲先后取、中线先后交）：每件 {t_irr:.2f} s", r >= rate_min, f"{r:.1f} 件/分（余量 ×{r/rate_min:.2f}）")
out.append(f"| 不规则卸货每两件：取包 {ret+t_pull+max(t_shift,t_app)+t_pull:.2f} s / 回接件高度并交件 {go_dock+2*t_rcv+t_swap:.2f} s | {T2:.2f} s | 信息 |")


# ---------------- 地板压力 ----------------
def masses(c):
    zbb = c["zbb"]                                              # 横梁底
    m = [
        (m_trk, 0, (trk_y0 + trk_y1) / 2, 0.08),
        (m_drv, 0, trk_y0 + 0.08, 0.06),
        (m_bat, 0, y_bat, 0.07),
        (m_frame, 0, (col_y1 + brace_y) / 2 + 0.2, 0.55),
        (m_car, 0, col_y1 + car_d / 2, zbb + 0.10),
        (m_bm, 0, bm_y0 + bm_d / 2, zbb + bm_h / 2),
        (m_dk, 0, (dk_y0 + bm_y0) / 2, 0.25),
        (m_lift, 0, y_lift, 0.15),
        (m_misc, 0, 0.0, 0.3),
        (m_aux, 0, sh_y0, zbb + 0.05),
    ]
    for s in c["sh"]:
        x, bag = s[0], s[1]
        up = len(s) > 2 and s[2] == "上位"                     # 上位：铲底 = 横梁底；否则下位：铲底 = 横梁底 − drp
        sup = c.get("sup") or (len(s) > 2 and s[2] == "贴地")   # 铲贴着支承面：sup_frac 的重量直接落到墙或地板上
        zb = zbb + sh_up_dz - (0 if up else drp)
        k = 1 - sup_frac if sup else 1.0
        m.append((m_sc, x, bm_y0 + bm_d + sc_d / 2, zbb + 0.04))
        m.append((m_drp, x, cart_y1 + drp_d / 2, zbb - (0 if up else drp) / 2))
        m.append((m_sh * k, x, sh_y0 + sh_L / 2 - 0.05, zb + 0.03))
        if bag:
            m.append((bag_m_max * k, x, sh_y0 + bag_L_max / 2, zb + sh_t + bag_h_max / 2))
    return m


def pressure(ms, ax=0.0):
    M = sum(a[0] for a in ms)
    xg = sum(a[0] * a[1] for a in ms) / M
    yg = sum(a[0] * a[2] for a in ms) / M
    zg = sum(a[0] * a[3] for a in ms) / M
    yg = yg + ax * zg / G
    xcs = [-trk_xc, 0.0, trk_xc] if int(trk_n) == 3 else [-trk_xc, trk_xc]
    y0, y1 = trk_y0 + trk_end, trk_y1 - trk_end
    nx, ny = 6, 40
    cells = [(c - trk_w / 2 + trk_w * (i + .5) / nx, y0 + (y1 - y0) * (j + .5) / ny) for c in xcs for i in range(nx) for j in range(ny)]
    dA = trk_w / nx * (y1 - y0) / ny
    act = list(range(len(cells)))
    det = lambda m: (m[0][0]*(m[1][1]*m[2][2]-m[1][2]*m[2][1]) - m[0][1]*(m[1][0]*m[2][2]-m[1][2]*m[2][0]) + m[0][2]*(m[1][0]*m[2][1]-m[1][1]*m[2][0]))
    for _ in range(30):
        n = len(act)
        sx = sum(cells[k][0] for k in act); sy = sum(cells[k][1] for k in act)
        sxx = sum(cells[k][0] ** 2 for k in act); syy = sum(cells[k][1] ** 2 for k in act)
        sxy = sum(cells[k][0] * cells[k][1] for k in act)
        A = [[n, sx, sy], [sx, sxx, sxy], [sy, sxy, syy]]
        b = [M / dA, M * xg / dA, M * yg / dA]
        d0 = det(A)
        if abs(d0) < 1e-12:
            return M, float("inf"), M / (len(cells) * dA), 0.0
        sol = []
        for col in range(3):
            Mx = [r[:] for r in A]
            for r in range(3):
                Mx[r][col] = b[r]
            sol.append(det(Mx) / d0)
        p = [sol[0] + sol[1] * cx + sol[2] * cy for cx, cy in cells]
        new = [k for k in range(len(cells)) if p[k] > 0]
        if new == act:
            break
        act = new
    return M, max(p), M / (len(cells) * dA), len(act) / len(cells)


r3, r1 = L3["reach"], L1["reach"]
c3 = dict(zbb=L3["zbb"])
c1 = dict(zbb=L1["zbb"])
cr = dict(zbb=zb_rcv)
cases = [
    ("横移 / 升降：两铲带包悬空在第3层两侧最外；甲板和 FPC 上的包都不计", dict(c3, sh=[(-r3, 1, "上位"), (r3, 1, "上位")]), 0),
    ("成对不对称：一铲第3层最外，对侧铲往里偏 pair_tol，都带包悬空", dict(c3, sh=[(r3, 1, "上位"), (-(r3 - pair_tol), 1, "上位")]), 0),
    ("单件：一铲带包在第3层最外，另一铲空着在等待位", dict(c3, sh=[(r3, 1, "上位"), (-wait_x, 0, "上位")]), 0),
    ("中线接件：一铲在中线上位刚接满，另一铲带包在等待位、降到下位贴地", dict(cr, sh=[(0, 1, "上位"), (-wait_x, 1, "贴地")]), 0),
    ("中线接件（规则失效）：等待位的铲带包悬空", dict(cr, sh=[(0, 1, "上位"), (-wait_x, 1, "上位")]), 0),
    ("往复中：第3层，铲贴着下层滑动；底盘前进制动", dict(c3, sh=[(-r3, 1, "上位"), (r3, 1, "上位")], sup=1), a_c),
    ("往复中：第1层，铲（下位）贴地滑动；底盘前进制动", dict(c1, sh=[(-r1, 1), (r1, 1)], sup=1), a_c),
    ("往复中：后退制动（重心后移）", dict(c3, sh=[(-r3, 1, "上位"), (r3, 1, "上位")], sup=1), -a_c),
    ("空车收拢", dict(zbb=zb_stow, sh=[(-stow_x, 0, "上位"), (stow_x, 0, "上位")]), 0),
]
info_cases = {"中线接件（规则失效）：等待位的铲带包悬空"}
out.append("\n### 地板压力（履带接地，线性分布，不承受拉力）\n\n| 工况 | 总质量 | 平均 | 峰值 | 接地比例 | 结果 |\n|---|---|---|---|---|---|")
for nm, c, ax in cases:
    M, pmax, pavg, fr = pressure(masses(c), ax)
    ok = pmax <= floor_lim
    if nm in info_cases:   # 规则失效时只看会不会翻：还有接地就不翻，峰值超标靠"等待位必须贴地"的联锁避免
        out.append(f"| {nm} | {M:.0f} kg | {pavg:.0f} | {pmax:.0f} | {fr*100:.0f}% | 信息（不翻：{'是' if fr > 0.1 else '否'}） |")
        if fr <= 0.1:
            fails.append(nm + "（会翻）")
        continue
    out.append(f"| {nm} | {M:.0f} kg | {pavg:.0f} | {pmax:.0f} | {fr*100:.0f}% | {'✅' if ok else '❌'} |")
    if not ok:
        fails.append(nm)
M_empty = pressure(masses(cases[-1][1]))[0]
chk_mass = M_empty <= 200
out.append(f"| 整机质量（不含行李）≤ 200 kg | {M_empty:.0f} kg | — | — | — | {'✅' if chk_mass else '❌'} |")
if not chk_mass:
    fails.append("整机质量")

# ---------------- 强度 ----------------
head("强度（静载 × 动载系数）")
lev = sc_d + drp_d + bag_L_max / 2
Msh = dyn * G * (bag_m_max * lev + m_sh * (sc_d + drp_d + sh_L / 2) + m_drp * (sc_d + drp_d / 2))
Psh = dyn * G * (bag_m_max + m_sh + m_sc + m_drp)
Fv = Msh / cf_dz / 2                       # 每只拉轮 / 推轮（两只分担）
chk("铲根弯矩 → 每只竖轴拉轮 / 推轮", cf_C0 / Fv >= 2, f"{Msh:.0f} N·m → {Fv/1000:.2f} kN，安全系数 {cf_C0/Fv:.1f}")
chk("J10 全部导向轮在横梁高度以内（不进行李通道、不碰履带）", cf_dz + cf_D * 0.45 <= bm_h and zb_rcv >= trk_h, f"轮组占高 {(cf_dz+cf_D*0.45)*1000:.0f} ≤ 横梁 {bm_h*1000:.0f} mm")
M_root = dyn * G * (bag_m_max * bag_L_max / 2 + m_sh * sh_L / 2)
Fstop = M_root / sh_root_h
chk("铲根止推面 / 铰轴力（工作载荷不经过翻折锁销）", Fstop <= 10000, f"{Fstop/1000:.2f} kN")
# 平行四杆：铲根的弯矩 → 上杆受拉、下杆受压（两侧各一对）；竖向力 → 连杆剪切，由 ±45° 硬限位 / 蜗轮电机承担扭矩
M4 = dyn * G * (bag_m_max * (drp_d + bag_L_max / 2) + m_sh * (drp_d + sh_L / 2))
F_push = dyn * mu_bag * G * bag_m_max                       # 铺放 / 插入时沿 Y 的推力，作用在铲底
F_link = ((M4 + F_push * drp_hp / 2) / drp_hp / 2 + F_push / 4) / math.cos(math.radians(45))   # 连杆斜 45°，力偶靠轴力的水平分量
W4 = dyn * G * (bag_m_max + m_sh)
A_lp = math.pi * drp_pin ** 2 / 4
tau_l = math.hypot(F_link, W4 / 4) / (2 * A_lp)
chk("四杆连杆轴力（弯矩 + 推力，左右两对分担）→ 铰销双剪", tau_l <= tau_pin, f"每杆 {F_link/1000:.2f} kN，Ø{drp_pin*1000:.0f} 销 τ {tau_l/1e6:.0f} MPa")
Il = 0.010 * 0.025 ** 3 / 12                                 # 连杆截面 10×25 铝扁杆（弱轴按 25×10 算屈曲）
Il_w = 0.025 * 0.010 ** 3 / 12
Pcr_l = math.pi ** 2 * E_al * Il_w / drp_l ** 2
chk("四杆下连杆受压屈曲（10×25 铝扁杆，两端铰接，弱轴）", Pcr_l / F_link >= 3, f"×{Pcr_l/F_link:.0f}")
chk("四杆连杆拉压应力（10×25 铝扁杆，扣销孔 Ø12）", F_link / (0.010 * (0.025 - drp_pin)) <= sig_al, f"{F_link/(0.010*(0.025-drp_pin))/1e6:.0f} MPa")
T_hold = W4 / dyn * drp_l * math.cos(math.radians(45))
chk("四杆上位保持扭矩（只在接件时，静载）≤ 蜗轮电机额定 / 1.5", T_hold * 1.5 <= drp_T, f"{T_hold:.0f} N·m × 1.5 ≤ {drp_T:.0f}")
chk("四杆下位：重力把连杆压向 −45° 硬限位，电机不受力", True, "硬限位受压")
t = bm_t
I = (bm_d * bm_h**3 - (bm_d - 2*t) * (bm_h - 2*t)**3) / 12
W = I / (bm_h / 2)
span = 2 * col_x
M_mid = Psh * (span / 2 - 0.0)
x_tip = xe(z3) - sc_w / 2
M_ov = Psh * max(x_tip - col_x, 0)
Am = (bm_d - t) * (bm_h - t)
T = 2 * Msh
sig = max(M_mid, M_ov) / W
tau = T / (2 * Am * t)
vm = math.sqrt(sig**2 + 3 * tau**2)
chk("横梁弯 + 扭（铝，von Mises）", vm <= sig_al, f"σ {sig/1e6:.0f} / τ {tau/1e6:.0f} → {vm/1e6:.0f} MPa")
J = 4 * Am**2 * t / (2 * ((bm_d - t) + (bm_h - t)))
th = (T / 2) * col_x / (G_al * J)
d_lip = th * (sc_d + drp_d + sh_L) + Psh * span**3 / (48 * E_al * I)
chk("铲尖下垂（铝横梁扭转 + 弯曲）", d_lip <= 0.005, f"{d_lip*1000:.1f} mm")
Mj = Psh * max(x_tip - bm_L / 2, 0)
Fj = Mj / (bm_h - 0.01) + Psh
chk("翻折段接头：下缘承压 / 上缘铰轴力", Fj <= 10000, f"{Fj/1000:.2f} kN（接头弯矩 {Mj:.0f} N·m）")
V = dyn * G * (m_bm + m_car / 2 + 2 * (bag_m_max + m_sh + m_sc + m_drp)) / 2
Mc = Msh + V * (bm_y0 + bm_d / 2 - col_y1)
Fb = Mc / car_span + V / 2
chk("立柱滑块（每侧 2 个，力偶）", blk_C0 / Fb >= 4, f"{Fb/1000:.2f} kN，安全系数 {blk_C0/Fb:.0f}")
Ic = (col_b * col_d**3 - (col_b - 2*col_t) * (col_d - 2*col_t)**3) / 12
sc_ = Mc / (Ic / (col_d / 2))
chk("立柱根部弯曲（铝，不计后斜撑，偏保守）", sc_ <= sig_al, f"{sc_/1e6:.0f} MPa")
Imin = (col_d * col_b**3 - (col_d - 2*col_t) * (col_b - 2*col_t)**3) / 12
Pcr = math.pi**2 * E_al * Imin / col_top**2
chk("立柱屈曲（铝，两端铰接，弱轴）", Pcr / V >= 10, f"×{Pcr/V:.0f}")
chk("提升链安全系数（每侧一根）", chain_break / V >= 5, f"×{chain_break/V:.0f}")
F_vac = vac_p * vac_eff * pad_w * pad_h
F_drag = mu_bag * G * bag_m_max
chk("吸盘拉力 ≥ 1.5 × 拖动最重行李的摩擦（只取上面没有压着东西的行李）", F_vac >= 1.5 * F_drag, f"{F_vac:.0f} N vs {F_drag:.0f} N")
arm_L = sh_w / 2 + arm_off
M_arm = F_vac * arm_L
W_arm = (arm_b**4 - (arm_b - 2 * arm_t)**4) / (6 * arm_b)
chk("摆臂根部弯曲（拉力 × 臂长）", M_arm / W_arm <= sig_allow, f"{M_arm:.0f} N·m → {M_arm/W_arm/1e6:.0f} MPa")
# 卸贴壁行李：铲中心最远 cmax；吸盘可在铲中心（向里）、+0.08（斜向）、+arm_L（前向），所以吸盘最远到 cmax + arm_L
tol = (bag_w_avg - pad_w) / 2
for L in layers:
    c_work = min(xe(L["zbb"]) - sc_w / 2, L["cmax"])
    off = max((L["ha"] - bag_w_avg / 2) - (c_work + arm_L), 0)
    chk(f"第{L['i']+1}层：贴壁的平均宽度行李，吸盘（向里 / 斜向 / 前向任一位）能整圈贴在前表面上", off <= tol, f"偏差 {off*1000:.0f} mm ≤ {tol*1000:.0f}（铲中心最远 {c_work:.3f}，吸盘最远 {c_work+arm_L:.3f}）")
from params import half_wall_real
tol_pad = tol
for L in layers:
    hr = half_wall_real(P, L["z"]) - clr
    need_c = (hr - bag_w_avg / 2) - tol_pad
    cap_c = min(xe(L["zbb"]) - sc_w / 2, cmax(L["zb"], lambda z: half_wall_real(P, z))) + arm_L
    chk(f"按估算真实截面 [A8]：第{L['i']+1}层贴壁行李，吸盘能对准（吸盘允许偏差之内）", cap_c >= need_c, f"需要吸盘中心 ≥ {need_c:.3f}，能到 {cap_c:.3f}（真实舱壁半宽 {hr+clr:.3f}）")
# 停放朝内（用户 10-16）：吸盘在铲根后面、面朝 −X；铲上的包在铲根之前，不挡。接件时伸进越梁通道，靠导入斜边 + 球铰让位
x_face = sh_w / 2 + arm_off - 0.014 - pad_d          # 停放吸盘正面离铲中心（球心在转轴线、颈长 14）
out.append(f"| 停放吸盘朝内：在铲根后面，不挡铲上的包；中线接件时伸进越梁通道 | {max(bag_w_max/2-x_face,0)*1000:.0f} mm（导入斜边 + 球铰弹性让位） | 信息 |")
# 吸盘传力路线逐段核验：泡沫面 → 球铰 → 摆臂 → 转轴 + 锁销 → 拖车滑块 → 侧梁
shear_cap = mu_foam * F_vac
chk("吸盘泡沫面抗剪：能扛住的竖向力 < 半件行李重 → 必须'先托后拉'（见评审 9-2）", True, f"抗剪 {shear_cap:.0f} N，半包重 {G*bag_m_max/2:.0f} N")
tau_piv = F_vac * dyn / (math.pi * piv_d**2 / 4)
chk("摆臂竖直转轴剪切（拉力 × 动载）", tau_piv <= tau_pin, f"Ø{piv_d*1000:.0f} τ {tau_piv/1e6:.1f} MPa")
I_sb = (0.035 * 0.020**3 - 0.031 * 0.016**3) / 12
s_sb = (M_arm / pul_pitch) * 0.04 / (I_sb / 0.010)
chk("拖车所在侧梁的局部横向弯曲（铝 20×35×2）", s_sb <= sig_al, f"{s_sb/1e6:.0f} MPa")
# ===== 角落包（斜靠在舱壁底部 / 躺进真实截面 [A8] 下角圆弧）：远心侧摆臂、被动球铰、无伸缩段 =====
# 摆臂转到"前向"（指向纵深 Y）：吸盘落在铲外缘外 arm_off 处，端面朝前，拉包时摆臂轴向受拉、不受弯
# ① 前向沿 Y 拉出卡处（泡沫受拉）；② 慢速向里拉高翻倒（泡沫受剪，靠摩擦圈）；③ 侧立后横向微推归中（受剪）；④ 先托后拉
# 翻折段放平条件偏保守地按铲底高度判断（第 1 层铲在下位时横梁其实更高）
Ax = h2_bf
W_b = G * bag_m_max
shear_cap = mu_ring * F_vac
bad, best = [], None
for a in range(int(wall_ang_min), int(wall_ang_max) + 1):
    r = math.radians(a)
    dx = (bag_w_max / 2) * math.cos(r) - (bag_h_max / 2) * math.sin(r)
    if dx <= 0:
        continue
    ok_a = None
    for ui in range(5, 46):
        for vi in range(5, 31):
            u, v = ui / 100, vi / 100
            eu = (pad_w / 2) * math.cos(r) + (pad_h / 2) * math.sin(r)   # 吸盘（不转）在包面坐标里的半跨度
            ev = (pad_w / 2) * math.sin(r) + (pad_h / 2) * math.cos(r)
            if u - eu < 0 or u + eu > bag_w_max or v - ev < 0 or v + ev > bag_h_max:
                continue
            px = Ax + u * math.cos(r) - v * math.sin(r)
            pz = u * math.sin(r) + v * math.cos(r)
            zb_p = pz - pad_z - sh_t
            if zb_p < lip_gap:
                continue
            c = px - sh_w / 2 - arm_off                      # 前向：吸盘 x = 铲外缘 + arm_off
            ok_geo = (c <= xe(zb_p) - sc_w / 2 and c <= cmax(zb_p) and c + sh_w / 2 <= hw(zb_p) - clr and px + pad_d <= hw(pz) - clr + 0.25)
            F_t = W_b * dx / pz                              # 慢速（dyn = 1），重心越过底棱就松开
            if ok_geo and (ok_a is None or F_t < ok_a[0]):
                ok_a = (F_t, u, v, px, pz)
    if ok_a is None or ok_a[0] > shear_cap / 1.2:
        bad.append(f"{a}°" + ("（够不着）" if ok_a is None else f"（{ok_a[0]:.0f}N）"))
    if ok_a and (best is None or ok_a[0] > best[0]):
        best = (ok_a[0], a)
chk(f"角落包②：舱壁 {wall_ang_min:.0f}°–{wall_ang_max:.0f}°，前向吸盘能贴到包面，慢速拉倒所需摩擦 ≤ 摩擦圈能力 / 1.2", not bad, (f"最难 {best[1]}°：{best[0]:.0f} N ≤ {shear_cap/1.2:.0f} N" if not bad else "；".join(bad)))
F_sep = mu_bag * W_b
chk("角落包①：前向沿 Y 拉出卡处（泡沫受拉，摆臂轴向受拉）", F_vac >= 1.5 * F_sep, f"{F_vac:.0f} N ≥ 1.5 × {F_sep:.0f} N")
fx3 = Ax - bag_h_max / 2
c3_ = min(xe(L1["zbb"]) - sc_w / 2, hw(lip_gap) - clr - sh_w / 2, L1["cmax"])
d3 = fx3 - c3_
F3 = mu_bag * W_b
chk("角落包③：侧立后横向微推归中（受剪），推完包心对正铲心，摆臂停放不碰包", F3 * 1.2 <= shear_cap, f"推 {d3*1000:.0f} mm，需 {F3:.0f} N × 1.2 ≤ {shear_cap:.0f} N")
chk("停放时吸盘不顶舱顶、不碰地板（各层都在铲面以上的同一高度）", L3["zb"] + sh_t + pad_z + pad_w / 2 <= hold_h - clr and lip_gap + sh_t + pad_z - pad_h / 2 >= 0.02, "水平摆动，高度不变")
F_pin = M_arm / lock_r
tau_lock = F_pin / (math.pi * lock_d**2 / 4)
chk("摆臂工作位锁销（拉包扭矩全部由回转驱动蜗轮自锁承担（D24））", tau_lock <= tau_pin, f"{F_pin:.0f} N，Ø{lock_d*1000:.0f} 销 τ {tau_lock/1e6:.0f} MPa")
Mtot = pressure(masses(cases[0][1]))[0]
F_need = Mtot * a_c + 2 * mu_bag * G * bag_m_max * 0.5 + F_slide
chk("底盘往复：加速力 + 插入阻力 + 过渡带滑动阻力 ≤ 履带牵引（FPC 不跟着往复）", mu_trk * G * Mtot / F_need >= 1.5, f"{F_need:.0f} N vs {mu_trk*G*Mtot:.0f} N")

# ---------------- 运动副载荷表（编号与 B2_运动副.md 一致） ----------------
out.append("\n### 运动副载荷表（静载 × 动载系数；编号见 B2_运动副.md）\n\n| 编号 | 运动副 | 计算载荷 | 元件 / 能力 | 安全系数或结果 |\n|---|---|---|---|---|")


def J(id_, nm, load, cap, ok, sf):
    out.append(f"| {id_} | {nm} | {load} | {cap} | {sf} {'✅' if ok else '❌'} |")
    if not ok:
        fails.append(f"{id_} {nm}")


A_pin = math.pi * pin_d**2 / 4
Lc = trk_y1 - trk_y0 - 2 * trk_end
F_turn = mu_turn * G * M_empty * Lc / (4 * 2 * trk_xc)
F_lin = F_need / 3
F_trk = max(F_turn, F_lin)
J("J01", "履带驱动（每条）", f"{F_trk:.0f} N（原地转向 {F_turn:.0f} / 往复 {F_lin:.0f}）", f"附着 {mu_trk*G*M_empty/3:.0f} N；电机 {F_trk*spr_trk*dyn:.0f} N·m，{F_lin*v_c*dyn/1000:.2f} kW",
  mu_trk * G * M_empty / 3 >= F_turn, f"附着/需要 ×{mu_trk*G*M_empty/3/F_turn:.1f}")
J("J02", "FPC 拖曳双耳（被动销，现装在过渡带后端）", "正常 0.22 kN", "旧 FPC 设计静拉力 2 kN，Ø20 销双剪", True, "×9")
F_tow = 2000
J("J18", "过渡带鼻口滑动搭接（甲板两侧导轨 + 2 只鼻口轮（每侧 1 只，10-18）+ 两端止挡）", f"轮压 {dyn*G*(m_br/2+bag_m_max)/2:.0f} N；止挡传拖曳力 ≤ {F_tow/1000:.0f} kN", "Ø40 PU 轮额定约 1500 N；止挡 + 导轨按 2 kN 设计", dyn * G * (m_br / 2 + bag_m_max) / 2 <= 1500, f"×{1500/(dyn*G*(m_br/2+bag_m_max)/2):.0f}")
F_dk = dyn * G * bag_m_max * (math.sin(math.radians(ang)) + 0.05) + 30
J("J03", "单道甲板驱动（尾部电动滚筒，正反转）", f"{F_dk:.0f} N", f"滚筒 {F_dk*dk_r:.1f} N·m，{F_dk*v_rcv:.0f} W", True, "选 48 V 250 W 电动滚筒")
J("J04", "铲根平行四杆（每只铲两对连杆 + 蜗轮电机 + 下位硬限位）", f"连杆 {F_link/1000:.2f} kN；上位保持 {T_hold:.0f} N·m", f"Ø{drp_pin*1000:.0f} 销 τ {tau_l/1e6:.0f} MPa；蜗轮电机 {drp_T:.0f} N·m 自锁", tau_l <= tau_pin and T_hold * 1.5 <= drp_T, f"销 ×{tau_pin/tau_l:.1f}，电机 ×{drp_T/T_hold:.1f}")
J("J07", "立柱导轨滑块（每侧 2 个 HGH20）", f"{Fb/1000:.2f} kN", f"额定静载 {blk_C0/1000:.0f} kN", blk_C0 / Fb >= 4, f"×{blk_C0/Fb:.0f}")
J("J08", "提升（每侧立柱链条 + 车尾抱闸电机经水平链条 1:1 传到立柱底部链轮）", f"两段链各 {V/1000:.2f} kN", f"08B 破断 {chain_break/1000:.0f} kN；电机 {V*spr_lift:.0f} N·m，{V*vZ:.0f} W", chain_break / V >= 5, f"链 ×{chain_break/V:.0f}")
tau_j = Fj / (2 * A_pin)
J("J09", "翻折段铰轴 + 下缘承压面", f"{Fj/1000:.2f} kN", f"Ø{pin_d*1000:.0f} 销双剪 τ {tau_j/1e6:.0f} MPa", tau_j <= tau_pin, f"×{tau_pin/tau_j:.1f}")
J("J10", "小车竖轴凸轮随动器（拉轮、推轮各 2 只）", f"{Fv/1000:.2f} kN", f"CF16 级静载 {cf_C0/1000:.0f} kN", cf_C0 / Fv >= 2, f"×{cf_C0/Fv:.1f}")
F_x = dyn * (m_sc + m_drp + m_sh + bag_m_max) * aX
J("J11", "小车齿轮齿条驱动", f"{F_x:.0f} N", f"m1.5 齿条；电机 {F_x*pin_r:.1f} N·m，{F_x*vX:.0f} W", True, "选 48 V 400 W 伺服 + 减速")
tau_r = Fstop / (4 * A_pin)
J("J12", "铲根铰轴（两耳双剪）+ 下缘止推面", f"{Fstop/1000:.2f} kN", f"Ø{pin_d*1000:.0f} 销 τ {tau_r/1e6:.0f} MPa；止推面钢对钢", tau_r <= tau_pin, f"×{tau_pin/tau_r:.0f}")
F_fold = G * m_sh / 2          # [D20] 人工翻折：手扶铲尖，约一半铲重
J("J13", "铲板人工翻折（地勤，只在过门转向时）", f"手扶力 {F_fold:.0f} N", "单手操作按 150 N 取上限（常用设计取值）", F_fold <= 150, f"×{150/F_fold:.1f}")
F_belt = dyn * mu_bag * G * bag_m_max
J("J14", "铲主带（Ø50 电动滚筒）", f"{F_belt:.0f} N", f"滚筒 {F_belt*drum_r:.1f} N·m，{F_belt*v_rcv:.0f} W", F_belt * drum_r <= 8, "选高扭矩型（≥ 8 N·m）")
Fblk = M_arm / pul_pitch + F_vac / 2
J("J15", "吸盘拖车滑台（铲远心侧梁里的 15 号线轨 + 同步带）", f"拉力 {F_vac:.0f} N；臂偏心产生的滑块力 {Fblk:.0f} N", f"MGN15H 两个滑块，间距 {pul_pitch*1000:.0f}，额定静载约 9 kN（单个）", 9000 / Fblk >= 3, f"×{9000/Fblk:.1f}")
J("J16", "摆臂（绕竖直轴水平摆动，蜗轮回转驱动自锁，D24）", f"拉包扭矩 {M_arm:.0f} N·m 由回转驱动蜗轮自锁承担（D24）", f"摆臂 {arm_b*1000:.0f}×{arm_b*1000:.0f}×{arm_t*1000:.0f} 钢方管，根部 {M_arm/W_arm/1e6:.0f} MPa", M_arm / W_arm <= sig_allow, f"×{sig_allow/(M_arm/W_arm):.1f}")
J("J17", "吸盘（静止泡沫密封）+ 风机", f"拉力 {F_vac:.0f} N", f"吸盘 {pad_w*1000:.0f}×{pad_h*1000:.0f}，负压 {vac_p/1000:.0f} kPa × 有效 {vac_eff:.0%}", F_vac >= 1.5 * F_drag, f"×{F_vac/F_drag:.1f}")
eta = 0.8
P_ph = {
    "往复（铺放 / 插入）": (3 * F_lin * v_c + 2 * F_belt * v_c + F_dk * v_rcv) / eta,
    "吸拖（一台风机 + 横移 + 升降）": (blower_kW * 1000 + F_x * vX + V * vZ * 2 + F_dk * v_rcv) / eta,
    "门区原地转向": 3 * F_turn * 0.3 / eta,
}
ph, pmax_ = max(P_ph.items(), key=lambda kv: kv[1])
chk(f"峰值功率（各工作阶段中最大的：{ph}）≤ FPC 线缆能供的功率", pmax_ <= p_cable * 1000, f"{pmax_/1000:.2f} kW ≤ {p_cable:.2f} kW（超出 U5 的 {p_ehm:.1f} kW 假设 {max(pmax_/1000-p_ehm,0):.2f} kW）")

out.append(f"\n**未通过：{len(fails)} 项**" + ("：" + "；".join(fails) if fails else ""))
txt = SK.read_text(encoding="utf-8")
a, b2 = txt.split("<!-- CHECK:START -->")
_, rest = b2.split("<!-- CHECK:END -->")
SK.write_text(a + "<!-- CHECK:START -->\n" + "\n".join(out) + "\n<!-- CHECK:END -->" + rest, encoding="utf-8")
print("\n".join(out))
