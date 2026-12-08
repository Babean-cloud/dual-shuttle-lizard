# Full-hold loading: continuous feed, slice-by-slice stacking, physics settling

System-level run (`sim/full_hold.py`): bags of the six facts.md types arrive through the door on the FPC (90° turn, bridge, deck), the robot follows the cycle timeline of `check_b2.py` slice by slice from the deep end, and every bag is released at its placement and then settled by MuJoCo physics against the floor, the lower bags and the sloped LD3-45 liner (hold geometry: `cad/HOLD.stl`).

Stacked length: 3.20 m of 8.15 m — the slices the machine can reach before the door zone (`check_b2.py`). Steady-state design rate: 13.9 bags/min.

| Stacking rule | Seed | Bags (layer 1 / 2 / 3) | Time (s) | Rate incl. slice changes (bags/min) | Volume fill | Tilted > 20° | Moved > 50 mm | Worst move (mm) |
|---|---|---|---|---|---|---|---|---|
| plan | 1 | 44 (12 / 16 / 16) | 208 | 12.7 | 51% | 16 | 20 | 24348 |
| plan | 2 | 44 (12 / 16 / 16) | 202 | 13.1 | 50% | 15 | 18 | 1891 |
| plan | 3 | 44 (12 / 16 / 16) | 205 | 12.9 | 51% | 21 | 31 | 23691 |
| support | 1 | 30 (11 / 10 / 9) | 146 | 12.3 | 35% | 0 | 0 | 15 |
| support | 2 | 37 (12 / 12 / 13) | 190 | 11.7 | 43% | 0 | 0 | 12 |
| support | 3 | 34 (12 / 11 / 11) | 175 | 11.7 | 40% | 0 | 2 | 165 |
| spread | 1 | 40 (12 / 13 / 15) | 204 | 11.7 | 47% | 2 | 2 | 211 |
| spread | 2 | 41 (12 / 14 / 15) | 202 | 12.2 | 47% | 0 | 1 | 60 |
| spread | 3 | 41 (11 / 14 / 16) | 198 | 12.4 | 47% | 2 | 2 | 54 |

Rules:

- **plan**: as planned (every layer packed to the hold width).
- **support**: support-aware (upper rows ≤ 2 × 0.10 m wider than the row below; bag laid on the measured support).
- **spread**: spread (support-aware, and every row spread to its allowed width: outer bags against the walls / edges).

Per-bag tables (seed 1): [`full_hold_plan.md`](full_hold_plan.md), [`full_hold_support.md`](full_hold_support.md), [`full_hold_spread.md`](full_hold_spread.md).

Simplifications: the robot is kinematic and contact-free (clearances are in `check_b2.py`); bags are released at the shovel (the belt / nose placement is `track_placement.py`, the cycle pressures are `loading_cycle.py` and `pressure_transient.py`); bags are rigid boxes, which tip more readily than real soft bags; the hold section is the LD3-45 proxy liner.
