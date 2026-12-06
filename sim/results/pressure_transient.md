# Transient track pressure and receiving interlock

The free chassis uses the same track cells, masses and floor stiffness as the static cross-check. The waiting shovel and its bag are a vertically guided mass with one normal floor contact at their combined centre in plan. On contact the actuator transitions to the support share used in the analytic model. There is a short seating search of up to the design lip gap after nominal lowering. A hard-stop comparison limits travel to the nominal stroke and omits the seating search. Its shimmed variant lowers the contact proxy by 1 mm. The selected dimension is a simulation input. The required CAD setting depends on the assembly gap. Floor unevenness, pad stiffness and the four-bar arc are outside this model.

The centre bag enters as a linearly increasing vertical load at its final centre over one receiving belt stroke. This omits transfer impact and relative bag motion. The interlock model uses a near-bottom position, a speed of at most 10 mm/s and a floor reaction of at least 63% of the waiting shovel-plus-bag weight, held for 0.3 s. It stops further loading on loss of those conditions. The support-loss test retracts the waiting shovel halfway through load transfer. The load already transferred remains on the centre shovel. The thresholds are simulation settings.

A separate lift guard rejects calls to raise the waiting shovel while receiving and while the machine still relies on its support. A request is rejected immediately and is not queued. The tests request lift halfway through feeding and again after feeding and the settle interval, with both bags still in the receiving pose. A fault comparison bypasses the lift guard after feeding. A subsequent pose and its release permission are outside these tests.

The third-layer test moves one loaded cart inwards by 120 mm while the other stays outboard. The smooth motion is limited to 2.5 m/s² in the design-speed run and 0.4 m/s² in the sensitivity run.

The peak above 600 kg/m² and its cumulative duration refer to the existing track-cell area convention. The rolling mean shows the scale of short peaks. [O4] does not define a transient averaging convention.

| Scenario | Time step (ms) | Raw peak (kg/m²) | Peak over 20 ms (kg/m²) | Total above limit (ms) | Final mean (kg/m²) | First admit (s) | Final support | Incoming load | Lift rejects | Lift start (s) |
|---|---|---|---|---|---|---|---|---|---|---|
| Receiving, normal support | 1 | 577.8 | 577.4 | 0.0 | 382.3 | 0.828 | 70% | 100% | 0 | — |
| Receiving, suspended with guard | 1 | 417.7 | 417.7 | 0.0 | 417.7 | blocked | 0% | 0% | 0 | — |
| Receiving, suspended with guard bypassed | 1 | 686.8 | 686.8 | 2657.0 | 686.8 | 0.000 | 0% | 100% | 0 | — |
| Receiving, support lost mid-transfer | 1 | 742.3 | 741.8 | 196.0 | 533.8 | 0.828 | 0% | 50% | 0 | 1.062 |
| Receiving, hard stop at nominal stroke | 1 | 577.8 | 577.4 | 0.0 | 417.7 | blocked | 0% | 0% | 0 | — |
| Receiving, lift requests interlocked | 1 | 577.8 | 577.4 | 0.0 | 382.3 | 0.828 | 70% | 100% | 2 | — |
| Receiving, forced lift after transfer | 1 | 966.6 | 965.8 | 1218.0 | 686.8 | 0.828 | 0% | 100% | 0 | 1.594 |
| Receiving, hard stop with 1 mm skid extension | 1 | 577.8 | 577.4 | 0.0 | 382.3 | 0.760 | 70% | 100% | 0 | — |
| Third layer, asymmetric lateral shift | 1 | 638.3 | 638.1 | 309.0 | 590.5 | — | — | — | — | — |
| Third layer, slower lateral shift | 1 | 596.9 | 596.9 | 0.0 | 590.5 | — | — | — | — | — |
| Receiving, normal support | 0.5 | 578.0 | 577.6 | 0.0 | 382.3 | 0.823 | 70% | 100% | 0 | — |
| Receiving, suspended with guard | 0.5 | 417.7 | 417.7 | 0.0 | 417.7 | blocked | 0% | 0% | 0 | — |
| Receiving, suspended with guard bypassed | 0.5 | 686.8 | 686.8 | 2656.5 | 686.8 | 0.000 | 0% | 100% | 0 | — |
| Receiving, support lost mid-transfer | 0.5 | 741.8 | 741.3 | 195.5 | 533.3 | 0.823 | 0% | 50% | 0 | 1.056 |
| Receiving, hard stop at nominal stroke | 0.5 | 578.0 | 577.6 | 0.0 | 417.7 | blocked | 0% | 0% | 0 | — |
| Receiving, lift requests interlocked | 0.5 | 578.0 | 577.6 | 0.0 | 382.3 | 0.823 | 70% | 100% | 2 | — |
| Receiving, forced lift after transfer | 0.5 | 967.0 | 966.2 | 1223.0 | 686.8 | 0.823 | 0% | 100% | 0 | 1.589 |
| Receiving, hard stop with 1 mm skid extension | 0.5 | 578.0 | 577.6 | 0.0 | 382.3 | 0.760 | 70% | 100% | 0 | — |
| Third layer, asymmetric lateral shift | 0.5 | 638.3 | 638.2 | 309.5 | 590.5 | — | — | — | — | — |
| Third layer, slower lateral shift | 0.5 | 596.9 | 596.9 | 0.0 | 590.5 | — | — | — | — | — |
