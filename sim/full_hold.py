"""Full-hold loading: continuous feed from the door, slice-by-slice stacking, physics settling.

    python -I sim/full_hold.py [--seed 1] [--no-video]

System-level simulation of loading the A321neo forward hold from the deep end towards the door:
- Feed: bags of the six facts.md types (equal probability, seeded) enter through the door on the FPC,
  turn 90° (R = fpc_R), cross the detachable bridge and the fixed deck and are received at the centreline.
- Robot: the B2 model from b2_model.py, driven kinematically on the timeline of check_b2's cycle model
  (receive, swap, lift / traverse, chassis advance, release, retreat, return; slice change every slice_d).
- Stacking: each layer is packed from the actual bag widths that arrive (a bag that does not fit moves to
  the next layer). Bags are released at their placement pose and from then on are ordinary MuJoCo bodies
  that settle on the floor, on lower bags and against the sloped hold walls.
- Not repeated here: the belt / nose mechanics of one placement (sim/track_placement.py) and the floor
  pressure during the cycle (sim/loading_cycle.py, sim/pressure_transient.py).

Geometry of the hold: cad/HOLD.stl (Onshape export of FS_HOLD, assembly frame: X into the hold, Y towards the
door side). Shown cut away (ceiling, skin and frames removed); collisions use the matching LD3-45 liner primitives.
Writes sim/results/full_hold.md, full_hold.png, docs/gifs/sim_full_hold.gif and sim/results/full_hold.mp4.
"""
import argparse
import math
import pathlib
import random
import re
import shutil
import struct
import subprocess
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from design_link import C, OUT, ROOT  # noqa: E402
import b2_model as B  # noqa: E402
from render import camera  # noqa: E402

# ---------------------------------------------------------------- geometry of the hold (world = robot frame: x across, y deep, z up)
Y_DOOR_END = -C.door_w / 2                     # front bulkhead (hold X_h = -door_w/2 in the assembly frame)
Y_DEEP = Y_DOOR_END + C.fwd_L                  # deep end wall of the forward hold
Y_LAST_FACE = Y_DOOR_END + C.y_face            # nearest slice face the machine can reach (check_b2 "door zone")
EN = ["small soft", "medium hard", "large hard", "large soft", "long bag", "XL hard"]
COLORS = [".86 .66 .28 1", ".45 .55 .75 1", ".30 .42 .62 1", ".72 .48 .30 1", ".35 .58 .45 1", ".62 .30 .32 1"]
DT = 0.002
NL = chr(10)


def bag_types():
    """The six bag types of facts.md [B2]: (L along y, W across, H, mass)."""
    line = next(l for l in (ROOT / "facts.md").read_text(encoding="utf-8").splitlines() if l.startswith("| B2 |"))
    t = re.findall(r"(\d\.\d+)×(\d\.\d+)×(\d\.\d+)，(\d+)", line)
    assert len(t) == 6, t
    return [tuple(map(float, x)) for x in t]


def hold_cutaway_stl():
    """Binary STL of the liner only: drop the ceiling, skin, frames and cabin floor (z > 1.16 or |Y_h| > 1.26)."""
    b = (ROOT / "cad" / "HOLD.stl").read_bytes()
    n = struct.unpack("<I", b[80:84])[0]
    dt = np.dtype([("n", "<f4", 3), ("v", "<f4", (3, 3)), ("a", "<u2")])
    a = np.frombuffer(b[84:84 + n * 50], dtype=dt)
    c = a["v"].mean(axis=1)
    keep = a[(c[:, 2] <= 1.16) & (np.abs(c[:, 1]) <= 1.26)]
    return b[:80] + struct.pack("<I", len(keep)) + keep.tobytes()


