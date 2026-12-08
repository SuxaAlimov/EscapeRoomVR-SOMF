# Developer visual-label audit

**Actual evaluation date: 8 December 2026.** The developer returned
`visual_labels_20.csv` after using the prediction-hidden review tool.

## Data and definition

All 20 rows match the CLIP result's frame IDs, capture times and image SHA-256
hashes. Their order also matches the tool's uniformly spaced frame-index
selection from the 162-frame recording. All rows contain at least one label.
Annotations were used as supplied; none were completed from model predictions.
The original CSV, notes and detailed per-frame results remain outside GitHub.
Their checksums are recorded in `visual_metrics.json`.

The metric is **top-candidate acceptability**: CLIP's highest-scoring candidate
counts as a match if it appears anywhere in the developer's acceptable-label
set for that image. This is not multi-class detection accuracy, object recall,
stuck-state classification, or an evaluation of hint usefulness.

## Observed results

| Method | Accepted descriptions | Labelled frames | Rate |
| --- | ---: | ---: | ---: |
| CLIP highest-scoring candidate | 14 | 20 | 70% |
| Always answer "room or corridor" | 13 | 20 | 65% |

The second row is a **post-hoc descriptive reference**, not a preregistered
baseline. The difference is one accepted frame. No general superiority,
statistical significance or transfer to new players/rooms is established.

| CLIP top candidate | Number selected | Accepted by developer |
| --- | ---: | ---: |
| Room/corridor | 15 | 10 |
| Flashlight beam | 1 | 1 |
| Lying flashlight | 1 | 0 |
| Wardrobe/hiding place | 2 | 2 |
| Painting | 1 | 1 |

Three frames were labelled as containing a key fragment. CLIP did not select
`key_fragment` as its top candidate on any of them. This observation must not
be reported as detector recall: the system is a single-best-description matcher
and the annotations allow multiple objects per frame.

MobileNetV3 produces recurrence/new-view labels, not object descriptions. Its
semantic score is **not applicable**, rather than 0%. Its policy-output counts
remain available in the separate comparison report.

## Annotation caveats

- This is one developer's audit of 20 images from one recording. The developer
  had previously seen the demonstration; hiding predictions in the review tool
  does not turn this into an independent blind participant experiment.
- "Room/corridor" was accepted on 13 images, so a broad scene description can
  dominate the metric without identifying a puzzle-relevant object.
- The labels may omit visible background context. Scoring follows the submitted
  labels and does not silently add missing objects or scene descriptions.
- One frame includes `unclear` together with specific visible-content labels.
  This overlap is flagged but retained; the denominator remains 20.
- `other` appears on 13 images. The developer's notes mention pursuit, searching
  and an animated painting. The current CLIP prompt list lacks an explicit
  enemy/threat class. Those notes are human context, not proof that motion or
  danger was inferred from a single image. No threat-suppression change is
  evaluated here.

## What can now be stated

The project has a working recorded-session pipeline with two actual pretrained
visual methods, a rule graph, action-aware progress memory, graded hint outputs,
and an initial human visual audit. On the 20 supplied annotations, CLIP's top
description matched an accepted label 14 times. This is a preliminary engineering
result, not "the AI agent is 70% accurate" and not evidence that hints help players.

## Next research work

Keep these outputs frozen as the baseline. Revise the candidate vocabulary on
development data (e.g. piano, generic door, and enemy context), then evaluate on
a newly recorded held-out session with labels set independently of predictions.
Difficulty/hint appropriateness needs a separate temporal annotation task.
Do not reuse this visual CSV as ground truth for stuck-state metrics.

## Reproduce

```sh
python Research/evaluate_visual_labels.py --results CLIP_results.zip --labels visual_labels_20.csv --output ResearchData/visual-audit-new
```

The evaluator verifies identities, hashes, finite timestamps, duplicate IDs and
known labels, excludes unlabelled rows, and refuses to score recurrence outputs
as semantic classifications. `frame_review.csv` contains detailed private output;
`visual_metrics.json` contains aggregate statistics and provenance hashes.
