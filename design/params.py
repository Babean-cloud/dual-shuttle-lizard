"""读取参数：facts.md 里的内联键 + B2_骨架.md 参数表（CHECK 块以前的部分）。"""
import re, pathlib

D = pathlib.Path(__file__).resolve().parent
SK = D / "B2_骨架.md"


def load():
    p = {}
    for f in (D.parent / "facts.md", SK):
        t = f.read_text(encoding="utf-8").split("<!-- CHECK:START -->")[0]
        for k, v in re.findall(r"`(\w+)`=([-+0-9.eE]+)", t):
            p[k] = float(v)
        for k, v in re.findall(r"^\|\s*`(\w+)`\s*\|\s*([-+0-9.eE]+)\s*\|", t, re.M):
            p[k] = float(v)
    p["bm_y0"] = p["col_y1"] + p["car_d"]                 # 横梁后面 y
    p["bm_y1"] = p["bm_y0"] + p["bm_d"]                 # 横梁前面 y
    p["cart_y1"] = p["bm_y1"] + p.get("cf_lip", 0) + p["sc_d"]   # 小车前面 / 四杆固定端（小车板在挡边外）
    p["j09_y"] = p["bm_y0"] + p["bm_d"] / 2
    p["j09_z"] = p["zb_rcv"] + p["bm_h"]
    p["j10_z"] = p["zb_rcv"] + p["bm_h"] / 2
    p["sh_y0"] = p["cart_y1"] + p["drp_d"]              # 铲板后缘 y
    # J04 零位为接件高度、连杆 +45 度。x 用两侧共用的 ±stow_x；轴沿 X。
    p["j04_fixed_y"] = p["cart_y1"]
    p["j04_moving_y"] = p["sh_y0"]
    p["zsh"] = p["zb_rcv"] + p.get("sh_up_dz", 0)      # 上位时铲底高（D23）
    p["j04d_z"] = p["zsh"] + p["drp_root_zlo"]
    p["j04c_z"] = p["j04d_z"] + p["drp_hp"]
    p["j04b_z"] = p["j04d_z"] - p["drp_l"] / (2 ** 0.5)
    p["j04a_z"] = p["j04b_z"] + p["drp_hp"]
    return p


def half_wall(p, z):
    return min(p["hold_b"] / 2 + max(z, 0), p["hold_t"] / 2)


def x_end(p, zb):
    """导轨端 |X|：横梁底高 ≥ zb_fold 时翻折段放平，可以使用。"""
    return p["bm_L"] / 2 + (p["fold_L"] if zb >= p["zb_fold"] else 0.0)


def half_wall_real(p, z):
    """facts [A8] 估算的真实截面（外包络）：平地板 → 圆弧 → 竖直侧壁衬板。"""
    import math
    zc = math.sqrt(p["h2_R"] ** 2 - p["h2_bf"] ** 2)          # 圆心高出地板
    x_arc = math.sqrt(max(p["h2_R"] ** 2 - (zc - max(z, 0)) ** 2, 0))
    return min(x_arc, p["h2_side"])
