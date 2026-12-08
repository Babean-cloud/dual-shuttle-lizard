"""Build the B2 MuJoCo model (MJCF) from the design parameters.

    python -I sim/b2_model.py            -> writes sim/b2.xml
    python -m mujoco.viewer --mjcf sim/b2.xml

Bodies and joints follow design/B2_骨架.md §2.1 (rigid bodies) and B2_运动副.md (J numbers):
  base      slide y (chassis drive, kinematic: the floor contact is studied in floor_pressure.py)
  lift      slide z           J07   beam + carriages
  fold_R/L  hinge y           J09   beam end segments (0 = flat)
  cart_R/L  slide x           J10   shuttle carts (0 = stow position ±stow_x)
  link_R/L  hinge x           J04a  upper four-bar link (0 = upper position, -pi/2 = lower)
  linklo    hinge x           J04b  lower link; the loop is closed by an equality constraint (J04c/d)
  drop      hinge x           J04c  shovel-root seat, carries the shovel (stays level)
  puller    slide y           J15   suction trolley on the far-side beam of the shovel (0 = at the tip)
  arm       hinge z           J16   swing arm (0 = parked along the shovel, ∓pi/2 = inward)
  pad       ball              J17   passive compliant ball joint; suction = MuJoCo adhesion actuator
Geometry is simplified (boxes, capsules); masses come from the parameter table.
"""
import math
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from design_link import C, ROOT  # noqa: E402

G = 9.81
S45 = math.sqrt(0.5)
L = C.drp_l                                      # four-bar link length
DY = L * S45                                     # link projection at ±45°
YC = C.cart_y1                                   # cart front face = four-bar pivots
Z_U = C.bm_h / 2 + C.drp_hp / 2                  # upper pivot height in the lift frame
Z_L = Z_U - C.drp_hp
SH_BOT = C.sh_up_dz - (Z_U + DY)                 # shovel bottom in the drop frame (upper position: zb + sh_up_dz)
ARM = C.sh_w / 2 + C.arm_off                     # arm length: pivot to shovel centreline
F_SUCK = C.vac_p * C.pad_w * C.pad_h * C.vac_eff  # suction pull, same formula as check_b2 (≈ 297 N)
NOSE = 0.08                                      # nose ramp horizontal run (stands in for the Ø12 nose roller + thin lip)
# The ramp's top surface runs from the shovel top at the tip down to 1 mm below the floor (shovel in its lower
# position), so a bag edge meets it without a step. Robot geoms do not collide with the floor.
NOSE_T = 0.003                                   # half thickness
NOSE_A = math.atan((C.sh_t + C.lip_gap + 0.001) / NOSE)
NOSE_HALF = NOSE / 2 / math.cos(NOSE_A) + 0.004
_mid = (C.sh_L + NOSE / 2, SH_BOT + C.sh_t - (C.sh_t + C.lip_gap + 0.001) / 2)
NOSE_POS = (_mid[0] - NOSE_T * math.sin(NOSE_A), _mid[1] - NOSE_T * math.cos(NOSE_A))

ROBOT = 'contype="2" conaffinity="0"'           # robot parts touch bags only, not each other or the floor
BLUE, DARK, ALU, BELT, ORANGE = ".23 .37 .55 1", ".15 .15 .17 1", ".78 .8 .82 1", ".12 .12 .12 1", ".9 .5 .15 1"
NO_CONTACT = 'contype="0" conaffinity="0"'
BELT_TILE_MAX = 0.01  # contact discretisation at the nose, not a physical belt joint
BELT_PROXY_MASS = 1.0  # servo-proxy inertia, redistributed from the existing shovel mass
NOSE_RADIUS = C.sh_lip / 2  # effective outer radius of the belt wrapped around the roller
NOSE_CENTER_Y = C.sh_L - NOSE_RADIUS
NOSE_DROP = C.sh_t - NOSE_RADIUS
BELT_SLOPE = (math.atan2(NOSE_DROP, NOSE_CENTER_Y)
              - math.asin(NOSE_RADIUS / math.hypot(NOSE_DROP, NOSE_CENTER_Y)))
