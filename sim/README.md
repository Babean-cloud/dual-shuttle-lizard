# MuJoCo simulation

Design values come from `design_link.py`, which imports `design/check_b2.py` as a module. The simulation and the analytic checks share the parameter table, derived values and load cases.

| File | What it does |
|---|---|
| `b2_model.py` | Builds the robot (MJCF) from the parameters → `b2.xml`. Bodies and joints follow the rigid-body table in `design/B2_骨架.md` §2.1; the shovel-root parallel four-bar is a real closed loop (equality constraint); suction is a MuJoCo adhesion actuator with the same pull as `check_b2.py` |
| `floor_pressure.py` | Cross-checks the analytic track pressure: same masses and load cases, MuJoCo contact on a 6 × 40 cell footprint per track |
| `pressure_transient.py` | Tests the centre receiving interlock and track-pressure peaks during third-layer lateral motion |
| `loading_cycle.py` | Runs the first-layer two-bag loading baseline, including staged release of the waiting shovel and paired placement |
| `suck_drag.py` | Dynamic test of suck – drag – catch, with a sweep over floor friction and bag mass |
| `track_placement.py` | First-layer loading with a driven shovel top run, with a floor/belt friction sweep and a fixed-ramp comparison |
| `full_hold.py` | Whole forward hold: continuous feed through the door (FPC, turn, bridge, deck), kinematic robot on the `check_b2` cycle timeline, slice-by-slice stacking from the deep end, physics settling in the LD3-45 liner (`cad/HOLD.stl`); compares three stacking rules over three seeds |
| `full_hold_unload.py` | Whole-hold unloading of the pile left by `full_hold.py`: slice by slice from the door side, suction drag with a pad saturated at 297 N (tear-off → track fallback), catch and hand-over; compares 0.8 s and 1.2 s drag over three seeds |
| `render.py` | Offscreen stills and GIFs |
| `results/` | Tables and plots written by the scripts |

## Results

**Floor pressure** ([`results/floor_pressure.md`](results/floor_pressure.md)): MuJoCo matches the analytic model within 0.4 % on all 9 load cases (worst case 590 vs 592 kg/m²; the "rule broken" case 687 vs 690 kg/m², over the limit in both). Both treat the chassis as rigid and the floor as uniformly elastic, so this confirms the analytic solver (including partial lift-off), not those two assumptions.

**Two-bag loading baseline** ([results](results/loading_cycle.md) · [pressure trace](results/loading_cycle.png) · [MuJoCo placement GIF](../docs/gifs/sim_loading_cycle_placement.gif))

- The first-layer cycle keeps the waiting shovel supported while the centre shovel moves outward. The waiting shovel then unloads its floor support gradually and lifts clear. The moving placement test seats both skids before advancing, lays the two bags, and lifts the empty skids before resetting the shovels.
- The floating comparison reaches **696 kg/m²** on the tracks. At **0.7 m/s²** chassis acceleration and a **20%** skid load-share command, the full simulated cycle takes **15.52 s**, with peaks of **578 kg/m²** on the tracks and **572 kg/m²** on the sliding skids. The two bags land upright within **2.1 mm**. The placement stage also passes at the coarser time step.
- At **10%** support the tracks exceed the limit. At **25%** support a skid cell exceeds it. The extreme friction and stiffer-contact trials can also overload individual skid cells. Contact stiffness and load distribution remain simulation assumptions.

**Transient pressure and receiving interlock** ([results](results/pressure_transient.md) · [plot](results/pressure_transient.png))

- The model uses the measured Onshape clearance from [D27](../facts.md) and allows **6 mm** of effective extra travel after the nominal stop. The interlock admits the bag after **0.99 s** once floor support is sustained. With zero extra travel, the floor reaction is zero and receiving stays blocked.
- The guard blocks a suspended waiting shovel. Bypassing it results in **687 kg/m²**. Retracting the waiting shovel halfway through receiving stops further feeding but reaches **749 kg/m²** with the load already transferred. The receiving sequence needs to retain waiting-shovel support throughout the transfer.
- The lift guard rejects requests both during transfer and after transfer while both loaded shovels remain in the receiving pose. The incoming bag still transfers fully and the peak stays at **578 kg/m²**. Bypassing the guard after transfer raises the peak to **976 kg/m²** in the simulated retraction.
- Third-layer lateral motion reaches **638 kg/m²** before settling near **590 kg/m²**. The **0.4 m/s²** sensitivity run reaches **597 kg/m²**, with about **3 kg/m²** left to the project limit. This value is specific to the simulated trajectory and contact.

**Track-style placement** ([results](results/track_placement.md) · [plot](results/track_placement.png) · [GIF](../docs/gifs/sim_track_placement.gif))

