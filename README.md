# Dual-Shuttle Lizard

**An in-hold robotic baggage loader / unloader for narrow-body aircraft (A321neo).**
Conceptual design for the SUTD ROAR Lab Hackathon 2026.

![Dual-Shuttle Lizard CAD render](submission/source/img/image1.png)

| With an operator for scale | Front view | Shovels and suction pads |
|:---:|:---:|:---:|
| ![scale](submission/source/img/image3.png) | ![front](submission/source/img/image4.png) | ![pads](submission/source/img/image6.png) |

## The problem

Narrow-body lower holds are less than 1.2 m high, have an inverted-trapezoid cross-section and allow at most 600 kg/m² on the floor. Bags (20–32 kg, rigid cases, soft holdalls, long bags) are still stacked by agents kneeling inside the hold. Target: **≥ 12 bags/min** for both loading and unloading, without damaging bags or the aircraft.

## The concept

A 195 kg tracked machine that works at the face of the baggage wall inside the hold:

- Bags arrive on the airport's flexible powered conveyor (FPC) through a short detachable bridge, run up a fixed deck and cross a lifting beam.
- Two **belt shovels**, each on its own **shuttle cart** on the beam, alternate: one receives at the centreline while the other places a bag.
- A **parallel four-bar** at each shovel root gives an upper and a lower working position, so the beam never touches the floor and no lead ballast is needed.
- **Loading** — "track-style placement": the chassis drives forward, then backs out while the shovel belt runs forward at the same speed, leaving the bag in place.
- **Unloading irregular stacks** — "suck–drag–catch": a suction pad on a swing arm grips the front face of a bag and drags it onto the shovel; the shovel never has to wedge under the stack.

## How it works

| Loading, layer by layer | Shovel-root parallel four-bar | Unloading: suck – drag – catch |
|:---:|:---:|:---:|
| ![front](docs/gifs/front_loading.gif) | ![fourbar](docs/gifs/fourbar.gif) | ![suck-drag](docs/gifs/suck_drag.gif) |
| Two shuttles place bags in pairs; the beam rises one layer at a time and the end segments fold out above layer 1. | The shovel drops to the floor for layer 1 and rises flush with the beam for layers 2–3, staying level throughout. | A swing-arm suction pad grips the bag's front face and drags it onto the shovel; the belt then takes over. |

The GIFs are schematic and generated from the same parameter table as the CAD and the checks: `python -I docs/anim/make_gifs.py`.

## Key numbers (from the automated verification, 102 checks, 0 failures)

| Item | Value | Requirement |
|---|---|---|
| Loading rate | 13.9 bags/min | ≥ 12 |
| Unloading, irregular stack (suck–drag–catch) | 12.7 bags/min | ≥ 12 |
| Machine mass (without bags) | 195 kg | design target ≤ 200 |
| Worst-case floor pressure | 592 kg/m² | ≤ 600 |
| Working height | ≤ 1.10 m | < 1.2 |

All numbers are concept-level estimates from the parametric model; there was no physical testing.

## How the project is built

The design was developed as a **single-source parametric pipeline**:

```
facts.md                 constraints, sources, decision log (D1–D25)
design/B2_骨架.md        THE parameter table  ──►  design/check_b2.py  ──►  verification results (written back)
                                              ──►  design/draw_*.py    ──►  drawings
                                              ──►  cad/fs_tool.py sync ──►  Onshape FeatureScript constants
```

- **One source of truth.** Every design number lives in one table. The verification script, the drawings and the CAD all read it, so a change propagates everywhere and is re-checked automatically (geometry, cycle time, floor pressure, joint loads).
- **CAD as code.** The 3D model is written in Onshape **FeatureScript** (`cad/`), one Part Studio per rigid body (12 rigid bodies, 16 joints J01–J18 (J05, J06 retired)). A shared template provides standard parts (HIWIN-style linear guides, V-wheels, motors, sprockets, lugs, pins) and a self-check report.
- **Automated CAD checks.** `cad/fs_tool.py` checks each part's bounding box against a skeleton baseline (details may be added, but parts may not grow or move) and verifies that the two mate connectors of every joint coincide across files.

Parametric three-view drawing generated from the table (`design/draw_b2.py`):

![Three-view drawing](<design/B2_三视图.png>)

## Repository layout

| Path | Contents |
|---|---|
| `facts.md` | Official constraints, aircraft/baggage data, industry references, decision log |
| `design/` | Parameter table + verification results (`B2_骨架.md`), joint design (`B2_运动副.md`), design review rounds (`B2_结构评审.md`), scripts and drawings |
| `cad/` | FeatureScript source per rigid body (`01_…`–`08_…`), template, baselines, `fs_tool.py` |
| `submission/source/` | Report and slides (HTML) and the figure scripts |
| `docs/explainers/` | Explanatory diagrams and the animation storyboard |
| `docs/anim/`, `docs/gifs/` | GIF generator and the README animations |
| `CLAUDE.md`, `AGENTS.md` | Working rules given to the AI assistants (kept as a record of the workflow) |

Detailed design documents are written in **Chinese**; this README and the report are in English.

## Reproduce the checks

Python 3.10+ only, no extra packages:

```bash
python -I design/check_b2.py      # re-run all checks, rewrite the CHECK block in design/B2_骨架.md
python -I design/draw_b2.py       # regenerate the three-view drawing
python -I cad/fs_tool.py list     # list CAD files and their status
python -I cad/fs_tool.py pairs    # check that joint connectors line up across rigid bodies
```

To view the CAD: paste a `cad/**/FS_*.fs` file into an Onshape Feature Studio and add its feature to a Part Studio.

## Use of AI tools

The design work used AI assistants (Anthropic Claude, OpenAI Codex) for drafting documents, writing verification scripts and FeatureScript code. Design decisions, review and final judgement were made by the team; the decision log in `facts.md` records who proposed what.

## Next steps

- MuJoCo simulation of the kinematics, the suction drag and the floor-pressure cases (planned in `sim/`).

## Not included

Third-party reference material (official hackathon guidelines, Airbus *Aircraft Characteristics* manual, LD3 data sheets) is not redistributed; see the links in `facts.md`.

## License

[MIT](LICENSE)
