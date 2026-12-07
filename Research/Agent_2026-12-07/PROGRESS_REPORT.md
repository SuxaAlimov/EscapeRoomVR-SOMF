# Visual Hint Agent: implementation and verification

**Actual development date: 7 December 2026.**

The existing EscapeRoom recorder now has a complete offline assistant entry
point. A session ZIP is validated, its virtual-camera images are processed by a
pretrained encoder, and observations plus confirmed actions are replayed through
the puzzle graph. The policy produces a graded hint or an explicit abstention.
`agent.html` presents the frame, visual output, known progress, rule and decision.
This extends the previous pilot without redesigning Unity gameplay.

```mermaid
flowchart LR
    S[Recorded Unity session] --> V[Session validator]
    V --> I[Pretrained visual inference]
    V --> A[Confirmed action history]
    I --> P[Freshness and consistency gate]
    P --> H[Rule-conditioned hint policy]
    A --> H
    G[Puzzle Graph] --> H
    H --> O[No hint or levels 1–3]
    O --> R[Offline agent report and decision journals]
```

## Real recording run

The supplied longer session contains 535 events and 162 images over 289.159
seconds. All images were processed with the official frozen MobileNetV3-Small
ImageNet weights on CPU. Three images met the existing 0.97 visual recurrence
threshold. Recurrence is a visual-feature comparison, not object recognition.

| Condition | Hint outputs | Level 1 / 2 / 3 |
| --- | ---: | --- |
| Inactivity timer | 2 | 2 / 0 / 0 |
| Actions + graph | 5 | 1 / 1 / 3 |
| Vision only | 0 | 0 / 0 / 0 |
| Vision + graph | 0 | 0 / 0 / 0 |
| Vision + actions + graph | 1 | 1 / 0 / 0 |

At recording time 259 seconds, the multimodal condition emitted a level-1
collection nudge after two recent recurrence observations and a prolonged lack
of confirmed progress. Six fragments were confirmed collected. This example
demonstrates the implemented data flow; it does not establish that a human
needed or benefited from that intervention.

Five conditions share the same source recording; visual conditions reuse the
same model outputs. Action-aware conditions receive additional information, so
these counts cannot establish the causal benefit of graph conditioning alone.
An independent annotation template and existing decision-level scorer are
provided. Accuracy, usefulness and completion-time improvements remain unmeasured.

## Verification

- 31 Python software tests passed: existing collection/assistant tests plus
  duplicate-frame, confirmation, freshness, prerequisite, death, future-evidence
  and altered-cache checks. Synthetic tests are not participant experiments.
- Integration audit passed; existing configured recording settings were preserved.
- Chromium exercised actual recorded-image display, next-hint navigation,
  levels 1–3 in the action/graph condition, condition switching, playback,
  suppression at session end, and a 390-pixel viewport without JavaScript errors.
- Notebook Python cells compile. Colab itself was not executed here.
- Unity Editor is unavailable. No C# or scene modifications were made in this
  update; no native Unity/Quest compilation or live headset performance is claimed.

## Model boundary and remaining validation

The verified engine is MobileNetV3 recurrence. The CLIP route matches frames to
a fixed list of scene/object descriptions; its weights could not be downloaded
under this environment's network policy. The notebook can explicitly select it
where downloading is allowed. No CLIP or Qwen inference result is claimed here.
Model failures are surfaced, with no silent fallback or invented output.

The prototype covers the house key/exit puzzle. It does not model the vehicle
ending or deliver live headset hints. Future work is independent difficulty and
hint-suitability annotation, CLIP verification, held-out-session evaluation and,
if required, measured live integration. Those are distinct from the completed
offline implementation.
