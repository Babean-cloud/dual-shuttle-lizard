"""Full-hold unloading: suck - drag - catch from an irregular stack, bags sent out through the door.

    python -I sim/full_hold_unload.py [--seeds 3] [--no-video]

1. Stack: sim/full_hold.py loads the hold with the "spread" rule and a random placement error of
   ±15 mm / ±4° per bag (a hand-stacked pile, facts [B5]); the stack settles under physics.
2. Unloading, slice by slice from the door side, top layer first, one bag per shovel per pair
   (design/B2_运动副.md "吸—拖—接", timing as check_b2's irregular-unloading cycle):
   - the shovel goes to the bag in its lower four-bar position with its top <= 10 mm below the bag bottom
     (layer 1: lower position on the floor, the bag edge has to climb the nose);
   - the pad pulls the front face back by pul_L in 0.8 s. The pull is a stiff spring towards the trolley
     path, saturated at the suction limit (vac_p x pad area x vac_eff, as check_b2). If the face lags the
     trolley by more than 40 mm the pad tears off: the bag falls back to the fallback (track-style
     insertion), counted and charged two chassis strokes of extra time;
   - only the active shovel and its nose are solid while it pulls, so the bag really lands on them;
   - caught bags ride the shovel, are handed over at the centreline to the reversed deck and leave on the
     FPC through the door.
Measured: pull force per bag, pad tear-offs, bags left behind on the shovel nose, neighbours disturbed,
bags that fall from upper layers, unloading rate over the whole hold.
"""
import argparse
import math
import pathlib
import sys

import mujoco
import numpy as np

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from design_link import C, OUT, ROOT  # noqa: E402
import b2_model as B  # noqa: E402
import full_hold as F  # noqa: E402

NL = chr(10)
F_SUCK = B.F_SUCK
T_DRAG = 0.8                     # drag time in check_b2's t_pull
KP, KD = 20000.0, 1500.0         # pad spring towards the trolley path (stiff: the trolley is position-controlled)
TEAR_T = 0.15                    # demand above the suction limit for this long tears the pad off (single-step spikes do not)
TEAR = 0.10                      # or the face lagging the trolley by more than this
DT_U = 0.001                     # unloading time step (box-on-box sliding chatters at 2 ms)
JITTER = 0.03                    # uneven faces: ±30 mm along the hold per bag
FRAME_DT = 0.2


