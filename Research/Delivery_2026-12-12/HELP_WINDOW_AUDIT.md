# Returned help-opportunity judgements

**12 December 2026.** The developer returned `hint_windows.json`. The complete
162-frame identity/hash manifest, session, duration and fixed-window boundaries
match the frozen CLIP replay. No model or policy was rerun with new parameters.

## Annotation scope

Of 20 windows, 13 are assessed: five help-positive and eight no-help. Seven
unanswered/uncertain windows are excluded, identically for every method.
All five positive windows accept only level 3. The developer's notes describe
possible support for new players. These are **designer help-opportunity
judgements**, not documented struggle or help need of the recorded player.

Five assessed negative windows contain no fresh image under the review tool's
three-second rule. We retain the labels as supplied and flag this issue. We do
not silently relabel them or claim independent blinded annotation. The original
JSON, notes and per-window result details remain local; public results contain
aggregates and checksums only.

## Fixed-window results

A window is predicted positive if it contains at least one emitted hint.
Intervals are half-open `[start, end)`. F1 = `2TP / (2TP + FP + FN)`.
Level acceptance concerns only emitted hints in assessed windows.

| Condition | TP | FP | FN | TN | Window F1 | Accepted emitted levels |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Idle timer | 1 | 0 | 4 | 8 | 0.333 | 0/1 |
| CLIP vision only | 0 | 0 | 5 | 8 | 0.000 | N/A: no hints |
| CLIP vision + graph, no action progress | 0 | 0 | 5 | 8 | 0.000 | N/A: no hints |
| Actions + graph | 2 | 1 | 3 | 7 | 0.500 | 2/3 |
| CLIP + actions + generic policy | 2 | 1 | 3 | 7 | 0.500 | 2/3 |
| CLIP + actions + graph policy | 2 | 1 | 3 | 7 | 0.500 | 2/3 |
| MobileNet + actions + graph policy | 0 | 1 | 5 | 7 | 0.000 | 0/1 |

The graph policy intervenes in two of five positive windows (recall 0.40),
misses three, and intervenes in one negative window. Of three assessed
interventions, two are in positive windows (precision 0.667); two levels are
accepted (66.7%). The early level-1/2 graph-policy hints occur in excluded
windows, so this result does not validate graded-level calibration.

## What follows — and what does not

- Graph and matched-input generic controls have identical timing/levels and
  identical measured results. **Graph benefit is not demonstrated.**
- CLIP versus MobileNet differs on this record, but model outputs represent
  different evidence types and the sample is one developer/session. No general
  superiority or unseen-player/room result is claimed.
- Zero hints give no emitted-level denominator: N/A is not 0% level accuracy.
- The window F1 is not "the AI is 50% accurate", an onset-timing score,
  real-player stuck-state F1, usefulness rating or spoiler-rate measurement.
- All positive windows ask for explicit level 3. This preference and prior
  exposure to the demonstration limit independent hint-level conclusions.
- The frozen baseline was not tuned to these annotations. Future perception,
  danger gating or timing changes need separate development and held-out tests.

## Reproduce

```sh
python Research/evaluate_hint_windows.py --results REPLAY_DIR --labels hint_windows.json --output NEW_PRIVATE_FILE.json
python Research/summarize_help_audit.py --results REPLAY_DIR --labels hint_windows.json --mobilenet MobileNet_results.zip --output NEW_AGGREGATE_FILE.json
```

`help_window_metrics.json` is the aggregate output. It contains no original
notes, frame images or individual window labels. The consolidated report,
presentation, development timeline and delivery status now include these results.
