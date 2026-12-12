# Submitted Proposal v0.6.1 → implemented evidence

Prepared 12 December 2026. This matrix distinguishes the completed prototype
from the broader research plan; no missing result is marked complete.

| Proposal component | Evidence / current status |
| --- | --- |
| Egocentric frames and interaction events | Optional Unity recorder and synchronized sessions; 162-frame/535-event main recording audited |
| Structured puzzle dependencies | `Research/puzzle_graph.json`, grounded in game code |
| Open VLM or frozen-feature fallback | Actual frozen MobileNetV3 and CLIP outputs; no generative Qwen run |
| Progress estimator | Discrete event-grounded memory; no calibrated per-step probabilities |
| No hint / levels 1–3 | Actual saved decisions, graph-node templates and generic policy control |
| Expert/companion settings | Timing settings implemented; main returned-data audit uses companion; no separate calibrated-mode benefit study |
| Vision-only and timer comparisons | Implemented and counted on the same main recording |
| Isolating rule conditioning | Matched-input generic hint-selection control; shared state extractor retained; not a full graph-removal/swapped-graph experiment |
| Human visual audit | 20 acceptable-label sets; CLIP 14/20 versus post-hoc constant scene reference 13/20 |
| Help-need timing and level assessment | 13 developer-judged 15-second windows; graph/generic F1=0.50; not actual-player stuck ground truth |
| Mean onset timing error / progress F1 | Not measured |
| Independent hint content/usefulness/spoiler evaluation | Not performed |
| New-player/room held-out tests | Not performed |
| Foundation-model training / three training seeds | No model was trained; seed variation for trained components not applicable |
| Live assistance in the headset | Not implemented; offline route explicitly permitted by the Proposal |
| Final presentation artifacts | Current report, one-page poster, slides, code snapshot and standalone recorded demo |

The poster follows the supplied reference layout; it does not reuse another
team's dataset or results. Team names/IDs follow the submitted v0.6.1. Planned
roles are identified as such; the original annotations come from one developer.