BELT_TANGENT_Y = NOSE_CENTER_Y + NOSE_RADIUS * math.sin(BELT_SLOPE)
SLOPED_TOP_LENGTH = BELT_TANGENT_Y / math.cos(BELT_SLOPE)
SKID_NX, SKID_NY = 4, 5
SKID_START = 0.074  # rear of the existing UHMW plate, forward of the shovel root
SKID_END = C.sh_L - 0.0445  # front of the plate, behind the belt's return roller
SKID_CELL_AREA = C.sh_w * (SKID_END - SKID_START) / (SKID_NX * SKID_NY)


def f(*v):
    return " ".join(f"{x:.5f}" for x in v)


def belt_tiles(model, side_name="R"):
    body = model.body(f"belt_{side_name}")
    return slice(body.geomadr[0], body.geomadr[0] + body.geomnum[0])


def moving_belt(rounded_nose=False, side_name="R"):
    """One translating top plate, tiled so the loading test can remove support at the nose."""
    # Start with spare tiles behind the root. As the plate travels, they supply the top run.
    length = SLOPED_TOP_LENGTH if rounded_nose else C.sh_L
    top_count = math.ceil(length / BELT_TILE_MAX)
    pitch = length / top_count
    feed_count = math.ceil(C.slice_d / pitch)
    half_thickness = 0.001 if rounded_nose else C.sh_t / 2
    tiles = "\n".join(
        f'<geom name="belt_tile_{side_name}_{i + feed_count}" type="box" '
        f'size="{f(C.sh_w/2, pitch/2, half_thickness)}" '
        f'pos="{f(0, (i + 0.5) * pitch, -half_thickness)}" mass="0" '
        f'rgba="{BELT}" friction="{C.mu_belt} 0.005 0.0001" {ROBOT}/>'
        for i in range(-feed_count, top_count)
    )
    inertia = BELT_PROXY_MASS * (C.sh_w**2 + C.sh_L**2) / 12
    tilt = f' euler="{f(-BELT_SLOPE, 0, 0)}"' if rounded_nose else ""
    return f"""
          <body name="belt_{side_name}" pos="{f(0, 0, SH_BOT + C.sh_t)}"{tilt}>
            <inertial pos="{f(0, C.sh_L/2, 0)}" mass="{BELT_PROXY_MASS}" diaginertia="{f(inertia, inertia, inertia)}"/>
            <joint name="belt_{side_name}" type="slide" axis="0 1 0" range="{f(0, C.slice_d)}"/>
            {tiles}
          </body>"""


def sliding_skid(name):
    dx = C.sh_w / SKID_NX
    dy = (SKID_END - SKID_START) / SKID_NY
    return "\n".join(
        f'<geom name="skid_{name}_{i}_{j}" type="sphere" size="0.006" '
        f'pos="{f(-C.sh_w / 2 + (i + 0.5) * dx, SKID_START + (j + 0.5) * dy, SH_BOT + 0.006)}" '
        f'mass="0" rgba="{DARK}" contype="4" conaffinity="0" priority="1" '
        'friction="0.10 0.005 0.0001" solref="0.025 1" solimp="0.90 0.95 0.004"/>'
        for i in range(SKID_NX)
        for j in range(SKID_NY)
    )


