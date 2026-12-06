# MuJoCo simulation

Design values come from `design_link.py`, which imports `design/check_b2.py` as a module. The simulation and the analytic checks share the parameter table, derived values and load cases.

| File | What it does |
|---|---|
| `b2_model.py` | Builds the robot (MJCF) from the parameters → `b2.xml`. Bodies and joints follow the rigid-body table in `design/B2_骨架.md` §2.1; the shovel-root parallel four-bar is a real closed loop (equality constraint); suction is a MuJoCo adhesion actuator with the same pull as `check_b2.py` |
| `floor_pressure.py` | Cross-checks the analytic track pressure: same masses and load cases, MuJoCo contact on a 6 × 40 cell footprint per track |
| `pressure_transient.py` | Tests the centre receiving interlock and track-pressure peaks during third-layer lateral motion |
| `suck_drag.py` | Dynamic test of suck – drag – catch, with a sweep over floor friction and bag mass |
| `track_placement.py` | First-layer loading with a driven shovel top run, with a floor/belt friction sweep and a fixed-ramp comparison |
| `render.py` | Offscreen stills and GIFs |
| `results/` | Tables and plots written by the scripts |

## Results

**Floor pressure** ([`results/floor_pressure.md`](results/floor_pressure.md)): MuJoCo matches the analytic model within 0.4 % on all 9 load cases (worst case 590 vs 592 kg/m²; the "rule broken" case 687 vs 690 kg/m², over the limit in both). Both treat the chassis as rigid and the floor as uniformly elastic, so this confirms the analytic solver (including partial lift-off), not those two assumptions.

**Transient pressure and receiving interlock** ([results](results/pressure_transient.md) · [plot](results/pressure_transient.png))

- With the assumed seating travel and load sharing, the interlock admits the incoming bag after **0.82–0.83 s** and peak pressure stays at **578 kg/m²**. At the nominal hard stop with no extra seating travel, the floor reaction is zero and the interlock blocks receiving.
- The guard blocks a suspended waiting shovel. Bypassing it results in **687 kg/m²**. Retracting the waiting shovel halfway through receiving stops further feeding but reaches **742 kg/m²** with the load already transferred. The receiving sequence needs to retain waiting-shovel support throughout the transfer.
- The lift guard rejects requests both during transfer and after transfer while both loaded shovels remain in the receiving pose. The incoming bag still transfers fully and the peak stays at **578 kg/m²**. Bypassing the guard after transfer raises the peak to **967 kg/m²** in the simulated retraction.
- With a **1 mm** downward extension of the simulated skid, the hard-stop case shares the load with the floor and admits the incoming bag. Measure the waiting-pose gap in Onshape to select a CAD trial dimension.
- Third-layer lateral motion reaches **638 kg/m²** before settling near **590 kg/m²**. The **0.4 m/s²** sensitivity run reaches **597 kg/m²**, with about **3 kg/m²** left to the project limit. This value is specific to the simulated trajectory and contact.

**Track-style placement** ([results](results/track_placement.md) · [plot](results/track_placement.png) · [GIF](../docs/gifs/sim_track_placement.gif))

- The chassis advances 0.80 m with a 32 kg bag, then backs out while the top run moves forward. With an ideal belt release edge, the nominal final error drops from **798 mm with the belt locked → 3.6 mm with it driven**. All 9 floor/belt friction combinations land upright, with **3.5–13.2 mm** final error against a 20 mm test threshold.
- Keeping the fixed unload ramp at nominal belt friction gives **694 mm** final error and the bag fails to land on the floor. With a sloped upper run and a rotating circular nose, the nominal error is **3.8 mm**. All 9 rounded-nose cases land upright, and 6 meet the 20 mm threshold. At belt μ = 0.20, the bag moves forward relative to the shovel mainly during approach braking and lands **57.9–60.7 mm** from its target. The worst case still misses by **59.4 mm** when the contact strips and time step are approximately halved.
- A temporary test at **1.0 m/s²** instead of 1.5 m/s² puts all three μ = 0.20 belt cases within **11.8 mm**, at both resolutions. Applying that acceleration to both strokes adds about **0.64 s** to the chassis round trip. The design acceleration remains 1.5 m/s².
- The test covers one rigid bag on the first layer, with clear space ahead. Stiff servos hold the shovel pose and the parked suction hardware is excluded from contact. The nose and upper run contact span the width of the shovel, approximating the three separate belts.

**Suck – drag – catch** ([`results/suck_drag.md`](results/suck_drag.md)):

- Nominal case (floor μ 0.6, 32 kg): the bag is dragged 0.48 m onto the shovel with no pad slip. The peak trolley force is 287 N against 297 N of suction, a far thinner margin than the analytic ×1.6 (188 N needed). The extra load comes from the bag edge climbing the shovel nose and from acceleration, which the analytic check ignores.
- The pad lets go at floor μ ≥ 0.8 with a 32 kg bag. 20 kg bags succeed up to μ 1.0.
- Modelling found a design rule the hard way: with only a soft servo on the swing arm, the arm swung away under the pull and the pad tore off. The drag torque (≈ 83 N·m) must be carried by the indexing lock pin (J16), exactly as `design/B2_运动副.md` specifies; the model now represents the locked pin with a stiff servo.
- "Peak pull" is the trolley actuator force, which also accelerates the trolley and arm; short spikes slightly above 297 N during the edge climb did not detach the pad.

The suction-drag baseline uses boxes and capsules, a stationary belt and a short ramp for the Ø12 nose roller and thin lip. With the sloped upper run and rounded nose, the 32 kg case still succeeds at floor μ = 0.6 and fails at μ = 0.8. The failure outcome and peak pull persist at the finer resolution, while the measured slip changes. The bags are rigid boxes. The robot runs on a slide joint (floor contact is studied separately in `floor_pressure.py`) and weighs 182 kg against 195 kg in the table (small parts and cables are left out).

## Running it

Use a conda environment with `mujoco` (tested with 4.0), `numpy`, `matplotlib` and `pillow`. Activate it first: on Windows the environment's DLL folders must be on `PATH`, otherwise matplotlib crashes.

```bash
conda activate robot-sim
python sim/b2_model.py                     # build sim/b2.xml
python -m mujoco.viewer --mjcf sim/b2.xml  # drag the joints with the actuator sliders
python sim/floor_pressure.py               # analytic vs MuJoCo floor pressure
python -I sim/pressure_transient.py        # transient pressure and receiving interlock
python sim/suck_drag.py                    # suction drag test + docs/gifs/sim_suck_drag.gif
python -I sim/track_placement.py           # placement sweep + docs/gifs/sim_track_placement.gif
```

## Next

- [x] Loading: test first-layer track-style placement with a moving top plate.
- [ ] Corner bags: the four-step tip-out against sloped walls (25°–60°), where the analytic check relies on μ = 0.8.
- [ ] Chassis on its tracks instead of a slide joint, to get dynamic floor pressure during braking.
