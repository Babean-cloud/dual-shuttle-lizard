# MuJoCo simulation

Every number comes from the design model: `design_link.py` imports `design/check_b2.py` as a module, so the simulation uses the same parameter table, derived values and load cases as the analytic checks.

| File | What it does |
|---|---|
| `b2_model.py` | Builds the robot (MJCF) from the parameters → `b2.xml`. Bodies and joints follow the rigid-body table in `design/B2_骨架.md` §2.1; the shovel-root parallel four-bar is a real closed loop (equality constraint); suction is a MuJoCo adhesion actuator with the same pull as `check_b2.py` |
| `floor_pressure.py` | Cross-checks the analytic track pressure: same masses and load cases, MuJoCo contact on a 6 × 40 cell footprint per track |
| `suck_drag.py` | Dynamic test of suck – drag – catch, with a sweep over floor friction and bag mass |
| `render.py` | Offscreen stills and GIFs |
| `results/` | Tables and plots written by the scripts |

## Results

**Floor pressure** ([`results/floor_pressure.md`](results/floor_pressure.md)): MuJoCo matches the analytic model within 0.4 % on all 9 load cases (worst case 590 vs 592 kg/m²; the "rule broken" case 687 vs 690 kg/m², over the limit in both). Both treat the chassis as rigid and the floor as uniformly elastic, so this confirms the analytic solver (including partial lift-off), not those two assumptions.

**Suck – drag – catch** ([`results/suck_drag.md`](results/suck_drag.md)):

- Nominal case (floor μ 0.6, 32 kg): the bag is dragged 0.48 m onto the shovel with no pad slip. The peak trolley force is 287 N against 297 N of suction, a far thinner margin than the analytic ×1.6 (188 N needed). The extra load comes from the bag edge climbing the shovel nose and from acceleration, which the analytic check ignores.
- The pad lets go at floor μ ≥ 0.8 with a 32 kg bag. 20 kg bags succeed up to μ 1.0.
- Modelling found a design rule the hard way: with only a soft servo on the swing arm, the arm swung away under the pull and the pad tore off. The drag torque (≈ 83 N·m) must be carried by the indexing lock pin (J16), exactly as `design/B2_运动副.md` specifies; the model now represents the locked pin with a stiff servo.
- "Peak pull" is the trolley actuator force, which also accelerates the trolley and arm; short spikes slightly above 297 N during the edge climb did not detach the pad.

Simplifications: geometry is boxes and capsules; the shovel belt is not driven (after release a real belt carries the bag further back); the Ø12 nose roller and thin lip are a short ramp; bags are rigid boxes (a real bag deforms over the nose, so the rigid edge is pessimistic); the chassis drive is a slide joint (floor contact is studied separately in `floor_pressure.py`); the robot model is 182 kg against 195 kg in the table (small parts and cables are left out).

## Running it

Use a conda environment with `mujoco` (tested with 4.0), `numpy`, `matplotlib` and `pillow`. Activate it first: on Windows the environment's DLL folders must be on `PATH`, otherwise matplotlib crashes.

```bash
conda activate robot-sim
python sim/b2_model.py                     # build sim/b2.xml
python -m mujoco.viewer --mjcf sim/b2.xml  # drag the joints with the actuator sliders
python sim/floor_pressure.py               # analytic vs MuJoCo floor pressure
python sim/suck_drag.py                    # suction drag test + docs/gifs/sim_suck_drag.gif
```

## Next

- [ ] Loading: drive the shovel belt (moving top plate) and test track-style placement against the chassis stroke.
- [ ] Corner bags: the four-step tip-out against sloped walls (25°–60°), where the analytic check relies on μ = 0.8.
- [ ] Chassis on its tracks instead of a slide joint, to get dynamic floor pressure during braking.
