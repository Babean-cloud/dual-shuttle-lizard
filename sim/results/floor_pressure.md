# Floor-pressure cross-check: analytic (check_b2) vs MuJoCo contact

Same mass lists and load cases as `design/check_b2.py`; track footprint split into the same 6 × 40 cells per track.
Analytic = rigid plate, linear pressure, no tension. MuJoCo = free rigid body on a compliant floor contact, averaged over the last 0.5 s of a 3 s settle.

| Case | Mass (kg) | Analytic peak (kg/m²) | MuJoCo peak (kg/m²) | Difference | Contact area (analytic / MuJoCo) | Limit |
|---|---|---|---|---|---|---|
| 横移 / 升降：两铲带包悬空在第3层两侧最外；甲板和 FPC 上的包都不计 | 259 | 564 | 563 | -0.2 % | 52 % / 55 % | 600 |
| 成对不对称：一铲第3层最外，对侧铲往里偏 pair_tol，都带包悬空 | 259 | 592 | 590 | -0.3 % | 53 % / 55 % | 600 |
| 单件：一铲带包在第3层最外，另一铲空着在等待位 | 227 | 453 | 452 | -0.4 % | 75 % / 77 % | 600 |
| 中线接件：一铲在中线上位刚接满，另一铲带包在等待位、降到下位贴地 | 229 | 383 | 382 | -0.2 % | 77 % / 79 % | 600 |
| 中线接件（规则失效）：等待位的铲带包悬空 | 259 | 690 | 687 ⚠ | -0.4 % | 52 % / 54 % | 600 |
| 往复中：第3层，铲贴着下层滑动；底盘前进制动 | 199 | 249 | 249 | -0.0 % | 95 % / 95 % | 600 |
| 往复中：第1层，铲（下位）贴地滑动；底盘前进制动 | 199 | 232 | 231 | -0.1 % | 100 % / 100 % | 600 |
| 往复中：后退制动（重心后移） | 199 | 185 | 184 | -0.1 % | 100 % / 100 % | 600 |
| 空车收拢 | 195 | 195 | 195 | -0.1 % | 100 % / 100 % | 600 |

Cases are named as in the CHECK block of `design/B2_骨架.md` (Chinese). The "rule broken" case is information only: it shows what happens if the waiting shovel does not rest its bag on the floor.