def hold_collision():
    """LD3-45 liner primitives (same section as FS_HOLD / facts [A1]) over the full hold length + deep end wall."""
    hb, ht, H, ch = C.hold_b / 2, C.hold_t / 2, C.hold_h, 0.438
    ly, cy = (Y_DEEP - Y_DOOR_END) / 2 + 0.3, (Y_DEEP + Y_DOOR_END) / 2
    d = ch * math.sqrt(2)
    w = 'rgba=".8 .8 .8 0" contype="1" conaffinity="1" group="3" friction="{} 0.005 0.0001"'.format(C.mu_bag)
    g = [f'<geom type="box" size="{B.f(0.01, ly, (H - ch)/2)}" pos="{B.f(s * (ht + 0.01), cy, (H + ch)/2)}" {w}/>' for s in (-1, 1)]
    g += [f'<geom type="box" size="{B.f(d/2, ly, 0.01)}" pos="{B.f(s * (hb + ch/2 + 0.007), cy, ch/2 - 0.007)}" euler="{B.f(0, -s * math.pi/4, 0)}" {w}/>' for s in (-1, 1)]
    g.append(f'<geom type="box" size="{B.f(ht, 0.01, H/2)}" pos="{B.f(0, Y_DEEP + 0.01, H/2)}" {w}/>')
    return "\n    ".join(g)


# ---------------------------------------------------------------- stacking plan
OVERHANG = 0.10          # "support" rule: an outer bag may stick out at most this far beyond the row below