def side(s, driven_belt=False, rounded_nose=False, floor_skid=False):
    """Cart + four-bar + shovel + suction mechanism for one side (s = +1 right / +X, -1 left)."""
    n = "R" if s > 0 else "L"
    far = s * (C.sh_w / 2)                       # far side = away from the machine centreline
    cart_rng = f(-C.stow_x, 0.75) if s > 0 else f(-0.75, C.stow_x)
    arm_rng = f(-math.pi / 2 - 0.1, 0.1) if s > 0 else f(-0.1, math.pi / 2 + 0.1)
    pad_n = -1 if s > 0 else 1                   # pad face normal along the arm frame x
    y_tip = C.sh_L
    shovel_mass = C.m_sh - 2
    shovel_contact = ROBOT
    top = f'<geom type="box" size="{f(C.sh_w/2 - 0.01, y_tip/2 - 0.01, 0.001)}" pos="{f(0, y_tip/2, SH_BOT + C.sh_t + 0.001)}" mass="0" rgba="{BELT}" {NO_CONTACT}/>'
    nose = f"""<geom name="nose_{n}" type="box" size="{f(C.sh_w/2, NOSE_HALF, NOSE_T)}" pos="{f(0, *NOSE_POS)}" euler="{f(-NOSE_A, 0, 0)}"
                mass="0.2" rgba="{ALU}" friction="{C.mu_belt} 0.005 0.0001" {ROBOT}/>"""
    if driven_belt or rounded_nose:
        shovel_mass -= BELT_PROXY_MASS
        shovel_contact = NO_CONTACT
        top = moving_belt(rounded_nose, n)
    if rounded_nose:
        # The cylinder stands in for the belt on the curved portion. Its surface
        # speed matches the sloped top run via the joint constraint in robot_xml.
        nose = f"""
          <body name="nose_roller_{n}" pos="{f(0, NOSE_CENTER_Y, SH_BOT + NOSE_RADIUS)}">
            <joint name="nose_roller_{n}" type="hinge" axis="1 0 0"/>
            <geom name="nose_{n}" type="cylinder" size="{f(NOSE_RADIUS)}"
                  fromto="{f(-C.sh_w/2, 0, 0, C.sh_w/2, 0, 0)}"
                  mass="0.2" rgba="{BELT}" friction="{C.mu_belt} 0.005 0.0001" {ROBOT}/>
          </body>"""
    if floor_skid:
        nose += "\n" + sliding_skid(n)
    return f"""
    <body name="cart_{n}" pos="{f(s * C.stow_x, 0, 0)}">
      <joint name="cart_{n}" type="slide" axis="1 0 0" range="{cart_rng}" damping="200"/>
      <geom type="box" size="{f(C.sc_w/2, C.sc_d/2, C.bm_h/2 + 0.02)}" pos="{f(0, YC - C.sc_d/2, C.bm_h/2)}" mass="{C.m_sc}" rgba="{BLUE}" {ROBOT}/>
      <body name="link_{n}" pos="{f(0, YC, Z_U)}">
        <joint name="link_{n}" type="hinge" axis="1 0 0" range="{f(-math.pi/2, 0)}" damping="5"/>
        <geom type="capsule" fromto="{f(0, 0, 0, 0, DY, DY)}" size="0.008" mass="0.3" rgba="{ORANGE}" {ROBOT}/>
        <body name="drop_{n}" pos="{f(0, DY, DY)}">
          <joint name="drop_{n}" type="hinge" axis="1 0 0" damping="1"/>
          <geom type="box" size="{f(0.04, 0.01, C.drp_hp/2 + 0.012)}" pos="{f(0, 0, -C.drp_hp/2)}" mass="{C.m_drp - 0.6}" rgba="{DARK}" {ROBOT}/>
          <geom name="shovel_{n}" type="box" size="{f(C.sh_w/2, y_tip/2, C.sh_t/2)}" pos="{f(0, y_tip/2, SH_BOT + C.sh_t/2)}" mass="{shovel_mass}" rgba="{ALU}" friction="{C.mu_belt} 0.005 0.0001" {shovel_contact}/>
          {top}
          {nose}
          <body name="puller_{n}" pos="{f(far, y_tip - 0.05, SH_BOT + C.sh_t)}">
            <joint name="puller_{n}" type="slide" axis="0 1 0" range="{f(-C.pul_L, 0.10)}" damping="50"/>
            <geom type="box" size="{f(0.02, 0.04, 0.02)}" pos="{f(0, 0, 0.02)}" mass="1" rgba="{BLUE}" {ROBOT}/>
            <body name="arm_{n}" pos="{f(s * C.arm_off, 0, C.pad_z)}">
              <joint name="arm_{n}" type="hinge" axis="0 0 1" range="{arm_rng}" damping="5" armature="0.5"/>   <!-- worm-gear motor reflected inertia -->
              <geom type="capsule" fromto="{f(0, 0, 0, 0, -ARM, 0)}" size="0.015" mass="0.5" rgba="{DARK}" {ROBOT}/>
              <body name="pad_{n}" pos="{f(0, -ARM, 0)}">
                <joint name="pad_{n}" type="ball" damping="0.5"/>
                <geom name="padface_{n}" type="box" size="{f(C.pad_d/2, C.pad_w/2, C.pad_h/2)}" pos="{f(pad_n * C.pad_d/2, 0, 0)}" mass="0.5"
                      rgba=".75 .2 .15 1" friction="{C.mu_ring} 0.005 0.0001" margin="0.005" gap="0.005" {ROBOT}/>   <!-- suction acts across a few mm -->
              </body>
            </body>
          </body>
        </body>
      </body>
      <body name="linklo_{n}" pos="{f(0, YC, Z_L)}">
        <joint name="linklo_{n}" type="hinge" axis="1 0 0" damping="1"/>
        <geom type="capsule" fromto="{f(0, 0, 0, 0, DY, DY)}" size="0.008" mass="0.3" rgba="{ORANGE}" {ROBOT}/>
      </body>
    </body>"""


