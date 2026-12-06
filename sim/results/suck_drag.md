# Suck – drag – catch in MuJoCo

Suction pull (adhesion actuator) = vac_p × pad area × vac_eff = **297 N** (same as `check_b2.py`).
Trolley stroke 0.45 m in 2 s. Belt friction 0.4, pad ring friction 0.8. Bag 0.45×0.7×0.33 m.

| Floor μ | Bag mass (kg) | Peak pull (N) | Mean pull (N) | Bag moved (m) | Pad slip on bag (mm) | Bag ends on the shovel |
|---|---|---|---|---|---|---|
| 0.4 | 20 | 300 | 84 | 0.536 | 1 | yes |
| 0.6 | 20 | 315 | 100 | 0.517 | 1 | yes |
| 0.8 | 20 | 285 | 108 | 0.507 | 0 | yes |
| 1.0 | 20 | 259 | 119 | 0.499 | 0 | yes |
| 0.4 | 32 | 221 | 110 | 0.490 | 1 | yes |
| 0.6 | 32 | 287 | 137 | 0.484 | 1 | yes |
| 0.8 | 32 | 329 | 86 | 0.078 | 450 | no |
| 1.0 | 32 | 336 | 49 | 0.000 | 527 | no |

Analytic check in `check_b2.py`: pull needed = μ_bag × g × 32 kg = 188 N against 297 N available (×1.58).
Simplifications: belt not driven, nose roller modelled as a short ramp, rigid box bag, only the bag being pulled (no neighbours pressing on it).

## Rounded nose sensitivity

The two 32 kg cases use the same bag start position and pull sequence. The rounded nose follows the sloped upper run, and the belt is held stationary during the pull as in the fixed-ramp comparison.

| Floor μ | Fixed ramp peak (N) | Rounded peak (N) | Fixed ramp pad slip (mm) | Rounded pad slip (mm) | Fixed ramp up | Rounded up |
|---|---|---|---|---|---|---|
| 0.6 | 287 | 288 | 1 | 0 | yes | yes |
| 0.8 | 329 | 329 | 450 | 490 | no | no |