- The chassis advances 0.80 m with a 32 kg bag, then backs out while the top run moves forward. With an ideal belt release edge, the nominal final error drops from **798 mm with the belt locked → 3.6 mm with it driven**. All 9 floor/belt friction combinations land upright, with **3.5–13.2 mm** final error against a 20 mm test threshold.
- Keeping the fixed unload ramp at nominal belt friction gives **694 mm** final error and the bag fails to land on the floor. With a sloped upper run and a rotating circular nose, the nominal error is **3.8 mm**. All 9 rounded-nose cases land upright, and 6 meet the 20 mm threshold. At belt μ = 0.20, the bag moves forward relative to the shovel mainly during approach braking and lands **57.9–60.7 mm** from its target. The worst case still misses by **59.4 mm** when the contact strips and time step are approximately halved.
- A temporary test at **1.0 m/s²** instead of 1.5 m/s² puts all three μ = 0.20 belt cases within **11.8 mm**, at both resolutions. Applying that acceleration to both strokes adds about **0.64 s** to the chassis round trip. The design acceleration remains 1.5 m/s².
- The test covers one rigid bag on the first layer, with clear space ahead. Stiff servos hold the shovel pose and the parked suction hardware is excluded from contact. The nose and upper run contact span the width of the shovel, approximating the three separate belts.

**Full-hold loading** ([results](results/full_hold.md) · [MP4](results/full_hold.mp4) · [GIF](../docs/gifs/sim_full_hold.gif))

- 4 slices (3.2 m) are reachable before the door zone. Bags of the six types arrive in random order (three seeds) and each layer is packed from the widths that actually arrive.
- **As planned** (every layer to the hold width): 44 bags, 50–51 % volume fill, 12.7–13.1 bags/min, but 15–21 bags tilt > 20°: second-layer outer bags overhang the 45° liner and the third layer topples on them.
- **Support-aware** (upper rows ≤ 2 × 0.10 m wider than the row below, bag laid on the measured support): stable, but 30–37 bags and 11.7–12.3 bags/min.
- **Spread** (support-aware, outer bags against the walls): 40–41 bags, 47 % fill, 0–2 tilted, 11.7–12.4 bags/min. The whole-hold average is about 12 bags/min against the 13.9 steady-state design rate, because odd rows need single-bag trips and each slice costs a chassis move.
- Simplifications: kinematic, contact-free robot; bags released at the shovel; rigid boxes (more prone to tipping than soft bags); MuJoCo needs `body_contype` enabled as well as `geom_contype` when a body's contacts are switched on at run time.

**Full-hold unloading** ([0.8 s](results/full_hold_unload.md) · [1.2 s](results/full_hold_unload_tdrag1.2.md) · [MP4](results/full_hold_unload.mp4) · [GIF](../docs/gifs/sim_full_hold_unload.gif))

- The loaded pile (spread rule, ±30 mm / ±3° placement error) is unloaded from the door side, top layer first, one bag per shovel per pair.
- **0.8 s drag (design):** 10–15 of 40–41 bags caught by suction; 16–22 pad tear-offs; 8.9–9.4 bags/min.
- **1.2 s drag:** 17–20 caught; 7–10 tear-offs, but more bags slide off the shovel or disturb neighbours; rate unchanged at 8.9–9.4 bags/min, because the saved fallbacks pay for the slower drag.
- Heavy bags are the limit: 32 kg needs about 188 N of floor friction plus about 130 N of acceleration at 0.8 s, above the 297 N suction. Whole-hold unloading reaches about 9 bags/min against the 12.7 bags/min steady-state design rate.
- Simplifications: kinematic robot, only the pulling shovel collides; saturated-spring pad; rigid boxes; fallbacks charged as two chassis strokes, not simulated. Seeds run in parallel with `--seed N` and are merged with `--merge`; contact-free bags are refreshed on the frame clock even without video (otherwise outbound bags never leave and the run does not end).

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
python -I sim/loading_cycle.py             # one-pair loading baseline and pressure
python -I sim/full_hold.py                 # whole-hold loading, 3 rules x 3 seeds (+ GIF / MP4 for the spread rule)
python -I sim/full_hold_unload.py          # whole-hold unloading, 3 seeds at 0.8 s drag (+ GIF / MP4); --t-drag 1.2 for the slower drag
python -I sim/loading_cycle.py --gif       # paired skid seating, advance, lay-down and lift-off
python sim/suck_drag.py                    # suction drag test + docs/gifs/sim_suck_drag.gif
python -I sim/track_placement.py           # placement sweep + docs/gifs/sim_track_placement.gif
```

## Next

- [x] Loading: test first-layer track-style placement with a moving top plate.
- [ ] Corner bags: the four-step tip-out against sloped walls (25°–60°), where the analytic check relies on μ = 0.8.
- [ ] Chassis on its tracks instead of a slide joint, to get dynamic floor pressure during braking.