def fold(s):
    n = "R" if s > 0 else "L"
    return f"""
    <body name="fold_{n}" pos="{f(s * C.bm_L/2, C.bm_y0 + C.bm_d/2, C.bm_h)}">
      <joint name="fold_{n}" type="hinge" axis="{f(0, -s, 0)}" range="0 1.5708" damping="20"/>
      <geom type="box" size="{f(C.fold_L/2, C.bm_d/2, C.bm_h/2)}" pos="{f(s * C.fold_L/2, 0, -C.bm_h/2)}" mass="2" rgba="{BLUE}" {ROBOT}/>
    </body>"""


def hold_geoms():
    hb, ht, H, ch = C.hold_b / 2, C.hold_t / 2, C.hold_h, 0.438
    y0, y1 = -1.5, 3.5
    ly, cy = (y1 - y0) / 2, (y0 + y1) / 2
    d = ch * math.sqrt(2)
    wall = 'rgba=".75 .78 .82 0.25" contype="1" conaffinity="1" group="3"'   # group 3 is hidden in the GIF renders
    g = [f'<geom type="box" size="{f(0.01, ly, (H - ch)/2)}" pos="{f(s * (ht + 0.01), cy, (H + ch)/2)}" {wall}/>' for s in (-1, 1)]
    g += [f'<geom type="box" size="{f(d/2, ly, 0.01)}" pos="{f(s * (hb + ch/2 + 0.007), cy, ch/2 - 0.007)}" euler="{f(0, -s * math.pi/4, 0)}" {wall}/>' for s in (-1, 1)]
    return "\n    ".join(g)


def bag_body(name, x, y, z, size=(0.45, 0.70, 0.33), m=None, rgba=".85 .64 .25 1"):
    w, l, h = size
    m = m or C.bag_m_max
    return f"""
    <body name="{name}" pos="{f(x, y, z + h/2)}"><freejoint/>
      <geom type="box" size="{f(w/2, l/2, h/2)}" mass="{m}" rgba="{rgba}" friction="0.05 0.005 0.0001" contype="1" conaffinity="3"/>   <!-- MuJoCo takes the larger of two friction values: keep the bag low so floor (mu_bag), belt (mu_belt) and pad ring (mu_ring) govern -->
    </body>"""


