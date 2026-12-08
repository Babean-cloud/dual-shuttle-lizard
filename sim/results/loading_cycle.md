# First-layer two-bag loading baseline

**Motion** — Returned to receiving with the opposite shovel at centre. Simulated elapsed time 15.52 s.
**Pressure screen** — Within limit in recorded stages.

The selected trial uses 0.7 m/s² chassis acceleration, a 20% skid load-share command, and a 0.1 skid-floor friction coefficient. The model measures 169 N total skid support just before starting the chassis. The numerical skid contact time is 45 ms.

B receives first, moves aside and takes support from the floor. A then receives at centre, moves to the opposite side and lowers while B remains supported. The candidate releases B by gradually taking up its weight, followed by a short lift. Both bags are then placed together and the empty shovels go back to a mirrored receiving pose.

The schedule joins reduced models at matched commanded poses. The first handoff is a linear load ramp. The second handoff and B's release use the track-contact model. Other moves use the design footprint and prescribed motion with inertial load transfer. During placement the rounded-nose contact model provides bag and skid forces and moments for the footprint estimate. The model holds the chassis on a longitudinal slide. It represents each existing bottom plate with a 4 × 5 array of compliant contact samples. The skid pressure divides each cell's simulated normal force by its share of the plate area. Pad stiffness, friction and contact area are trial assumptions, and the footprint estimates omit chassis rocking. Both bags are initialized on their belts at the placement handoff. Upstream conveyor timing, physical loading impact, parked suction hardware clearances, and layers two and three are outside this run.

| Stage | Time (s) | Track peak (kg/m²) | Skid peak (kg/m²) | Time above limit (ms) | Pressure method |
|---|---|---|---|---|---|
| Receive first bag on B | 0.77 | 363.5 | — | 0 | Load and inertia estimate |
| Move B aside and bring A to centre | 1.37 | 432.9 | — | 0 | Load and inertia estimate |
| Seat B and receive second bag on A | 1.76 | 577.8 | — | 0 | MuJoCo track contacts |
| Move A outward while B supports | 1.09 | 411.7 | — | 0 | Load and inertia estimate |
| Lower A to first-layer clearance | 0.85 | 521.2 | — | 0 | Load and inertia estimate |
| Transfer support and lift B just clear | 1.30 | 577.3 | — | 0 | MuJoCo track contacts |
| Set both shovels to the working pose | 0.50 | 574.1 | — | 0 | Load and inertia estimate |
| Seat both sliding skids | 0.90 | 561.7 | 127.8 | 0 | MuJoCo contacts + footprint estimate |
| Advance with both bags | 2.44 | 500.0 | 514.9 | 0 | MuJoCo contacts + footprint estimate |
| Retreat and lay both bags | 2.44 | 558.2 | 571.5 | 0 | MuJoCo contacts + footprint estimate |
| Lift empty skids clear | 0.70 | 195.7 | 47.4 | 0 | MuJoCo contacts + footprint estimate |
| Return empty shovels to receiving | 1.39 | 218.6 | — | 0 | Load and inertia estimate |

Placement criterion: upright on floor within 20 mm.

| Shovel | X error (mm) | Y error (mm) | Upright on floor |
|---|---|---|---|
| A (right) | +0.0 | -2.1 | yes |
| B (left) | +0.0 | -2.1 | yes |

### Placement limits

Each trial starts with two loaded shovels. Pass requires both pressure peaks at or below the project limit, both bags upright within the placement tolerance, and established support and clear lift-off when the skids are used. The grid is a discrete sweep of simulated conditions.

| Trial | Accel. (m/s²) | Target share | Floor / belt / skid μ | Contact time / step (ms) | Track peak (kg/m²) | Skid peak (kg/m²) | Worst error (mm) | Pass |
|---|---|---|---|---|---|---|---|---|
| Selected, finer step | 0.7 | 20% | 0.6 / 0.4 / 0.1 | 45 / 0.5 | 561.7 | 571.5 | 2.1 | yes |
| Selected, nominal step | 0.7 | 20% | 0.6 / 0.4 / 0.1 | 45 / 1 | 583.0 | 542.5 | 1.9 | yes |
| Support 25% | 0.7 | 25% | 0.6 / 0.4 / 0.1 | 45 / 1 | 561.7 | 693.2 | 2.0 | no |
| Floating at design acceleration | 1.5 | 0% | 0.6 / 0.4 / 0.1 | 45 / 1 | 695.8 | 0.0 | 3.0 | no |
| Low support | 0.7 | 10% | 0.6 / 0.4 / 0.1 | 45 / 1 | 684.0 | 460.0 | 1.9 | no |
| High support | 0.7 | 40% | 0.6 / 0.4 / 0.1 | 45 / 1 | 561.7 | 889.5 | 1.8 | no |
| Design acceleration | 1.5 | 20% | 0.6 / 0.4 / 0.1 | 45 / 1 | 619.4 | 648.3 | 1.5 | no |
| Low floor and belt grip | 0.7 | 20% | 0.3 / 0.2 / 0.1 | 45 / 1 | 561.1 | 866.0 | 1.5 | no |
| High floor, low belt grip | 0.7 | 20% | 0.9 / 0.2 / 0.1 | 45 / 1 | 561.1 | 866.0 | 1.9 | no |
| Low floor, high belt grip | 0.7 | 20% | 0.3 / 0.6 / 0.1 | 45 / 1 | 562.4 | 656.8 | 1.2 | no |
| High floor and belt grip | 0.7 | 20% | 0.9 / 0.6 / 0.1 | 45 / 1 | 562.4 | 656.8 | 1.8 | no |
| High skid drag | 0.7 | 20% | 0.6 / 0.4 / 0.2 | 45 / 1 | 588.1 | 829.2 | 2.0 | no |
| Stiffer contact | 0.7 | 20% | 0.6 / 0.4 / 0.1 | 25 / 1 | 578.3 | 839.4 | 2.0 | no |