def plan_hold(seed, rule="plan"):
    """rule = "plan": pack every layer to the hold width (check_b2's slot plan);
    rule = "support": an upper row may be at most 2 * OVERHANG wider than the row it stands on."""
    types = bag_types()
    rng = random.Random(seed)
    stream = []                                  # arrival order: type index
    plan = []                                    # placed bags in placement order
    n_slices = int((Y_DEEP - C.clr - Y_LAST_FACE) // C.slice_d)
    for k in range(n_slices):
        y_front = Y_DEEP - C.clr - k * C.slice_d
        below = None                             # half width of the row below (same slice)
        for L in C.layers:
            avail = 2 * L["ha"]
            if rule in ("support", "spread") and below is not None:
                avail = min(avail, 2 * (below + OVERHANG))
            take = []
            while len(take) < L["n"]:
                if len(stream) <= len(plan) + len(take):
                    stream.append(rng.randrange(6))
                ti = stream[len(plan) + len(take)]
                w = types[ti][1]
                tot = sum(types[t][1] for t in take) + w + C.bag_gap * len(take)
                if tot > avail:
                    break
                take.append(ti)
            # arrival order -> positions: outer pair first, then inward (same order as check_b2.pairs_of)
            n = len(take)
            slots = [None] * n
            left, right = 0, n - 1
            for j in range(n):
                if j % 2 == 0:
                    slots[left] = j; left += 1
                else:
                    slots[right] = j; right -= 1
            widths = [types[take[slots[p]]][1] for p in range(n)]
            if rule == "spread" and n > 1:
                # outer bags against the allowed edges, inner bags evenly spaced: the row covers the full width
                x, g = -avail / 2, (avail - sum(widths)) / (n - 1)
            else:
                x, g = -(sum(widths) + C.bag_gap * (n - 1)) / 2, C.bag_gap
            xs = [0.0] * n
            for p in range(n):
                xs[slots[p]] = x + widths[p] / 2
                x += widths[p] + g
            below = max(abs(x) + types[ti][1] / 2 for x, ti in zip(xs, take)) if take else 0.0
            for j, ti in enumerate(take):
                Lb, Wb, Hb, mb = types[ti]
                plan.append(dict(type=ti, L=Lb, W=Wb, H=Hb, m=mb, slice=k, layer=L["i"], x=xs[j],
                                 y=y_front - Lb / 2, z=L["z"], y_front=y_front))
    return plan, types, n_slices


# ---------------------------------------------------------------- robot timeline
def ease(u):
    return 0.5 - 0.5 * math.cos(math.pi * min(max(u, 0.0), 1.0))


class Timeline:
    """Piecewise motions of the kinematic robot DOFs + bag events."""
    KEYS = ("base", "zb", "th", "xL", "xR")

    def __init__(self, state):
        self.segs = []                            # (t0, t1, s0, s1)
        self.t = 0.0
        self.state = dict(state)
        self.events = []                          # (time, kind, bag index, side)

    def move(self, dur, **target):
        s0 = dict(self.state)
        s1 = dict(s0); s1.update(target)
        self.segs.append((self.t, self.t + dur, s0, s1))
        self.t += dur
        self.state = s1

    def at(self, t):
        if self.segs and t < self.segs[0][0]:
            return dict(self.segs[0][2])
        for t0, t1, s0, s1 in self.segs:
            if t0 <= t < t1:
                u = ease((t - t0) / (t1 - t0)) if t1 > t0 else 1.0
                return {k: s0[k] + (s1[k] - s0[k]) * u for k in self.KEYS}
        return dict(self.state)


def home_base(y_front):
    return y_front - C.sh_y0 - C.sh_L - C.slice_d


def build_timeline(plan):
    tvz = lambda dz: C.tm(abs(dz), C.vZ, C.aZ)
    tvx = lambda dx: C.tm(abs(dx), C.vX, C.aX)
    TH_LO = -math.pi / 2
    tl = Timeline(dict(base=home_base(plan[0]["y_front"]), zb=C.zb_rcv, th=0.0, xL=0.0, xR=C.wait_x))
    i = 0
    while i < len(plan):
        p = plan[i]
        # group the next one or two bags of the same layer into a pair (opposite sides)
        pair = [i]
        if i + 1 < len(plan) and plan[i + 1]["layer"] == p["layer"] and plan[i + 1]["slice"] == p["slice"] \
                and (plan[i + 1]["x"] > 0) != (p["x"] > 0):
            pair.append(i + 1)
        side = {("L" if plan[j]["x"] <= 0 else "R"): j for j in pair}
        if len(pair) == 2 and len(side) < 2:
            pair, side = [i], {("L" if p["x"] <= 0 else "R"): i}
        # slice change: chassis home moves back one slice_d
        hb = home_base(p["y_front"])
        if abs(tl.state["base"] - hb) > 1e-6:
            tl.move(C.t_slice + C.t_set, base=hb)
        # receive: left bag at centre first (cart L is at centre), then swap and receive the right bag
        if "L" in side:
            tl.events.append((tl.t + C.t_rcv, "carry", side["L"], "L"))
            tl.move(C.t_rcv)
        if "R" in side:
            tl.move(C.t_swap, xL=-C.wait_x, xR=0.0)
            tl.events.append((tl.t + C.t_rcv, "carry", side["R"], "R"))
            tl.move(C.t_rcv)
        L = C.layers[p["layer"]]
        tgt = dict(zb=L["zbb"], th=TH_LO if L["i"] == 0 else 0.0)
        if "L" in side:
            tgt["xL"] = plan[side["L"]]["x"]
        if "R" in side:
            tgt["xR"] = plan[side["R"]]["x"]
        dx = max(abs(tgt.get("xL", tl.state["xL"]) - tl.state["xL"]), abs(tgt.get("xR", tl.state["xR"]) - tl.state["xR"]))
        tl.move(max(tvz(L["zbb"] - C.zb_rcv), C.t_drp if L["i"] == 0 else 0.0, tvx(dx)) + C.t_set, **tgt)
        tl.move(C.t_cr, base=p["y_front"] - C.sh_y0 - C.sh_L)                 # advance: bag fronts reach the slice face
        for s, j in side.items():
            tl.events.append((tl.t, "release", j, s))
        tl.move(C.t_cr, base=hb)                                               # retreat (belt runs forward: bags stay)
        dx = max(abs(tl.state["xL"]), abs(tl.state["xR"] - C.wait_x))
        tl.move(max(tvz(L["zbb"] - C.zb_rcv), C.t_drp if L["i"] == 0 else 0.0, tvx(dx)) + C.t_set,
                zb=C.zb_rcv, th=0.0, xL=0.0, xR=C.wait_x)
        i += len(pair)
    return tl


# ---------------------------------------------------------------- feed path (FPC -> bridge -> deck -> shovel)
def recv_belt(base, L):
    """Belt-level point under the centre of a bag of length L sitting on the receiving shovel (cart at x = 0, upper position)."""
    return np.array([0.0, base + C.sh_y0 + C.sh_L - L / 2, C.zb_rcv + B.Z_U + B.DY + B.SH_BOT + C.sh_t + 0.002])


def feed_path(base, carry_end):
    """Polyline (N x 3) of belt-level points from outside the door to the receiving shovel."""
    pts = [(-2.6, 0.0), (-C.fpc_R, 0.0)]
    cx, cy, R = -C.fpc_R, C.fpc_R, C.fpc_R      # 90° turn inside the door (hold frame: centre X_h = Y_h = fpc_R)
    for a in np.linspace(-math.pi / 2, 0.0, 13)[1:]:
        pts.append((cx + R * math.cos(a), cy + R * math.sin(a)))
    y_bridge_rear = base + C.dk_y0 - C.br_L + 0.3
    pts.append((0.0, max(y_bridge_rear, cy + 0.01)))
    p = np.array([[x, y, C.fpc_z] for x, y in pts])
    tail = np.array([[0.0, base + C.dk_y0, C.fpc_z + 0.01], [0.0, base + C.bm_y0 + C.bm_d, C.zb_rcv + C.bm_h + 0.01], carry_end])
    return np.vstack([p, tail]), len(pts)


def along(path, s):
    seg = np.linalg.norm(np.diff(path, axis=0), axis=1)
    cum = np.concatenate([[0], np.cumsum(seg)])
    s = min(max(s, 0.0), cum[-1])
    k = min(np.searchsorted(cum, s, side="right") - 1, len(seg) - 1)
    u = (s - cum[k]) / seg[k] if seg[k] > 0 else 0.0
    pos = path[k] + (path[k + 1] - path[k]) * u
    d = path[k + 1] - path[k]
    return pos, math.atan2(d[1], d[0]), cum[-1]


# ---------------------------------------------------------------- model
N_FPC = 70


def build_model(plan, types):
    B.hold_geoms = hold_collision                 # replace the short demo walls with the full-length liner
    bags = []
    for i, p in enumerate(plan):
        Lb, Wb, Hb = p["L"], p["W"], p["H"]
        bags.append(f'''
    <body name="bag{i}" pos="{B.f(-6 - 0.6 * (i % 10), -4 - 0.9 * (i // 10), 0.5)}"><freejoint/>
      <geom name="bag{i}" type="box" size="{B.f(Wb/2, Lb/2, Hb/2)}" mass="{p["m"]}" rgba="{COLORS[p["type"]]}"
            friction="{C.mu_bag} 0.005 0.0001" contype="0" conaffinity="0"/>
    </body>''')
    fpc = "".join(f'''
    <body name="fpc{j}" mocap="true" pos="0 0 -5"><geom type="box" size="{B.f(C.fpc_cw/2 + 0.04, 0.065, 0.03)}" rgba=".22 .22 .25 1" contype="0" conaffinity="0"/>
      <geom type="cylinder" size="0.03 {C.fpc_cw/2:.3f}" pos="0 0 0.03" euler="0 1.5708 0" rgba=".55 .57 .6 1" contype="0" conaffinity="0"/></body>''' for j in range(N_FPC))
    bridge = f'''
    <body name="bridge" mocap="true" pos="0 0 -5"><geom type="box" size="{B.f(C.fpc_cw/2 + 0.05, C.br_L/2, 0.025)}" rgba=".3 .32 .36 1" contype="0" conaffinity="0"/></body>'''
    hull = '<geom name="hold_mesh" type="mesh" mesh="hold" euler="0 0 1.5708" rgba=".86 .87 .9 1" contype="0" conaffinity="0" group="1"/>'
    xml = B.robot_xml(bags="".join(bags) + fpc + bridge, base_y=0.0, zb=C.zb_rcv)
    xml = xml.replace(B.ROBOT, B.NO_CONTACT + ' group="2"')                     # robot is kinematic here; group 2 = ignored by rays
    xml = re.sub(r'(name="base_y" type="slide" axis="0 1 0" range=")[^"]+"', r'\g<1>-3 12"', xml)
    xml = re.sub(r'(<position name="base_y" joint="base_y" kp="\d+" ctrlrange=")[^"]+"', r'\g<1>-3 12"', xml)
    xml = xml.replace("</asset>", '  <mesh name="hold" file="hold.stl" inertia="shell"/>\n  </asset>')
    xml = xml.replace('<geom name="floor"', hull + '\n    <geom name="floor"')
    xml = xml.replace('<visual><global offwidth="960" offheight="540"/>', '<visual><global offwidth="1280" offheight="720"/><map znear="0.01"/>')
    m = mujoco.MjModel.from_xml_string(xml, {"hold.stl": hold_cutaway_stl()})
    m.opt.timestep = DT
    return m


# ---------------------------------------------------------------- run
def run(seed=1, video=True, rule="plan", jitter=0.0):
    """jitter > 0: each bag set back towards the door by up to `jitter` m within its slice (uneven faces of a hand-stacked pile, facts [B5])."""
    plan, types, n_slices = plan_hold(seed, rule)
    tl = build_timeline(plan)
    m = build_model(plan, types)
    d = mujoco.MjData(m)
    jid = lambda n: mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_JOINT, n)
    qa = {n: m.jnt_qposadr[jid(n)] for n in ("base_y", "lift", "fold_R", "fold_L", "cart_R", "cart_L",
                                              "link_R", "link_L", "linklo_R", "linklo_L", "drop_R", "drop_L")}
    rob_dofs = np.concatenate([np.arange(m.jnt_dofadr[jid(n)], m.jnt_dofadr[jid(n)] + (3 if m.jnt_type[jid(n)] == 1 else 1))
                               for n in ("base_y", "lift", "fold_R", "fold_L", "cart_R", "cart_L", "link_R", "link_L",
                                         "linklo_R", "linklo_L", "drop_R", "drop_L", "puller_R", "puller_L", "arm_R", "arm_L", "pad_R", "pad_L")])
    bag_b = [mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, f"bag{i}") for i in range(len(plan))]
    bag_q = [m.jnt_qposadr[m.body_jntadr[b]] for b in bag_b]
    bag_v = [m.jnt_dofadr[m.body_jntadr[b]] for b in bag_b]
    for b in bag_b:
        m.body_gravcomp[b] = 1.0                      # kinematic until released
    bag_g = [mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_GEOM, f"bag{i}") for i in range(len(plan))]
    drop = {s: mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, f"drop_{s}") for s in "LR"}
    fpc_mocap = [m.body_mocapid[mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, f"fpc{j}")] for j in range(N_FPC)]
    bridge_mocap = m.body_mocapid[mujoco.mj_name2id(m, mujoco.mjtObj.mjOBJ_BODY, "bridge")]

    carry_t = {j: (t, s) for t, kind, j, s in tl.events if kind == "carry"}
    release_t = {j: (t, s) for t, kind, j, s in tl.events if kind == "release"}
    state = ["wait"] * len(plan)
    jrng = random.Random(1000 + seed)
    rel_pose = {}

    def set_robot(st):
        d.qpos[qa["base_y"]] = st["base"]
        d.qpos[qa["lift"]] = st["zb"] - C.zb_rcv
        fold = 0.0 if st["zb"] >= C.zb_fold - 1e-6 else math.pi / 2
        d.qpos[qa["fold_R"]] = d.qpos[qa["fold_L"]] = fold
        d.qpos[qa["cart_L"]] = st["xL"] + C.stow_x
        d.qpos[qa["cart_R"]] = st["xR"] - C.stow_x
        for s in "LR":
            d.qpos[qa[f"link_{s}"]] = d.qpos[qa[f"linklo_{s}"]] = st["th"]
            d.qpos[qa[f"drop_{s}"]] = -st["th"]
        d.qvel[rob_dofs] = 0.0

    def carried_pose(j, s):
        p = plan[j]
        o = d.xpos[drop[s]]
        return np.array([o[0], o[1] + C.sh_L - p["L"] / 2, o[2] + B.SH_BOT + C.sh_t + p["H"] / 2 + 0.002])

    def place_bag(j, pos, yaw=0.0):
        a = bag_q[j]
        d.qpos[a:a + 3] = pos
        d.qpos[a + 3:a + 7] = [math.cos(yaw / 2), 0, 0, math.sin(yaw / 2)]
        d.qvel[bag_v[j]:bag_v[j] + 6] = 0.0

    # feed timing: each bag leaves the spawn point so that it reaches the shovel at its "carry" time
    set_robot(tl.at(0.0)); mujoco.mj_forward(m, d)
    v_feed = 1.0                                                    # FPC speed [U2]
    start_t = {}
    for j, (tc, s) in carry_t.items():
        st = tl.at(tc - 1e-3)
        path, _ = feed_path(st["base"], recv_belt(st["base"], plan[j]["L"]))
        start_t[j] = tc - along(path, 1e9)[2] / v_feed
    t0 = min(0.0, min(start_t.values()))

    T_END = tl.t + 4.0
    frames, cam = [], camera(lookat=(0.0, 4.6, 0.25), distance=6.0, azimuth=-128, elevation=-33)
    rend = mujoco.Renderer(m, height=360, width=640) if video else None
    opt = mujoco.MjvOption(); opt.geomgroup[3] = 0
    t_frame, frame_dt = t0, 0.2
    d.time = t0
    log_t, log_n = [], []
    def kinematic_update(t):
        st = tl.at(t)
        set_robot(st)
        mujoco.mj_kinematics(m, d)
        path, n_fpc = feed_path(st["base"], recv_belt(st["base"], 0.7))
        fpc_len = along(path[:n_fpc], 1e9)[2]
        for k, mid in enumerate(fpc_mocap):                  # FPC links and the bridge follow the robot
            sk = k * 0.15 + 0.075
            if sk < fpc_len:
                pos, hd, _ = along(path[:n_fpc], sk)
                d.mocap_pos[mid] = [pos[0], pos[1], C.fpc_z - 0.05]
                d.mocap_quat[mid] = [math.cos((hd - math.pi / 2) / 2), 0, 0, math.sin((hd - math.pi / 2) / 2)]
            else:
                d.mocap_pos[mid] = [0, 0, -5]
        d.mocap_pos[bridge_mocap] = [0, st["base"] + C.dk_y0 - C.br_L / 2 + 0.3, C.fpc_z - 0.035]
        for j in range(len(plan)):
            if state[j] == "free":
                continue
            tc, s = carry_t[j]
            if t >= tc:
                place_bag(j, carried_pose(j, s))
            elif t >= start_t[j]:
                pth, _ = feed_path(st["base"], recv_belt(st["base"], plan[j]["L"]))
                pos, hd, _ = along(pth, (t - start_t[j]) * v_feed)
                place_bag(j, pos + np.array([0, 0, plan[j]["H"] / 2]), hd - math.pi / 2)
            else:
                place_bag(j, np.array([-6 - 0.6 * (j % 10), -4 - 0.9 * (j // 10), 0.5]))
        mujoco.mj_kinematics(m, d)

    rel_queue = sorted((t, j) for j, (t, s) in release_t.items())
    q_i = 0
    while d.time < T_END:
        while q_i < len(rel_queue) and d.time >= rel_queue[q_i][0]:
            t_r, j = rel_queue[q_i]; q_i += 1
            kinematic_update(t_r)                              # bag on the shovel at the release instant
            state[j] = "free"
            m.geom_contype[bag_g[j]] = m.geom_conaffinity[bag_g[j]] = 1
            m.body_contype[bag_b[j]] = m.body_conaffinity[bag_b[j]] = 1   # broad-phase filter is per body too
            m.body_gravcomp[bag_b[j]] = 0.0
            d.qvel[bag_v[j]:bag_v[j] + 6] = 0.0
            if rule in ("support", "spread"):              # lay the bag down on the measured support (3D-vision stand-in)
                a = bag_q[j]; p = plan[j]
                z0 = d.qpos[a + 2] - p["H"] / 2 - 0.001
                top = -1.0
                for fx in (-0.4, 0.0, 0.4):
                    for fy in (-0.4, 0.0, 0.4):
                        pnt = np.array([d.qpos[a] + fx * p["W"], d.qpos[a + 1] + fy * p["L"], z0])
                        gid = np.array([-1], dtype=np.int32)
                        dist = mujoco.mj_ray(m, d, pnt, np.array([0, 0, -1.0]), np.array([1, 1, 0, 0, 0, 0], dtype=np.uint8), 1, bag_b[j], gid)
                        if dist >= 0:
                            top = max(top, z0 - dist)
                if top > -1.0:
                    d.qpos[a + 2] = top + p["H"] / 2 + 0.004
                mujoco.mj_kinematics(m, d)
            if jitter > 0:
                a = bag_q[j]
                slack = max(0.0, C.slice_d - plan[j]["L"] - 0.005)   # only into the free space on the door side
                d.qpos[a + 1] -= jrng.uniform(0.0, min(jitter, slack))
                mujoco.mj_kinematics(m, d)
            rel_pose[j] = d.qpos[bag_q[j]:bag_q[j] + 3].copy()
        mujoco.mj_step(m, d)
        if d.time >= t_frame:
            if rend:
                kinematic_update(d.time)
                rend.update_scene(d, camera=cam, scene_option=opt)
                frames.append(rend.render().copy())
            log_t.append(d.time); log_n.append(sum(1 for x in state if x == "free"))
            t_frame += frame_dt

    # ---- results
    res = []
    for j, p in enumerate(plan):
        a = bag_q[j]
        pos = d.qpos[a:a + 3]; q = d.qpos[a + 3:a + 7]
        up = 1 - 2 * (q[1] ** 2 + q[2] ** 2)
        tgt = np.array([p["x"], p["y"], p["z"] + p["H"] / 2])
        res.append(dict(j=j, dxy=float(np.linalg.norm(pos[:2] - tgt[:2])), dz=float(pos[2] - tgt[2]),
                        tilt=math.degrees(math.acos(max(-1, min(1, up))))))
    run.last = dict(m=m, d=d, plan=plan, bag_b=bag_b, bag_q=bag_q, bag_v=bag_v, bag_g=bag_g, qa=qa, rob_dofs=rob_dofs,
                    drop=drop, fpc_mocap=fpc_mocap, bridge_mocap=bridge_mocap, cam=cam, opt=opt)
    return plan, types, n_slices, tl, res, frames, (log_t, log_n)


RULE_EN = {"plan": "as planned (every layer packed to the hold width)",
           "support": "support-aware (upper rows ≤ 2 × {:.2f} m wider than the row below; bag laid on the measured support)".format(OVERHANG),
           "spread": "spread (support-aware, and every row spread to its allowed width: outer bags against the walls / edges)"}
SEC = (C.hold_b + C.hold_t) / 2 * 0.438 + C.hold_t * (C.hold_h - 0.438)   # LD3-45 proxy section area


def summary(seed, rule, plan, n_slices, tl, res):
    length = n_slices * C.slice_d
    vol = sum(p["L"] * p["W"] * p["H"] for p in plan)
    return dict(seed=seed, rule=rule, n=len(plan), t=tl.t, rate=60 * len(plan) / tl.t, fill=vol / (SEC * length),
                tilted=sum(r["tilt"] > 20 for r in res), moved=sum(r["dxy"] > 0.05 for r in res),
                worst=max(r["dxy"] for r in res), length=length,
                per_layer=[sum(1 for p in plan if p["layer"] == i) for i in range(3)])


def write_detail(seed, rule, plan, res):
    md = [f"# Full-hold loading, per bag: {RULE_EN[rule]}, seed {seed}", "",
          "| # | Slice | Layer | Type | x (m) | Horizontal move (mm) | Vertical vs nominal (mm) | Tilt (°) |", "|---|---|---|---|---|---|---|---|"]
    for r, p in zip(res, plan):
        md.append(f"| {r['j']} | {p['slice'] + 1} | {p['layer'] + 1} | {EN[p['type']]} | {p['x']:+.3f} | {r['dxy'] * 1000:.0f} | {r['dz'] * 1000:+.0f} | {r['tilt']:.1f} |")
    (OUT / f"full_hold_{rule}.md").write_text(NL.join(md) + NL, encoding="utf-8")


def write_summary(rows):
    steady = 60 * C.n_slice / (sum(C.layer_time(L) for L in C.layers) + C.t_slice)
    md = ["# Full-hold loading: continuous feed, slice-by-slice stacking, physics settling", "",
          "System-level run (`sim/full_hold.py`): bags of the six facts.md types arrive through the door on the FPC "
          "(90° turn, bridge, deck), the robot follows the cycle timeline of `check_b2.py` slice by slice from the deep "
          "end, and every bag is released at its placement and then settled by MuJoCo physics against the floor, the "
          "lower bags and the sloped LD3-45 liner (hold geometry: `cad/HOLD.stl`).", "",
          f"Stacked length: {rows[0]['length']:.2f} m of {C.fwd_L:.2f} m — the slices the machine can reach before the door zone "
          f"(`check_b2.py`). Steady-state design rate: {steady:.1f} bags/min.", "",
          "| Stacking rule | Seed | Bags (layer 1 / 2 / 3) | Time (s) | Rate incl. slice changes (bags/min) | Volume fill | Tilted > 20° | Moved > 50 mm | Worst move (mm) |",
          "|---|---|---|---|---|---|---|---|---|"]
    for r in rows:
        md.append(f"| {r['rule']} | {r['seed']} | {r['n']} ({' / '.join(map(str, r['per_layer']))}) | {r['t']:.0f} | {r['rate']:.1f} | "
                  f"{r['fill']:.0%} | {r['tilted']} | {r['moved']} | {r['worst'] * 1000:.0f} |")
    md += ["", "Rules:", ""] + [f"- **{k}**: {v}." for k, v in RULE_EN.items()] + ["",
           "Per-bag tables (seed 1): " + ", ".join(f"[`full_hold_{k}.md`](full_hold_{k}.md)" for k in RULE_EN) + ".", "",
           "Simplifications: the robot is kinematic and contact-free (clearances are in `check_b2.py`); bags are released "
           "at the shovel (the belt / nose placement is `track_placement.py`, the cycle pressures are `loading_cycle.py` and "
           "`pressure_transient.py`); bags are rigid boxes, which tip more readily than real soft bags; the hold section "
           "is the LD3-45 proxy liner."]
    (OUT / "full_hold.md").write_text(NL.join(md) + NL, encoding="utf-8")
    return md


def save_media(frames, log):
    from PIL import Image
    if not frames:
        return
    gif = ROOT / "docs" / "gifs" / "sim_full_hold.gif"
    sub = frames[::4]
    ims = [Image.fromarray(f).resize((448, 252)).convert("P", palette=Image.ADAPTIVE, colors=64) for f in sub]
    ims[0].save(gif, save_all=True, append_images=ims[1:], duration=60, loop=0, optimize=True)
    ff = shutil.which("ffmpeg")
    if ff:
        h, w = frames[0].shape[:2]
        p = subprocess.Popen([ff, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", "25",
                              "-i", "-", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "26", str(OUT / "full_hold.mp4")],
                             stdin=subprocess.PIPE)
        for f in frames:
            p.stdin.write(f.tobytes())
        p.stdin.close(); p.wait()
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    fig, ax = plt.subplots(figsize=(6.4, 3.0), dpi=110)
    ax.plot(log[0], log[1])
    ax.set_xlabel("time (s)"); ax.set_ylabel("bags placed"); ax.set_title("Full-hold loading: bags placed over time", fontsize=9)
    ax.grid(alpha=0.3); fig.tight_layout(); fig.savefig(OUT / "full_hold.png")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("--no-video", action="store_true")
    a = ap.parse_args()
    rows = []
    for rule in ("plan", "support", "spread"):
        for seed in range(1, a.seeds + 1):
            video = (rule == "spread" and seed == 1 and not a.no_video)
            plan, types, n_slices, tl, res, frames, log = run(seed, video=video, rule=rule)
            rows.append(summary(seed, rule, plan, n_slices, tl, res))
            if seed == 1:
                write_detail(seed, rule, plan, res)
            if video:
                save_media(frames, log)
            r = rows[-1]
            print(f"{rule:8s} seed {seed}: {r['n']} bags {r['per_layer']}, {r['rate']:.1f}/min, fill {r['fill']:.0%}, tilted {r['tilted']}, moved {r['moved']}, worst {r['worst']*1000:.0f} mm", flush=True)
    print(NL.join(write_summary(rows)[:12]))
