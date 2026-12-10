# Full-hold unloading: suck – drag – catch from a hand-stacked pile

The hold is first loaded by `full_hold.py` (spread rule) with a random placement error of ±30 mm / ±3.0° per bag, then unloaded slice by slice from the door side, top layer first, one bag per shovel per pair. The pad pull is a stiff spring towards the trolley path saturated at 297 N; a demand above that limit for more than 150 ms (or a face lagging the trolley by more than 100 mm) tears the pad off (fallback: track-style insertion, +2 chassis strokes). Only the active shovel and its nose are solid while it pulls.

Steady-state design rate for irregular unloading (`check_b2.py`): 12.7 bags/min.

| Seed | Bags | Caught by suction | Fallbacks | Peak pull, all / caught (N) | Neighbours moved > 50 mm | Time (s) | Rate (bags/min) |
|---|---|---|---|---|---|---|---|
| 1 | 40 | 20 | 7 × not on the shovel; 7 × pad tore off; 6 × tilted bag | 297 / 297 | 5 | 256 | 9.4 |
| 2 | 41 | 17 | 12 × not on the shovel; 8 × pad tore off; 4 × tilted bag | 297 / 297 | 11 | 277 | 8.9 |
| 3 | 41 | 18 | 5 × not on the shovel; 10 × pad tore off; 8 × tilted bag | 297 / 297 | 14 | 263 | 9.3 |

Per bag (seed 1):

| Order | Bag | Slice | Layer | Type | Shovel | Skid on a protruding bag | Peak pull (N) | Neighbours moved | Result |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 36 | 4 | 3 | XL hard | L |  | 297 | 0 | ok |
| 2 | 37 | 4 | 3 | small soft | R | yes | 297 | 0 | pad tore off: fallback |
| 3 | 38 | 4 | 3 | long bag | L |  | 0 | 0 | tilted bag: fallback |
| 4 | 39 | 4 | 3 | medium hard | R | yes | 297 | 0 | ok |
| 5 | 33 | 4 | 2 | XL hard | L | yes | 297 | 0 | pad tore off: fallback |
| 6 | 34 | 4 | 2 | medium hard | R |  | 297 | 0 | ok |
| 7 | 35 | 4 | 2 | large soft | R |  | 297 | 0 | ok |
| 8 | 30 | 4 | 1 | long bag | L |  | 297 | 1 | ok |
| 9 | 31 | 4 | 1 | small soft | R |  | 297 | 0 | ok |
| 10 | 32 | 4 | 1 | large soft | L |  | 297 | 0 | ok |
| 11 | 26 | 3 | 3 | small soft | L | yes | 297 | 0 | not on the shovel: fallback |
| 12 | 27 | 3 | 3 | small soft | R | yes | 297 | 1 | not on the shovel: fallback |
| 13 | 28 | 3 | 3 | small soft | L |  | 297 | 1 | ok |
| 14 | 29 | 3 | 3 | XL hard | R |  | 297 | 1 | ok |
| 15 | 22 | 3 | 2 | medium hard | L |  | 0 | 0 | tilted bag: fallback |
| 16 | 23 | 3 | 2 | long bag | R |  | 0 | 0 | tilted bag: fallback |
| 17 | 24 | 3 | 2 | small soft | L | yes | 297 | 0 | ok |
| 18 | 25 | 3 | 2 | large hard | R | yes | 297 | 0 | not on the shovel: fallback |
| 19 | 19 | 3 | 1 | large soft | L |  | 297 | 0 | pad tore off: fallback |
| 20 | 20 | 3 | 1 | large hard | R |  | 297 | 0 | ok |
| 21 | 21 | 3 | 1 | XL hard | R |  | 297 | 0 | pad tore off: fallback |
| 22 | 15 | 2 | 3 | large soft | L | yes | 297 | 0 | not on the shovel: fallback |
| 23 | 16 | 2 | 3 | long bag | R |  | 0 | 0 | tilted bag: fallback |
| 24 | 17 | 2 | 3 | small soft | L | yes | 297 | 1 | not on the shovel: fallback |
| 25 | 18 | 2 | 3 | XL hard | R |  | 0 | 0 | tilted bag: fallback |
| 26 | 12 | 2 | 2 | large soft | L | yes | 297 | 0 | ok |
| 27 | 13 | 2 | 2 | small soft | R |  | 0 | 0 | tilted bag: fallback |
| 28 | 14 | 2 | 2 | large soft | R |  | 297 | 0 | ok |
| 29 | 9 | 2 | 1 | large soft | L |  | 297 | 0 | pad tore off: fallback |
| 30 | 10 | 2 | 1 | medium hard | R |  | 297 | 0 | ok |
| 31 | 11 | 2 | 1 | small soft | R |  | 297 | 0 | ok |
| 32 | 6 | 1 | 3 | large soft | L |  | 297 | 0 | ok |
| 33 | 7 | 1 | 3 | large soft | R |  | 297 | 0 | ok |
| 34 | 8 | 1 | 3 | XL hard | L |  | 297 | 0 | ok |
| 35 | 3 | 1 | 2 | large hard | L | yes | 297 | 0 | pad tore off: fallback |
| 36 | 4 | 1 | 2 | small soft | R | yes | 297 | 0 | ok |
| 37 | 5 | 1 | 2 | large soft | R |  | 297 | 0 | ok |
| 38 | 0 | 1 | 1 | medium hard | L |  | 297 | 0 | pad tore off: fallback |
| 39 | 1 | 1 | 1 | long bag | R |  | 297 | 0 | not on the shovel: fallback |
| 40 | 2 | 1 | 1 | small soft | R |  | 297 | 0 | not on the shovel: fallback |

Simplifications: kinematic robot (only the pulling shovel collides); the pad is a saturated spring on the bag's front face, not the full arm / ball-joint chain of `suck_drag.py`; rigid boxes; fallbacks are charged time but not simulated.