def robot_xml(bags="", base_y=0.0, zb=None, cam="", *, driven_belt=False, rounded_nose=False, both_belts=False,
              floor_skids=False):
    zb = C.zb_rcv if zb is None else zb
    base_mass = C.m_trk + C.m_drv + C.m_bat + C.m_frame + C.m_dk + C.m_lift + C.m_misc
    tracks = "".join(
        f'<geom type="box" size="{f(C.trk_w/2, (C.trk_y1 - C.trk_y0)/2, C.trk_h/2)}" pos="{f(xc, (C.trk_y0 + C.trk_y1)/2, C.trk_h/2)}" rgba="{DARK}" mass="{base_mass/6:.3f}" {ROBOT}/>'
        for xc in (-C.trk_xc, 0, C.trk_xc))
    cols = "".join(
        f'<geom type="box" size="{f(C.col_b/2, C.col_d/2, (C.col_top - C.trk_h)/2)}" pos="{f(s * C.col_x, C.col_y1 - C.col_d/2, (C.trk_h + C.col_top)/2)}" rgba="{BLUE}" mass="4" {ROBOT}/>'
        f'<geom type="capsule" fromto="{f(s * C.col_x, C.brace_y, C.trk_h, s * C.col_x, C.col_y1 - C.col_d, 0.8 * C.col_top)}" size="0.02" rgba="{BLUE}" mass="2" {ROBOT}/>'
        for s in (-1, 1))
    deck = f'<geom type="box" size="{f(C.dk_w/2, (C.bm_y0 - 0.02 - C.dk_y0)/2, 0.02)}" pos="{f(0, (C.bm_y0 - 0.02 + C.dk_y0)/2, 0.19)}" rgba="{BELT}" mass="{C.m_dk}" {ROBOT}/>'
    boxes = "".join(
        f'<geom type="box" size="{f(0.15, 0.12, 0.07)}" pos="{f(s * C.trk_xc, y, C.trk_h + 0.07)}" rgba=".5 .52 .55 1" mass="{m/2:.2f}" {ROBOT}/>'
        for s in (-1, 1) for y, m in ((C.y_bat, C.m_bat), (C.y_lift, C.m_lift)))
    carriages = "".join(
        f'<geom type="box" size="{f(0.045, C.car_d/2, 0.16)}" pos="{f(s * C.col_x, C.col_y1 + C.car_d/2, 0.15)}" rgba="{DARK}" mass="{C.m_car/2}" {ROBOT}/>'
        for s in (-1, 1))
    # Numerical servo gains for the translating plate. The real belt/drive is not sized here.
    belt_actuator = ""
    nose_coupling = ""
    for n in (("R", "L") if both_belts else ("R",)):
        if driven_belt or rounded_nose:
            belt_actuator += f'\n    <position name="belt_{n}" joint="belt_{n}" kp="20000" kv="250" ctrlrange="{f(0, C.slice_d)}"/>'
        if driven_belt:
            belt_actuator += f'\n    <position name="level_{n}" joint="drop_{n}" kp="16000" kv="180"/>'
        if rounded_nose:
            nose_coupling += f'\n    <joint joint1="nose_roller_{n}" joint2="belt_{n}" polycoef="{f(0, -1 / NOSE_RADIUS, 0, 0, 0)}" solref="0.002 1"/>'
        if floor_skids:
            nose_coupling += f'\n    <joint joint1="drop_{n}" joint2="link_{n}" polycoef="0 -1 0 0 0" solref="0.003 1"/>'
    return f"""<mujoco model="B2 dual-shuttle lizard">
  <compiler angle="radian" autolimits="true"/>
  <option timestep="0.001" integrator="implicitfast" cone="elliptic" impratio="10" gravity="0 0 -{G}"/>
  <size memory="100M"/>
  <visual><global offwidth="960" offheight="540"/><quality shadowsize="2048"/></visual>
  <asset>
    <texture type="skybox" builtin="gradient" rgb1=".93 .95 .98" rgb2=".62 .68 .76" width="256" height="256"/>
    <texture name="grid" type="2d" builtin="checker" rgb1=".86 .87 .89" rgb2=".80 .81 .83" width="300" height="300"/>
    <material name="grid" texture="grid" texrepeat="8 8" reflectance="0.05"/>
  </asset>
  <default><geom solref="0.005 1" solimp="0.95 0.99 0.001"/></default>
  <worldbody>
    <light pos="1 -2 3" dir="-0.3 0.6 -1" diffuse=".9 .9 .9"/>
    <light pos="-2 1 3" dir="0.5 -0.2 -1" diffuse=".4 .4 .4"/>
    <geom name="floor" type="plane" size="4 4 .1" material="grid" friction="{C.mu_bag} 0.005 0.0001" contype="1" conaffinity="{5 if floor_skids else 1}"/>
    {hold_geoms()}
    {cam}
    <body name="base" pos="{f(0, base_y, 0)}">
      <joint name="base_y" type="slide" axis="0 1 0" range="-1.5 1.5" damping="2000"/>
      {tracks}{cols}{deck}{boxes}
      <body name="lift" pos="{f(0, 0, zb)}">
        <joint name="lift" type="slide" axis="0 0 1" range="{f(-zb + 0.005, 0.95 - zb)}" damping="500"/>
        <geom type="box" size="{f(C.bm_L/2, C.bm_d/2, C.bm_h/2)}" pos="{f(0, C.bm_y0 + C.bm_d/2, C.bm_h/2)}" rgba="{BLUE}" mass="{C.m_bm - 4}" {ROBOT}/>
        {carriages}
        {fold(1)}{fold(-1)}
        {side(1, driven_belt, rounded_nose, floor_skids)}{side(-1, both_belts and driven_belt, both_belts and rounded_nose, floor_skids and both_belts)}
      </body>
    </body>
    {bags}
  </worldbody>
  <equality>
    <connect body1="drop_R" body2="linklo_R" anchor="{f(0, 0, -C.drp_hp)}" solref="0.002 1"/>
    <connect body1="drop_L" body2="linklo_L" anchor="{f(0, 0, -C.drp_hp)}" solref="0.002 1"/>{nose_coupling}
  </equality>
  <actuator>
    <position name="base_y" joint="base_y" kp="60000" ctrlrange="-1.5 1.5"/>{belt_actuator}
    <position name="lift" joint="lift" kp="40000" ctrlrange="{f(-zb + 0.005, 0.95 - zb)}"/>
    <position name="fold_R" joint="fold_R" kp="2000" ctrlrange="0 1.5708"/>
    <position name="fold_L" joint="fold_L" kp="2000" ctrlrange="0 1.5708"/>
    <position name="cart_R" joint="cart_R" kp="8000" ctrlrange="{f(-C.stow_x, 0.75)}"/>
    <position name="cart_L" joint="cart_L" kp="8000" ctrlrange="{f(-0.75, C.stow_x)}"/>
    <position name="link_R" joint="link_R" kp="3000" ctrlrange="{f(-math.pi/2, 0)}"/>
    <position name="link_L" joint="link_L" kp="3000" ctrlrange="{f(-math.pi/2, 0)}"/>
    <position name="puller_R" joint="puller_R" kp="4000" ctrlrange="{f(-C.pul_L, 0.10)}" forcerange="-600 600"/>
    <position name="puller_L" joint="puller_L" kp="4000" ctrlrange="{f(-C.pul_L, 0.10)}" forcerange="-600 600"/>
    <!-- arm: stiff servo stands in for the indexing lock pin (J16), which carries the drag torque -->
    <position name="arm_R" joint="arm_R" kp="20000" kv="200" ctrlrange="{f(-math.pi/2 - 0.1, 0.1)}"/>
    <position name="arm_L" joint="arm_L" kp="20000" kv="200" ctrlrange="{f(-0.1, math.pi/2 + 0.1)}"/>
    <adhesion name="suck_R" body="pad_R" ctrlrange="0 1" gain="{F_SUCK:.1f}"/>
    <adhesion name="suck_L" body="pad_L" ctrlrange="0 1" gain="{F_SUCK:.1f}"/>
  </actuator>
</mujoco>
"""


if __name__ == "__main__":
    out = ROOT / "sim" / "b2.xml"
    out.write_text(robot_xml(bags=bag_body("bag1", 0, -0.2, 0.21)), encoding="utf-8")
    import mujoco
    m = mujoco.MjModel.from_xml_path(str(out))
    print(f"{out.name}: {m.nbody} bodies, {m.njnt} joints, {m.nu} actuators, total mass {sum(m.body_mass):.0f} kg, suction {F_SUCK:.0f} N")
