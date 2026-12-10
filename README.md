# Dual-Shuttle Lizard — an in-hold baggage robot for narrow-body aircraft

**A 195 kg tracked robot that loads and unloads loose baggage inside an A321neo lower hold, at ≥ 12 bags/min, under a 1.2 m ceiling and a 600 kg/m² floor limit.**

Conceptual design for the SUTD ROAR Lab Hackathon 2026. Two belt shovels share one lifting beam: while one receives a bag at the centreline, the other places one at the wall. Every number below comes from a single parameter table that also drives the verification script, the drawings and the Onshape CAD.

> Concept-level design: no hardware was built and nothing here is affiliated with Airbus or the organisers. Third-party reference material (hackathon guidelines, Airbus *Aircraft Characteristics*, LD3 data) is not redistributed; links are in [`facts.md`](facts.md).

<p align="center">
  <img src="submission/source/img/image1.png" width="620" alt="CAD render of the Dual-Shuttle Lizard: tracked chassis, gantry with lifting beam, two belt shovels and a fixed feed deck">
  <br><em>Onshape model: tracked chassis, gantry and lifting beam, two shuttle carts with belt shovels, fixed feed deck at the back.</em>
</p>

## Highlights

| What | Result |
|---|---|
| **Throughput** | Loading **13.9 bags/min**, unloading an irregular stack **12.7 bags/min** (target ≥ 12) |
| **Mass** | **316 kg → 195 kg**; lead ballast **110 kg → 0** compared with the team's first concept |
| **Floor load** | Worst case **592 kg/m²** against a 600 kg/m² limit, across all checked load cases |
| **Fits the hold** | Working height ≤ 1.10 m; turns in the door zone with about 1 cm to spare |
| **Unloading messy stacks** | "Suck – drag – catch": a suction pad pulls each bag onto the shovel, so the shovel never wedges into the pile |
| **Single source of truth** | One parameter table → 102 automated checks (0 failures), drawings, GIFs and FeatureScript CAD for 12 rigid bodies |

