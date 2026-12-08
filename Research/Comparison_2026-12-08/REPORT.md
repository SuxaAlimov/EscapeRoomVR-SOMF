# CLIP and MobileNetV3: actual saved-session comparison

Comparison performed **8 December 2026** on the two result archives supplied by
the developer after running Colab. These are two visual methods applied to
**one recording**, not two participants, trials, or independent datasets.

## What was verified

- The session ID, duration (289.159 s), 535-event count, graph and policy parameters match.
- All 162 frame IDs, capture/availability times, relative paths and image SHA-256
  hashes match between archives.
- The two non-visual baselines have identical complete decision journals.
- Saved decision counts agree with each archive's summary. Input archive
  checksums and exact source commits are recorded in `comparison.json`.
- CLIP provenance reports `openai/clip-vit-base-patch32`, revision
  `3d74acf9a28c67741b2f4f2ea7635f0aaf6f0268`, transformers 4.51.3 and torch
  2.14.1+cpu. Both model runs used CPU according to their provenance.

The CLIP run is now evidenced by the user's returned inference outputs and
provenance. It was executed in the user's Colab, not independently rerun in
this managed environment. Earlier reports stating CLIP had not yet run describe
the status at their original dates and should be retained as historical records.

## Observed policy behaviour

| Condition | MobileNetV3 hints | CLIP hints |
| --- | ---: | ---: |
| Inactivity timer | 2 | 2 |
| Actions + graph | 5 | 5 |
| Vision only | 0 | 0 |
| Vision + graph, no action progress | 0 | 0 |
| Vision + actions + graph | 1 | 5 |

MobileNet multimodal hint: **259 s, level 1**. CLIP multimodal hints:
**138 s L1, 182 s L2, 219 s L3, 250 s L3, 280 s L3**.
The graph/action baseline intervened at 135, 181, 219, 250 and 280 s.
All interventions target `collect_fragments`; the confirmed fragment counts at
the CLIP hint times were 4, 5, 6, 6 and 6.

MobileNet classified 159 observations as new views and three as repeated views.
CLIP's highest-scoring candidates were corridor (126), golden key (11), flashlight
beam (9), painting (7), red door (3), wardrobe (3), unclear (2), flashlight (1).
These are model outputs, not manually verified object counts.

**Every CLIP multimodal intervention used the broad `corridor` cue.** Thus this
run demonstrates visual gating of a progress/graph policy, but does not show
that recognizing a particular puzzle object selected a better hint. More hints
is neither a benefit measure nor evidence that the player was stuck. The zero
vision-only outputs likewise do not measure recognition accuracy.

## Exploratory visual error inspection

The frame at **38.093 s** visibly shows a piano keyboard and bench. CLIP's best
candidate is `golden_key` with a relative softmax score **0.9873**. The candidate
list contains no piano description. This is an observed example of an incorrect
closed-set match, not a completed annotation study or an error-rate estimate.
The words "keys" and "golden" may be suggestive, but the model's internal cause
was not established. Do not report this score as 98.73% recognition confidence.

The frame at **183.327 s** shows a wooden door; the model chooses `red_door`
with score **0.6636**. The door's red colour is not clearly supported by this
image. This is another reason to annotate visible properties rather than accept
the candidate label as ground truth.

Any prompt vocabulary revision motivated by this recording is development on
this recording. Preserve these baseline outputs; test revised prompts on a new
held-out recording before claiming a general improvement.

## What remains

1. Complete a small visual-label audit without displaying model predictions.
   The private review kit contains 20 uniformly selected frame indices,
   chosen independently of model labels and hint times. It is a convenience
   sample from one session, not a balanced or independent test set.
2. For each frame, enter all acceptable descriptions of clearly visible
   content; use "unclear" if warranted. Additional labels such as piano and
   generic wooden door expose candidate-list gaps.
3. Evaluate agreement on labelled frames only and report the denominator and
   sample selection. Never manufacture labels from either model's outputs.
4. Difficulty and hint usefulness need separate temporal/human annotation.
   A single frame cannot establish whether the player is stuck. No stuck-state
   F1, usefulness, completion-time benefit or causal graph benefit is reported.

## Reproduce the archive audit

```sh
python Research/compare_agent_results.py --mobilenet MobileNet_results.zip --clip CLIP_results.zip --output ResearchData/comparison-new
```

This audit reads JSON members without executing uploaded HTML or code.
`comparison.json` and `hint_counts.csv` are derived statistics; raw recordings
and reports embedding images remain outside GitHub. See `hint_counts.png` for
a plot of actual intervention counts, explicitly not an accuracy chart.