class Unloader:
    def __init__(self, video):
        S = F.run.last
        self.__dict__.update(S)
        self.m.opt.timestep = DT_U
        self.st = dict(base=self.d.qpos[self.qa["base_y"]], zb=C.zb_rcv, th=0.0, xL=0.0, xR=C.wait_x, aL=0.0, aR=0.0, pL=0.0, pR=0.0)
        jid = lambda n: mujoco.mj_name2id(self.m, mujoco.mjtObj.mjOBJ_JOINT, n)
        for n in ("arm_L", "arm_R", "puller_L", "puller_R"):
            self.qa[n] = self.m.jnt_qposadr[jid(n)]
        gid = lambda n: mujoco.mj_name2id(self.m, mujoco.mjtObj.mjOBJ_GEOM, n)
        self.solid = {s: [gid(f"shovel_{s}"), gid(f"nose_{s}")] for s in "LR"}
        self.tip_geom = {s: gid(f"shovel_{s}") for s in "LR"}
        self.nose = {s: gid(f"nose_{s}") for s in "LR"}
        for s in "LR":                                   # shovel and nose impose the belt friction on bags (MuJoCo would take the larger 0.6)
            for g in self.solid[s]:
                self.m.geom_priority[g] = 1
                self.m.geom_friction[g][0] = C.mu_belt
        self.carried = {}                # side -> [bag, offset now (3,), offset target (3,), t0, dur]
        self.out = []                    # [bag, t0]
        self.gone = set()
        self.rend = mujoco.Renderer(self.m, height=360, width=640) if video else None
        self.frames, self.t_frame = [], self.d.time
        self.t_start = self.d.time
        self.picks = []

    # ---- kinematic robot and bags
    def set_robot(self):
        d, qa, st = self.d, self.qa, self.st
        d.qpos[qa["base_y"]] = st["base"]
        d.qpos[qa["lift"]] = st["zb"] - C.zb_rcv
        d.qpos[qa["fold_R"]] = d.qpos[qa["fold_L"]] = 0.0 if st["zb"] >= C.zb_fold - 1e-6 else math.pi / 2
        d.qpos[qa["cart_L"]] = st["xL"] + C.stow_x
        d.qpos[qa["cart_R"]] = st["xR"] - C.stow_x
        for s in "LR":
            d.qpos[qa[f"link_{s}"]] = d.qpos[qa[f"linklo_{s}"]] = st["th"]
            d.qpos[qa[f"drop_{s}"]] = -st["th"]
            d.qpos[qa[f"arm_{s}"]] = st["a" + s]
            d.qpos[qa[f"puller_{s}"]] = st["p" + s]
        d.qvel[self.rob_dofs] = 0.0

    def bag_pose(self, j, pos, yaw=0.0):
        a, v = self.bag_q[j], self.bag_v[j]
        self.d.qpos[a:a + 3] = pos
        self.d.qpos[a + 3:a + 7] = [math.cos(yaw / 2), 0, 0, math.sin(yaw / 2)]
        self.d.qvel[v:v + 6] = 0.0

    def contacts(self, j, on):
        g, b = self.bag_g[j], self.bag_b[j]
        self.m.geom_contype[g] = self.m.geom_conaffinity[g] = int(on)
        self.m.body_contype[b] = self.m.body_conaffinity[b] = int(on)
        self.m.body_gravcomp[b] = 0.0 if on else 1.0

    def shovel_solid(self, s, on):
        for g in self.solid[s]:
            self.m.geom_contype[g] = self.m.geom_conaffinity[g] = int(on)
        b = self.drop[s]
        self.m.body_contype[b] = self.m.body_conaffinity[b] = int(on)

    def tip_y(self, s):
        return self.d.geom_xpos[self.tip_geom[s]][1] + C.sh_L / 2

    def shovel_top(self, s):
        return self.d.geom_xpos[self.tip_geom[s]][2] + C.sh_t / 2

    def kinematic(self):
        self.set_robot()
        mujoco.mj_kinematics(self.m, self.d)
        t = self.d.time
        for s, (j, o0, o1, t0, dur) in list(self.carried.items()):
            u = F.ease((t - t0) / dur) if dur > 0 else 1.0
            self.bag_pose(j, self.d.xpos[self.drop[s]] + o0 + (o1 - o0) * u)
        path, n_fpc = F.feed_path(self.st["base"], F.recv_belt(self.st["base"], 0.7))
        fpc_len = F.along(path[:n_fpc], 1e9)[2]
        for k, mid in enumerate(self.fpc_mocap):
            sk = k * 0.15 + 0.075
            if sk < fpc_len:
                pos, hd, _ = F.along(path[:n_fpc], sk)
                self.d.mocap_pos[mid] = [pos[0], pos[1], C.fpc_z - 0.05]
                self.d.mocap_quat[mid] = [math.cos((hd - math.pi / 2) / 2), 0, 0, math.sin((hd - math.pi / 2) / 2)]
            else:
                self.d.mocap_pos[mid] = [0, 0, -5]
        self.d.mocap_pos[self.bridge_mocap] = [0, self.st["base"] + C.dk_y0 - C.br_L / 2 + 0.3, C.fpc_z - 0.035]
        for item in list(self.out):
            j, t0 = item
            H, L = self.plan[j]["H"], self.plan[j]["L"]
            pth, _ = F.feed_path(self.st["base"], F.recv_belt(self.st["base"], L))
            tot = F.along(pth, 1e9)[2]
            s_ = tot - (t - t0) * 1.0
            if s_ <= 0:
                self.out.remove(item); self.gone.add(j)
                self.bag_pose(j, np.array([-6 - 0.6 * (j % 10), -4 - 0.9 * (j // 10), 0.5]))
                continue
            pos, hd, _ = F.along(pth, s_)
            self.bag_pose(j, pos + np.array([0, 0, H / 2]), hd - math.pi / 2)
        for j in self.gone:
            self.bag_pose(j, np.array([-6 - 0.6 * (j % 10), -4 - 0.9 * (j // 10), 0.5]))
        mujoco.mj_kinematics(self.m, self.d)

    def step(self, force=None):
        # only the robot matters for contacts; contact-free bags (carried, on the conveyor, gone) are refreshed per frame
        self.set_robot()
        self.d.qfrc_applied[:] = 0.0
        if force is not None:
            j, fvec, pnt = force
            mujoco.mj_applyFT(self.m, self.d, fvec, np.zeros(3), pnt, self.bag_b[j], self.d.qfrc_applied)
        mujoco.mj_step(self.m, self.d)
        if self.d.time >= self.t_frame:                 # bookkeeping runs on the frame clock with or without video
            self.kinematic()
            if self.rend:
                self.rend.update_scene(self.d, camera=self.cam, scene_option=self.opt)
                self.frames.append(self.rend.render().copy())
            self.t_frame += FRAME_DT

    def move(self, dur, **target):
        s0 = dict(self.st); s1 = dict(s0); s1.update(target)
        n = max(1, int(round(dur / DT_U)))
        for i in range(n):
            u = F.ease((i + 1) / n)
            self.st = {k: s0[k] + (s1[k] - s0[k]) * u for k in s0}
            self.step()

    def wait(self, dur):
        self.move(dur)

    # ---- one pick
    def bag_state(self, j):
        b = self.bag_b[j]
        pos = self.d.xpos[b].copy()
        R = self.d.xmat[b].reshape(3, 3)
        return pos, R[2, 2], math.atan2(R[1, 0], R[0, 0])

    def supports(self, j):
        """Bags directly under bag j (top within 40 mm of its bottom, overlapping in x and y)."""
        p = self.plan[j]
        pos = self.d.xpos[self.bag_b[j]]
        bottom = pos[2] - p["H"] / 2
        out = []
        for k in self.remaining():
            if k == j:
                continue
            q, pk = self.d.xpos[self.bag_b[k]], self.plan[k]
            if abs(q[2] + pk["H"] / 2 - bottom) < 0.04 and abs(q[0] - pos[0]) < (p["W"] + pk["W"]) / 2 - 0.02                     and abs(q[1] - pos[1]) < (p["L"] + pk["L"]) / 2:
                out.append(k)
        return out

    def set_nose(self, s, drop):
        """Re-shape the nose-ramp stand-in so that it ends `drop` below the shovel top (on the floor or on the bag below)."""
        a = math.atan(drop / B.NOSE)
        g = self.nose[s]
        self.m.geom_size[g][1] = B.NOSE / 2 / math.cos(a) + 0.004
        mid_y, mid_z = C.sh_L + B.NOSE / 2, B.SH_BOT + C.sh_t - drop / 2
        self.m.geom_pos[g][1:] = [mid_y - B.NOSE_T * math.sin(a), mid_z - B.NOSE_T * math.cos(a)]
        self.m.geom_quat[g] = [math.cos(-a / 2), math.sin(-a / 2), 0, 0]

    def pick_pose(self, j):
        p = self.plan[j]
        pos, up, yaw = self.bag_state(j)
        bottom = pos[2] - p["H"] / 2
        face = pos[1] - p["L"] / 2
        sup = self.supports(j)
        step_faces = [self.d.xpos[self.bag_b[k]][1] - self.plan[k]["L"] / 2 for k in sup]
        protrude = bool(step_faces) and min(step_faces) < face - 0.01
        if bottom < 0.06:                                   # on the floor: lower position, nose down to the floor
            zb, drop = C.layers[0]["zbb"], C.sh_t + C.lip_gap + 0.001
        elif protrude:                                      # a lower bag sticks out: the skid rides on its top
            top = max(self.d.xpos[self.bag_b[k]][2] + self.plan[k]["H"] / 2 for k in sup)
            zb, drop = top + 0.003 - C.sh_up_dz + C.drp, C.sh_t + 0.003
        else:                                               # flush face: shovel top 10 mm under the bag bottom, no ramp:
            zb, drop = bottom - C.sh_t - 0.01 - C.sh_up_dz + C.drp, None   # the Ø12 nose roller sits right at the face
        zb = max(C.layers[0]["zbb"], zb)
        # with a ramp (floor, or skid on a protruding bag) its end stops 5 mm short of the face; without one the tip does
        reach = (B.NOSE if drop is not None else 0.0) + 0.005
        base = face - reach - (C.sh_y0 + C.sh_L)
        return dict(zb=zb, th=-math.pi / 2, base=base, x=pos[0], face=face, bottom=bottom, up=up, drop=drop, protrude=protrude, reach=reach)

    def pick(self, j, s):
        p = self.plan[j]
        pp = self.pick_pose(j)
        others = [k for k in range(len(self.plan)) if k != j and k not in self.gone and k not in [c[0] for c in self.carried.values()]
                  and all(k != o[0] for o in self.out)]
        before = {k: self.d.xpos[self.bag_b[k]].copy() for k in others}
        arm_in = -math.pi / 2 if s == "R" else math.pi / 2
        tgt = dict(zb=pp["zb"], th=pp["th"], base=pp["base"], **{"x" + s: pp["x"], "a" + s: arm_in, "p" + s: 0.03})
        dur = max(C.tm(abs(pp["zb"] - self.st["zb"]), C.vZ, C.aZ), C.tm(abs(pp["x"] - self.st["x" + s]), C.vX, C.aX),
                  C.tm(abs(pp["base"] - self.st["base"]), C.v_c, C.a_c), C.t_drp if self.st["th"] == 0 else 0.0) + C.t_set
        self.move(dur, **tgt)
        rec = dict(j=j, side=s, layer=p["layer"], slice=p["slice"], type=p["type"], peak=0.0, result="ok", step=pp["protrude"])
        if pp["up"] < math.cos(math.radians(20)):
            rec["result"] = "tilted bag: fallback"
        else:
            self.shovel_solid(s, True)
            if pp["drop"] is not None:
                self.set_nose(s, pp["drop"])
            else:
                self.m.geom_contype[self.nose[s]] = self.m.geom_conaffinity[self.nose[s]] = 0
            mujoco.mj_kinematics(self.m, self.d)
            face0 = pp["face"]
            pull = C.pul_L + pp["reach"]                     # the shovel tip stands `reach` off the face
            n = int(T_DRAG / DT_U)
            sat = 0.0
            torn = False
            for i in range(n + int(0.3 / DT_U)):
                u = min((i + 1) / n, 1.0)
                y_t = face0 - pull * F.ease(u)
                v_t = -pull * math.pi / (2 * T_DRAG) * math.sin(math.pi * u) if u < 1 else 0.0
                self.st["p" + s] = 0.03 - C.pul_L * F.ease(u)
                b = self.bag_b[j]
                pos = self.d.xpos[b]
                face = pos[1] - p["L"] / 2
                vy = self.d.qvel[self.bag_v[j] + 1]
                if face - y_t > TEAR:
                    torn = True
                    break
                fy = KP * (y_t - face) + KD * (v_t - vy)
                sat = sat + DT_U if fy < -F_SUCK else 0.0
                if sat > TEAR_T:
                    torn = True
                    break
                fy = max(-F_SUCK, min(60.0, fy))
                rec["peak"] = max(rec["peak"], -fy)
                pnt = np.array([pos[0], face, pos[2] - p["H"] / 2 + C.pad_z])
                self.step(force=(j, np.array([0.0, fy, 0.0]), pnt))
            if torn:
                rec["result"] = "pad tore off: fallback"
            else:
                pos, up, _ = self.bag_state(j)
                on = pos[1] < self.tip_y(s) - 0.02 and (pos[2] - p["H"] / 2) > self.shovel_top(s) - 0.03 and up > 0.9
                if not on:
                    rec["result"] = "not on the shovel: fallback"
            self.shovel_solid(s, False)
        if rec["result"] != "ok":
            self.wait(2 * C.t_cr)                       # fallback: track-style insertion, two chassis strokes
        # catch: the belt carries the bag to its riding position on the shovel
        self.contacts(j, False)
        o_now = self.d.xpos[self.bag_b[j]] - self.d.xpos[self.drop[s]]
        o_tgt = np.array([0.0, C.sh_L - p["L"] / 2, B.SH_BOT + C.sh_t + p["H"] / 2 + 0.002])
        self.carried[s] = [j, o_now, o_tgt, self.d.time, C.sh_L / C.v_rcv]
        self.st["a" + s] = 0.0
        moved = [k for k in others if np.linalg.norm(self.d.xpos[self.bag_b[k]] - before[k]) > 0.05]
        rec["disturbed"] = len(moved)
        self.picks.append(rec)

    def handoff(self, s):
        if s not in self.carried:
            return
        j = self.carried.pop(s)[0]
        self.out.append([j, self.d.time])
        self.wait(C.t_rcv)

    # ---- whole hold
    def remaining(self):
        busy = {c[0] for c in self.carried.values()} | {o[0] for o in self.out} | self.gone
        return [j for j in range(len(self.plan)) if j not in busy]

    def run(self):
        while True:
            rem = self.remaining()
            if not rem:
                break
            k = max(self.plan[j]["slice"] for j in rem)                       # nearest slice to the door
            in_k = [j for j in rem if self.plan[j]["slice"] == k]
            top = max(self.plan[j]["layer"] for j in in_k)
            row = [j for j in in_k if self.plan[j]["layer"] == top]
            left = sorted([j for j in row if self.d.xpos[self.bag_b[j]][0] <= 0], key=lambda j: self.d.xpos[self.bag_b[j]][0])
            right = sorted([j for j in row if self.d.xpos[self.bag_b[j]][0] > 0], key=lambda j: -self.d.xpos[self.bag_b[j]][0])
            pair = []
            if left:
                pair.append((left[0], "L"))
            if right:
                pair.append((right[0], "R"))
            if not left and not right:
                break
            for j, s in pair:
                self.pick(j, s)
            # back to the receiving height and hand over at the centreline (deck reversed, out on the FPC)
            back = self.st["base"] - C.irr_app
            dur = max(C.tm(abs(self.st["zb"] - C.zb_rcv), C.vZ, C.aZ), C.tm(C.irr_app, C.v_c, C.a_c),
                      C.tm(max(abs(self.st["xL"]), abs(self.st["xR"])), C.vX, C.aX)) + C.t_set
            first = "L" if "L" in self.carried else "R"
            pos = dict(xL=0.0, xR=C.wait_x) if first == "L" else dict(xL=-C.wait_x, xR=0.0)
            self.move(dur, base=back, zb=C.zb_rcv, th=0.0, aL=0.0, aR=0.0, pL=0.0, pR=0.0, **pos)
            self.handoff(first)
            if self.carried:
                self.move(C.t_swap, xL=-C.wait_x, xR=0.0)
                self.handoff("R")
        while self.out:
            self.wait(0.5)
        return self.d.time - self.t_start


def run_seed(seed, video):
    F.run(seed, video=False, rule="spread", jitter=JITTER)
    U = Unloader(video)
    U.pre_tilted = sum(1 for j in range(len(U.plan)) if U.d.xmat[U.bag_b[j]][8] < math.cos(math.radians(20)))
    for j in range(len(U.plan)):                 # every bag starts from its settled pose in the stack
        U.contacts(j, True)
    t = U.run()
    picks = U.picks
    n = len(picks)
    ok = [p for p in picks if p["result"] == "ok"]
    return U, dict(seed=seed, n=n, ok=len(ok), t=t, rate=60 * n / t,
                   fallback={r: sum(1 for p in picks if p["result"] == r) for r in sorted({p["result"] for p in picks if p["result"] != "ok"})},
                   peak=max(p["peak"] for p in picks), peak_ok=max((p["peak"] for p in ok), default=0.0),
                   disturbed=sum(p["disturbed"] for p in picks), pre_tilted=U.pre_tilted)


def save_media(frames):
    import shutil
    import subprocess
    from PIL import Image
    if not frames:
        return
    sub = frames[::4]
    ims = [Image.fromarray(f).resize((448, 252)).convert("P", palette=Image.ADAPTIVE, colors=64) for f in sub]
    ims[0].save(ROOT / "docs" / "gifs" / "sim_full_hold_unload.gif", save_all=True, append_images=ims[1:], duration=60, loop=0, optimize=True)
    ff = shutil.which("ffmpeg")
    if ff:
        h, w = frames[0].shape[:2]
        p = subprocess.Popen([ff, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", "25",
                              "-i", "-", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "26", str(OUT / "full_hold_unload.mp4")],
                             stdin=subprocess.PIPE)
        for f in frames:
            p.stdin.write(f.tobytes())
        p.stdin.close(); p.wait()


def write(rows, picks1, name="full_hold_unload.md"):
    steady = 60 / C.t_irr
    md = ["# Full-hold unloading: suck – drag – catch from a hand-stacked pile", "",
          f"The hold is first loaded by `full_hold.py` (spread rule) with a random placement error of ±{JITTER*1000:.0f} mm / ±{JITTER*100:.1f}° per bag, "
          "then unloaded slice by slice from the door side, top layer first, one bag per shovel per pair. The pad pull is a stiff spring "
          f"towards the trolley path saturated at {F_SUCK:.0f} N; a demand above that limit for more than {TEAR_T*1000:.0f} ms (or a face lagging the trolley by more than {TEAR*1000:.0f} mm) tears the pad off "
          "(fallback: track-style insertion, +2 chassis strokes). Only the active shovel and its nose are solid while it pulls.", "",
          f"Steady-state design rate for irregular unloading (`check_b2.py`): {steady:.1f} bags/min.", "",
          "| Seed | Bags | Caught by suction | Fallbacks | Peak pull, all / caught (N) | Neighbours moved > 50 mm | Time (s) | Rate (bags/min) |",
          "|---|---|---|---|---|---|---|---|"]
    for r in rows:
        fb = "; ".join(f"{v} × {k.split(':')[0]}" for k, v in r["fallback"].items()) or "0"
        md.append(f"| {r['seed']} | {r['n']} | {r['ok']} | {fb} | {r['peak']:.0f} / {r['peak_ok']:.0f} | {r['disturbed']} | {r['t']:.0f} | {r['rate']:.1f} |")
    md += ["", "Per bag (seed 1):", "", "| Order | Bag | Slice | Layer | Type | Shovel | Skid on a protruding bag | Peak pull (N) | Neighbours moved | Result |", "|---|---|---|---|---|---|---|---|---|---|"]
    for i, p in enumerate(picks1):
        md.append(f"| {i + 1} | {p['j']} | {p['slice'] + 1} | {p['layer'] + 1} | {F.EN[p['type']]} | {p['side']} | {'yes' if p['step'] else ''} | {p['peak']:.0f} | {p['disturbed']} | {p['result']} |")
    md += ["", "Simplifications: kinematic robot (only the pulling shovel collides); the pad is a saturated spring on the bag's front face, "
           "not the full arm / ball-joint chain of `suck_drag.py`; rigid boxes; fallbacks are charged time but not simulated."]
    (OUT / name).write_text(NL.join(md) + NL, encoding="utf-8")
    return md


if __name__ == "__main__":
    import json
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=3)
    ap.add_argument("--seed", type=int, help="run only this seed and save it to results/unload_parts/ (for parallel runs)")
    ap.add_argument("--merge", action="store_true", help="merge the saved seeds of this --t-drag into the results table")
    ap.add_argument("--no-video", action="store_true")
    ap.add_argument("--t-drag", type=float, default=0.8, help="drag time for pul_L (check_b2 uses 0.8 s)")
    a = ap.parse_args()
    T_DRAG = a.t_drag
    parts = OUT / "unload_parts"
    name = "full_hold_unload.md" if abs(T_DRAG - 0.8) < 1e-9 else f"full_hold_unload_tdrag{T_DRAG:g}.md"
    if a.seed or a.merge:
        if a.seed:
            parts.mkdir(exist_ok=True)
            U, r = run_seed(a.seed, video=(a.seed == 1 and not a.no_video))
            if a.seed == 1 and not a.no_video:
                save_media(U.frames)
            (parts / f"t{T_DRAG:g}_s{a.seed}.json").write_text(json.dumps(dict(row=r, picks=U.picks), default=float), encoding="utf-8")
            print(f"seed {a.seed} (t_drag {T_DRAG}): tilted before unloading {r['pre_tilted']}; {r['n']} bags, {r['ok']} by suction, fallbacks {r['fallback']}, "
                  f"peak {r['peak']:.0f} N, disturbed {r['disturbed']}, {r['t']:.0f} s, {r['rate']:.1f}/min", flush=True)
        else:
            got = [json.loads(p.read_text(encoding="utf-8")) for p in sorted(parts.glob(f"t{T_DRAG:g}_s*.json"))]
            got.sort(key=lambda g: g["row"]["seed"])
            print(NL.join(write([g["row"] for g in got], got[0]["picks"], name)[:12]))
    else:
        rows, picks1 = [], None
        for seed in range(1, a.seeds + 1):
            U, r = run_seed(seed, video=(seed == 1 and not a.no_video))
            rows.append(r)
            if seed == 1:
                picks1 = U.picks
                save_media(U.frames)
            print(f"seed {seed} (t_drag {T_DRAG}): {r['n']} bags, {r['ok']} by suction, {r['t']:.0f} s", flush=True)
        print(NL.join(write(rows, picks1, name)[:12]))
