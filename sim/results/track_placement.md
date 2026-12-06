# Track-style placement in MuJoCo

One 32 kg rigid box (0.425 × 0.7 × 0.33 m) starts on the lowered right shovel. The chassis moves 0.80 m forward and back, on a trajectory with a 1.00 m/s peak speed and 1.5 m/s² acceleration.

Pass means upright and supported only by the floor at the end, with the bag centre within 20 mm of the planned position in the horizontal plane. Errors are relative to that position. Retreat drift is the maximum distance from the bag's position at the start of retreat. Sync error is the peak world-Y error of the moving top run during retreat.

| Floor μ | Belt μ | Before retreat (mm) | Final X (mm) | Final Y (mm) | Final error (mm) | Retreat drift (mm) | Sync error (mm) | Lands upright | Pass |
|---|---|---|---|---|---|---|---|---|---|
| 0.30 | 0.20 | 9.9 | +0.0 | +13.2 | 13.2 | 8.4 | 4.6 | yes | yes |
| 0.30 | 0.40 | 0.7 | +0.0 | +4.3 | 4.3 | 8.4 | 4.6 | yes | yes |
| 0.30 | 0.60 | 0.7 | +0.0 | +4.2 | 4.2 | 8.4 | 4.6 | yes | yes |
| 0.60 | 0.20 | 9.9 | +0.0 | +6.0 | 6.0 | 6.5 | 4.6 | yes | yes |
| 0.60 | 0.40 | 0.7 | +0.0 | -3.6 | 3.6 | 6.2 | 4.6 | yes | yes |
| 0.60 | 0.60 | 0.7 | +0.0 | -3.6 | 3.6 | 6.2 | 4.6 | yes | yes |
| 0.90 | 0.20 | 9.9 | +0.0 | +3.5 | 3.5 | 6.8 | 4.6 | yes | yes |
| 0.90 | 0.40 | 0.7 | +0.0 | -6.0 | 6.0 | 7.0 | 4.6 | yes | yes |
| 0.90 | 0.60 | 0.7 | +0.0 | -6.0 | 6.0 | 7.0 | 4.6 | yes | yes |

The nominal comparison uses the design friction values.

| Release model | Final error (mm) | Lands upright on floor |
|---|---|---|
| Driven top run, ideal release edge | 3.6 | yes |
| Locked top run, ideal release edge | 798.3 | no |
| Driven top run, fixed unload ramp at belt μ | 693.6 | no |

The moving top run is one sliding plate with 10 mm contact strips that stop supporting the bag as they pass the nose. This represents an ideal belt release edge. The fixed unload ramp sensitivity case shows how much a sliding nose surface can drag the bag back. Stiff servos hold the lowered shovel pose, the parked suction hardware is excluded from contact, and the chassis runs on a slide joint. The test covers a single rigid bag on the first layer with clear space ahead.

## Rounded nose sensitivity

The upper run slopes from the same root height to an effective 15 mm outer diameter at the nose, including the wrapped belt. A joint constraint matches the curved surface speed to the translating strips. This model uses one full-width contact surface and a rigid bag.

| Floor μ | Belt μ | Ideal final error (mm) | Rounded before retreat (mm) | Rounded final error (mm) | Rounded lands upright | Rounded pass |
|---|---|---|---|---|---|---|
| 0.30 | 0.20 | 13.2 | 65.3 | 60.7 | yes | no |
| 0.30 | 0.40 | 4.3 | 3.1 | 2.4 | yes | yes |
| 0.30 | 0.60 | 4.2 | 4.4 | 1.2 | yes | yes |
| 0.60 | 0.20 | 6.0 | 64.1 | 58.2 | yes | no |
| 0.60 | 0.40 | 3.6 | 3.2 | 3.8 | yes | yes |
| 0.60 | 0.60 | 3.6 | 4.4 | 2.6 | yes | yes |
| 0.90 | 0.20 | 3.5 | 65.0 | 57.9 | yes | no |
| 0.90 | 0.40 | 6.0 | 3.2 | 4.7 | yes | yes |
| 0.90 | 0.60 | 6.0 | 4.3 | 3.6 | yes | yes |