**Contents:** [How it works](#how-it-works) · [Design journey](#design-journey) · [How the project is built](#how-the-project-is-built) · [Simulation](#simulation-mujoco) · [What the design taught me](#what-the-design-taught-me) · [Repository layout](#repository-layout) · [Running it](#running-it)

---

## How it works

| Loading, layer by layer | Shovel-root parallel four-bar | Unloading: suck – drag – catch |
|:---:|:---:|:---:|
| ![Front view: two shuttles placing bags in pairs, layer by layer](docs/gifs/front_loading.gif) | ![Side view: parallel four-bar lowering the shovel while it stays level](docs/gifs/fourbar.gif) | ![Top view: suction pad drags a bag onto the shovel](docs/gifs/suck_drag.gif) |
| <sub>Two shuttles place bags in pairs. The beam rises one layer at a time; its end segments fold out above layer 1.</sub> | <sub>The shovel drops to the floor for layer 1 and sits flush with the beam for layers 2–3, staying level throughout.</sub> | <sub>A swing-arm suction pad grips the bag's front face and drags it onto the shovel; the belt then takes over.</sub> |

1. **Feed.** Bags arrive on the airport's flexible powered conveyor (FPC), cross a short detachable bridge and run up a fixed deck at the back of the machine.
2. **Receive.** The beam parks at a fixed receiving height; the shovel at the centreline catches the bag as it crosses the beam.
3. **Place ("track-style").** The chassis drives forward to the wall, then backs out while the shovel belt runs forward at the same speed, so the bag stays where it was put. The two shovels work as a pair, one chassis stroke per two bags.
4. **Unload.** Irregular stacks: suck – drag – catch. Neat stacks (fallback): the same track-style motion in reverse, with the shovel sliding under the bag.

<table>
  <tr>
    <td align="center"><img src="submission/source/img/image3.png" width="260" alt="Model next to an operator for scale"><br><sub>With an operator for scale</sub></td>
    <td align="center"><img src="submission/source/img/image4.png" width="260" alt="Front view of the gantry and both shovels"><br><sub>Front view</sub></td>
    <td align="center"><img src="submission/source/img/image6.png" width="260" alt="Close-up of shovels and suction pads"><br><sub>Shovels and suction pads</sub></td>
  </tr>
</table>

## Design journey

The design went through one scrapped concept and four versions of the final one in about five days. Each step was triggered by a failed check or a structural review round ([`design/B2_结构评审.md`](design/B2_结构评审.md), decisions D1–D26 in [`facts.md`](facts.md)).

| Version | Change | Outcome |
|---|---|---|
| v0 | First team concept: two 900 mm trays, 5 DOF each, on an L-frame → beam → rail → carriage → column chain | 316 kg with 110 kg lead, peak 576 kg/m², 10 interlock rules, weak cantilevers. **Scrapped** |
| B2 v1 | Gantry with a lifting beam and belt shovels; "track-style" placement | Concept selected from three candidates |
| B2 v2 | Shovels work in pairs; two-lane feed ramp with a diverter | Loading rate meets the target |
| B2 v3 | Unloading switched to suck – drag – catch; passive compliant ball joint replaces a powered wrist | Irregular stacks handled without wedging into them |
| B2 v4 | Single fixed deck, parallel four-bar at the shovel root, detachable bridge, no lead | **195 kg**, 102 checks, 0 failures |
| CAD | Interface fixes found while modelling: roller guidance on the beam, taller beam, manual shovel fold, bag return path over the shovel root | Model and parameter table back in agreement |

## How the project is built

```mermaid
flowchart LR
  F["facts.md<br/>constraints · sources · decisions"] --> T["design/B2_骨架.md<br/>parameter table"]
  T --> C["check_b2.py<br/>102 checks"]
  C -->|results written back| T
  T --> D["draw_*.py<br/>drawings"]
  T --> G["make_gifs.py<br/>README GIFs"]
  T --> S["fs_tool.py sync"] --> FS["FeatureScript<br/>12 rigid bodies"] --> O["Onshape CAD"]
```

- **One number, one place.** Every design number lives in the parameter table. Changing it re-runs geometry, cycle-time, floor-pressure and joint-load checks, and updates the drawings, GIFs and CAD constants.
- **CAD as code.** The model is written in Onshape FeatureScript, one Part Studio per rigid body (12 bodies, 16 joints). A shared template supplies standard parts (linear guides, wheels, motors, sprockets, lugs, pins) and prints a self-check report.
- **Automated CAD checks.** `cad/fs_tool.py` compares each part's bounding box with a skeleton baseline (details may be added, parts may not grow or move) and checks that the two mate connectors of every joint coincide across files.

<details>
<summary>What the 102 checks cover</summary>

| Group | Examples |
|---|---|
| Geometry | Reach to the wall on every layer, no collision with the hold walls, height under the ceiling and door, door-zone turning radius for every part |
| Cycle time | Loading, fallback unloading and suck – drag – catch unloading, with acceleration and settling times |
| Floor pressure | Load cases: shovels at the outermost position, asymmetric pairs, braking forward and backward, empty and stowed |
| Strength | Beam bending and torsion, column buckling, guide and pin loads, lift chain, suction pull force, swing-arm bending |
| Joint loads | A load table for every joint J01–J18 with the chosen component and its safety factor |

Results live at the end of [`design/B2_骨架.md`](design/B2_骨架.md) (CHECK block).
</details>

<p align="center">
  <img src="design/B2_三视图.png" width="620" alt="Parametric three-view drawing generated from the parameter table">
  <br><em>Three-view drawing generated from the parameter table (<code>design/draw_b2.py</code>).</em>
</p>

## Simulation (MuJoCo)

The robot is rebuilt in MuJoCo straight from the parameter table ([`sim/`](sim/README.md)): 20 bodies, 19 joints, the shovel-root four-bar as a closed loop, suction as an adhesion actuator.

<p align="center">
  <img src="docs/gifs/sim_suck_drag.gif" width="560" alt="MuJoCo simulation: the swing arm turns in, the suction pad grips the bag and the trolley drags it onto the shovel">
  <br><em>Suck – drag – catch in MuJoCo: arm turns in, pad grips, trolley drags the 32 kg bag 0.48 m onto the shovel, arm parks.</em>
</p>

<p align="center">
  <img src="docs/gifs/sim_loading_cycle_placement.gif" width="560" alt="MuJoCo simulation of the two shovels sliding along the floor, advancing with two bags, and leaving both bags on the floor as the chassis retreats">
  <br><em>Paired first-layer placement in MuJoCo. Both shovels touch down, advance with the bags, leave them behind during retreat, and lift clear.</em>
</p>

| Test | Result |
|---|---|
| **Floor pressure, analytic vs contact** | Within **0.4 %** on all 9 load cases (worst case 592 → 590 kg/m²) |
| **Track-style placement** ([results](sim/results/track_placement.md)) | On layer 1 with an ideal belt release edge, driving the belt cuts nominal landing error from **798 → 3.6 mm**. All 9 friction cases stay within **13.2 mm**. The fixed nose-ramp approximation fails to release the bag |
| **Suction drag, nominal** (floor μ 0.6, 32 kg) | Succeeds, no pad slip; peak pull **287 N vs 297 N** suction. The analytic margin ×1.6 shrinks to about ×1.03 once the bag edge has to climb the shovel nose |
| **Suction drag, sweep** | 32 kg bags fail at floor μ ≥ 0.8; 20 kg bags succeed up to μ 1.0 |
| **Design rule confirmed** | With a soft servo on the swing arm the pad tears off; the indexing lock pin (J16) has to carry the ≈ 83 N·m drag torque |

### Full-hold loading

<p align="center">
  <img src="docs/gifs/sim_full_hold.gif" width="560" alt="MuJoCo simulation of the whole forward hold: bags enter through the door on the conveyor, turn, and are stacked slice by slice from the deep end">
  <br><em>Continuous feed through the door (FPC, 90° turn, bridge, deck) and slice-by-slice stacking from the deep end; every bag settles under MuJoCo physics in the LD3-45 liner (<code>cad/HOLD.stl</code>). <a href="sim/results/full_hold.mp4">MP4</a></em>
</p>

[`sim/full_hold.py`](sim/full_hold.py) loads every slice the machine can reach (4 slices, 3.2 m of the 8.15 m forward hold) with randomly mixed bags of the six types, three seeds per stacking rule ([results](sim/results/full_hold.md)):

| Stacking rule | Bags | Volume fill | Rate incl. slice changes | Bags tilted > 20° |
|---|---|---|---|---|
| As planned: every layer packed to the hold width | 44 | 50–51 % | 12.7–13.1 bags/min | **15–21** |
| Support-aware: upper rows ≤ 0.2 m wider than the row below | 30–37 | 35–43 % | 11.7–12.3 bags/min | 0 |
| **Spread**: support-aware, outer bags pushed to the walls | **40–41** | **47 %** | 11.7–12.4 bags/min | **0–2** |

- The slot plan behind the 13.9 bags/min design rate does not stand up on its own: second-layer outer bags overhang the sloped liner, lean over at 45°, and the third layer topples on them.
- Spreading every row to the walls keeps 93 % of the bags for almost no tipping, but the whole-hold average drops to **about 12 bags/min**, right at the requirement, because odd-sized rows need single-bag trips and every slice costs a chassis move.
- Bags are rigid boxes here, so the tipping is pessimistic; real soft bags settle into the corner wedge. The robot is kinematic in this run; the placement mechanics and cycle pressures are covered by the tests above.

### Full-hold unloading

<p align="center">
  <img src="docs/gifs/sim_full_hold_unload.gif" width="560" alt="MuJoCo simulation of unloading the whole forward hold: the robot pulls bags from the stacked pile slice by slice from the door side and sends them out along the conveyor">
  <br><em>The pile left by the loading run (spread rule, ±30 mm / ±3° placement error per bag) is emptied slice by slice from the door side, top layer first: suck, drag onto the shovel, catch, hand over to the deck. <a href="sim/results/full_hold_unload.mp4">MP4</a></em>
</p>

[`sim/full_hold_unload.py`](sim/full_hold_unload.py) drags each bag with a pad modelled as a stiff spring saturated at the 297 N suction limit. A demand above the limit for more than 150 ms tears the pad off, and the bag falls back to track-style insertion, charged as two extra chassis strokes. Three seeds per drag time ([0.8 s](sim/results/full_hold_unload.md), [1.2 s](sim/results/full_hold_unload_tdrag1.2.md)):

| Drag time | Bags | Caught by suction | Pad tore off | Not on the shovel | Bag tilted, skipped | Rate |
|---|---|---|---|---|---|---|
| 0.8 s (design) | 40–41 | **10–15** | 16–22 | 4–5 | 3–9 | 8.9–9.4 bags/min |
| 1.2 s | 40–41 | **17–20** | 7–10 | 5–12 | 4–8 | 8.9–9.4 bags/min |

- At the design drag time, suction alone catches only about a third of the bags. A 32 kg bag needs about 188 N against floor friction plus about 130 N to accelerate it over 0.8 s, which exceeds the 297 N the pad can hold.
- A slower drag halves the tear-offs, but the saved fallbacks only pay for the extra drag time, so the rate stays about the same. More bags then slide off the shovel or nudge their neighbours.
- The whole-hold unloading rate is **about 9 bags/min** against the 12.7 bags/min steady-state design rate. Suction is a weak point for heavy bags: a stronger pad, or pulling heavy bags with the track instead, is the next design question.
- Simplifications: kinematic robot (only the pulling shovel collides); the pad is a saturated spring on the bag face, not the full arm chain of `suck_drag.py`; rigid boxes; fallbacks are charged time but not simulated, so the rate is optimistic.

---

## What the design taught me

- **Short, closed load paths beat clever kinematics.** The first concept failed on a long chain of cantilevers, not on any single part. B2 keeps every load path to a few members and makes actuators work in tension.
- **The floor limit is the real constraint.** The worst case sits at 592 of 600 kg/m², about 1 % margin, and it depends on a rule: the waiting shovel must rest its bag on the floor while the other receives. Without that rule the peak reaches about 690 kg/m².
- **Not all of the hold is reachable.** The FPC's 90° turn and the backing space for one stroke leave roughly half of the forward hold length usable. This is a layout limit, not a strength one, and it is stated in the report.
- **Friction is an assumption.** Tipping a bag out of a sloped corner relies on a rubber ring with μ = 0.8. At μ = 0.6 the hardest 25° wall case fails, so the fallback is to call an operator.
- **Simulation shrinks margins that look comfortable on paper.** The suction drag has ×1.6 margin in the hand calculation and about ×1.03 in MuJoCo, because the bag has to climb the shovel nose. It is the next thing to fix: a lower nose angle, a stronger pad or a powered nose roller.
- **A whole hold is harder than one cycle.** Every single-pair check passes, yet stacking 44 mixed bags shows that the planned slot positions tip at the sloped walls, and the realistic whole-hold rate is about 12 bags/min, not 13.9. Unloading the same pile drops to about 9 bags/min, because suction cannot hold heavy bags at the design drag speed. Stacking rules and fallbacks belong in the design, not only in the controller.
- **Modelling catches what tables miss.** Building the CAD exposed rail orientations that could not hold a cart and a step that stopped bags returning over the shovel root. Both went back into the parameter table and the checks.

## Repository layout

```
facts.md                 constraints, aircraft & baggage data, references, decision log (Chinese)
design/
  B2_骨架.md             parameter table + CHECK results          ← single source of truth
  B2_运动副.md           every joint: structure, material, load path
  B2_结构评审.md         structural review rounds 1–15
  check_b2.py            automated verification (writes the CHECK block)
  draw_*.py, *.png       drawings generated from the table
cad/
  01_…/ … 08_…/          FeatureScript per rigid body + skeleton baselines
  _template.fs           palette, helpers, standard parts, self-check report
  fs_tool.py             keys / sync / upgrade / check / list / pairs
sim/                     MuJoCo model, floor-pressure, placement and suction tests
submission/source/       report and slides (HTML) + figure scripts
docs/
  gifs/, anim/           README GIFs and their generator
  explainers/            explanatory diagrams and the animation storyboard
CLAUDE.md, AGENTS.md     working rules given to the AI assistants
```

Design documents are written in Chinese; this README, the report and the slides are in English.

## Running it

Python 3.10+; the drawings and GIFs need `matplotlib`, `numpy` and `pillow`.

```bash
python -I design/check_b2.py          # re-run all checks, rewrite the CHECK block
python -I design/draw_b2.py           # regenerate the three-view drawing
python -I docs/anim/make_gifs.py      # regenerate the README GIFs
python -I cad/fs_tool.py list         # list CAD files and whether they have a baseline
python -I cad/fs_tool.py pairs        # check that joint connectors line up across bodies
```

Simulation (conda env with `mujoco`, see [`sim/README.md`](sim/README.md)):

```bash
python sim/floor_pressure.py           # analytic vs MuJoCo floor pressure
python sim/suck_drag.py                # suction drag test + GIF
python -I sim/track_placement.py       # first-layer placement sweep + GIF
python -m mujoco.viewer --mjcf sim/b2.xml
```

To see the model, paste a `cad/**/FS_*.fs` file into an Onshape Feature Studio, then add its feature to a Part Studio.

**Status and next steps**

- [x] Concept selection, parameter table and automated checks
- [x] FeatureScript CAD for all 12 rigid bodies
- [x] Report, slides, animation storyboard
- [x] MuJoCo model built from the rigid-body and joint tables (`sim/`)
- [x] Floor-pressure cross-check and suction-drag sweep in MuJoCo
- [x] First-layer loading with a driven top run in MuJoCo
- [ ] Corner-bag tip-out, chassis on real tracks

## How I worked

- Design first, then optimise against the constraints; no number checking during brainstorming.
- One parameter table and one decision log, so a change never has to be copied by hand.
- AI-assisted: Claude Code and Codex drafted documents, verification scripts and FeatureScript; design decisions, reviews and the final calls were mine. The rules the assistants worked under are kept in `CLAUDE.md`.

## License

Code and documents: [MIT](LICENSE).

## Credits

Problem statement and judging criteria: SUTD ROAR Lab Hackathon 2026. Industry precedents for vacuum baggage handling are cited in [`facts.md`](facts.md).

Built by [Babean](https://github.com/babean-cloud).
