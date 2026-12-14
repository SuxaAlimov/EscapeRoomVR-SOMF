# Development timeline

Dates below describe actual work on this research phase. Calendar date: **2026-11-30 (Asia/Tashkent)**. Session data timestamps are UTC, independently of this document's calendar convention. Earlier game development is not represented as earlier research-data-collection work.

| Actual date | Work performed | Evidence/status |
| --- | --- | --- |
| 2026-11-30 | Inspected the repository, authoritative/legacy scenes, camera routing, inventory, interaction, hiding, outcomes and XR/package settings. Searched for existing research capture/loggers. | No implemented research recorder found; reused existing systems. Baseline `cd85050`. |
| 2026-11-30 | Created separate branch `research/phase1-data-collection`. | No research changes merged into `main`. |
| 2026-11-30 | Added opt-in settings, anonymous session storage, monotonic event clock, pose/inventory snapshots and actual gameplay hooks. | Recording disabled in the committed asset; no scene/XR/movement redesign. |
| 2026-11-30 | Added low-resolution mono game-scene render capture, asynchronous readback, bounded background JPEG/file queue and known passthrough/AR-camera guards. | Implementation added; actual Unity GPU/Quest capture not run in this environment. |
| 2026-11-30 | Added desktop F9/editor controls and an optional control in the existing desktop/VR menu; added terminal/pause/reload cleanup. | Engine lifecycle and UI flows still require Play Mode verification. |
| 2026-11-30 | Ran actual C# filesystem-writer tests against the production writer source using a temporary .NET 8 SDK. | Six synthetic tests passed: order/drain, encoder failure, overflow, early I/O failure, no overwrite, path rejection. Not participant data or performance measurements. |
| 2026-11-30 | Compiled new C# classes/editor helpers against explicit Unity API facades; exercised inventory/opt-in/known-feature guards and row conversion. | Compile/logic checks only. The facades are outside `Assets`; they are not Unity assemblies or proof of Unity compatibility. |
| 2026-11-30 | Added session validator, synthetic schema tests, integration audit and this documentation. | Eight synthetic schema-validator tests and the integration audit passed. Offline checks are separate from required editor/device testing. |

## Follow-up evidence reviewed on 2026-11-30

After implementation, the developer ran Unity on Windows and supplied an Explorer screenshot, `events.jsonl` and `session_metadata.json`. The export contains 110 parseable events and 39 `frame_saved` records over 39.071008 seconds, with matching metadata counters, consistent IDs/times/frame references and no reported writer errors, failed frames or rejected writes. Mean capture interval is 1.006831 seconds. It ends with `player_death` and `state: closed`. This is a developer desktop acquisition smoke test, not a participant study or model evaluation. JPEG bytes were not supplied for inspection; no full image-integrity or visual-calibration check is claimed. Quest remains untested. A hiding transition completes about 4 ms after death in this export; this lifecycle edge case remains open.

Prepared a dated progress addendum, editable Word report, combined nine-page proposal and bilingual demonstration notes in `Research/Progress_2026-11-30/` for the 1 December checkpoint. The original six proposal pages are preserved; future deadlines are explicitly proposed targets. Historical game-development dates are supported by Git commits and are distinct from research instrumentation completed on 30 November. No raw session exports are included in Git.

## Not performed at the initial cloud implementation / no research results claimed

- No real participant sessions or experimental trials.
- No accuracy, hint-benefit, task-time or statistical evaluation.
- No model training, rule-conditioned proactive hints or online assistance implementation in Phase 1.
- No Unity Editor compilation/player build in the cloud workspace: Unity is unavailable here.
- No real desktop GPU capture or native Unity JPEG encoding in the cloud workspace; the later user-supplied desktop smoke test is described above. No live OpenXR input or Meta Quest playtest was verified.
- No measured headset frame time, temperature, battery cost or storage rate.

## Offline assistant pilot completed later on 2026-11-30

- Received the full developer session ZIP. The session validator passed for 110 events and 39 JPEG files; all images were fully decoded by Pillow during inference.
- Added a code-grounded house-key graph (`puzzle_graph.json`), causal action/visual replay, discrete progress estimates, context gates, expert/companion timing and curated hint levels 1–3. This is a heuristic prototype, not a calibrated estimator or full VLM assistant.
- Installed temporary CPU PyTorch 2.6.0 / torchvision 0.21.0 and ran the actual official pretrained MobileNetV3-Small ImageNet encoder on all 39 images. Produced 576-dimensional normalized embeddings and causal prior-view cosine similarities. No frame exceeded the engineering recurrence threshold of 0.97. Visual conditions abstained; the action-only companion emitted one nudge at 33 s. No help-need annotations or accuracy/benefit results exist.
- Attempted the optional CLIP route. Hugging Face was denied by the enforced network policy; an access-change request was rejected by the published configuration. CLIP/Qwen inference is not claimed. The default frozen-encoder route uses official permitted PyTorch weights and is a distinct documented fallback allowed by the proposal.
- Added a Colab notebook (all Python cells syntax-checked; Google Colab itself not executed), local interactive HTML report, architecture/puzzle diagrams, chart of actual visual similarity, annotation template and decision-level scoring CLI that rejects unannotated input.
- Ran 23 Python tests (15 new assistant/scoring tests and eight existing session-validator tests). A separately labelled artificial repeated-image replay exercises graded hints; it is software-test evidence, not human data or part of the actual-session results.
- Rendered the self-contained HTML in Chromium and verified embedded image display, slider updates, condition switching, the action-only hint at 33 s and visual abstention without JavaScript errors. Added a seven-slide editable presentation and updated the nine-page proposal; the original six proposal pages remain pixel-identical. Prepared a private downloadable demo bundle outside Git.
- Raw recordings, image embeddings and the local report with embedded frames remain outside Git under ignored `ResearchData/`. The Unity game code is unchanged by this pilot. The post-death hiding record is ignored/flagged by the analyzer; the underlying Unity lifecycle issue remains open.
- Preserved and merged the developer's concurrent commit `1c93ea8`, which enables the recording asset and selects layer mask 279. New settings type defaults still remain off; the current branch's configured asset is on. The integration audit now reports that explicit operator choice instead of treating every enabled research configuration as a failure.
- After the user's Colab startup failed with Git authentication/Markdown-URL errors, replaced GitHub cloning with an explicit small code-ZIP upload. The bundle records source commit and file hashes and contains no recordings/weights. A separate upload cell still accepts the gameplay session. Syntax and a clean-directory bootstrap/import check were run; no Google Colab runtime execution is claimed.

## 7 December 2026 — runnable offline visual hint agent

- Verified `research/phase1-data-collection` against its remote before editing.
  Existing GameMenu already explicitly aliases XR `CommonUsages`; no C# or scene
  changes were required for this offline agent work.
- Added `run_agent.py` with session ZIP/directory support, validation, real model
  execution or explicitly supplied hash-checked cached evidence, five condition
  journals, hint export, configuration/provenance and a browser demonstration.
- Added two distinct consistent visual-observation gating, a three-second
  freshness boundary, and rule support for a visible red door whose prerequisite
  collection/key step remains incomplete. Seeing an object never establishes
  completion. Existing lifecycle gates remain in effect.
- Processed the supplied longer recording with actual frozen MobileNetV3:
  289.159 seconds, 535 events, 162/162 frames; three recurrent-view observations.
  The multimodal condition generated one level-1 hint; graph/events generated
  five (one level 1, one level 2, three level 3); timer generated two; visual-only
  and graph/vision without action progress generated zero. These are software
  output counts, not annotated accuracy or user-benefit measurements.
- CLIP implementation is available but downloading its weights was blocked by
  this environment's Hugging Face network policy. No successful CLIP, Qwen,
  Colab-runtime, live Quest, or semantic-recognition experiment is claimed.
- Added a dedicated Colab agent notebook, updated recording-free code bundle,
  and Russian instructions. Raw frames/embeddings/embedded-image HTML remain
  local and ignored; they are not committed to GitHub.
- Passed 31 Python tests and the integration audit. Chromium checks covered the
  actual image, levels 1–3, condition selection, playback, final-session gate and
  mobile layout without JavaScript errors. Notebook cells were syntax-checked;
  Colab itself and Unity Editor were not executed here.

## 8 December 2026 — CLIP checkpoint loading fix

- The user's Colab traceback confirmed that the pinned official CLIP snapshot
  lacks `model.safetensors`. Replaced the erroneous forced-safetensors setting
  with explicit `pytorch_model.bin` loading, preserving the model and revision.
- Require PyTorch >= 2.6 for this path; do not weaken transformers' weight-loading
  safety checks. Record the checkpoint format in model provenance.
- Added three loader regression tests covering the pinned format/revision,
  rejection of older torch, and propagation of download failures. These are
  loader tests, not a completed CLIP inference/model accuracy experiment.
- Updated the recording-free Colab code bundle. Native Colab/CLIP inference
  after the fix remains to be verified from the user's next run.

## 8 December 2026 — returned Colab result comparison

- Received the developer's CLIP and MobileNet result ZIPs. Confirmed the same
  162 frame IDs/times/paths/hashes, policy settings and graph, and identical
  non-visual baseline journals. This confirms CLIP outputs were returned from
  the user's Colab; no independent local CLIP rerun is claimed.
- Compared actual multimodal outputs: MobileNet one hint, CLIP five. All five
  CLIP hints used corridor evidence, so no semantic-object assistance benefit
  or accuracy improvement follows from the counts.
- Exploratory inspection found a piano frame labelled golden_key with relative
  score 0.9873. This is an observed failure example, not a measured error rate.
- Added a reproducible archive audit, aggregate comparison/report and count
  chart. Prepared a private, prediction-hidden 20-frame visual review kit with
  unfilled labels; no manual ground truth or accuracy metrics were fabricated.
- Added a recording-free local HTML review tool: it reads the developer's own
  agent.html without executing it and exports unfilled/selected human labels to
  CSV. It can be distributed through GitHub without publishing game frames.

## 8 December 2026 — returned human visual annotations

- Received the developer's 20-row visual CSV; verified each frame identity,
  capture timestamp and image SHA-256 against returned CLIP outputs. All rows
  match the review tool's uniform frame-index selection and contain labels.
- Measured top-candidate acceptability: CLIP 14/20 (70%); a post-hoc constant
  room/corridor reference 13/20 (65%). These are preliminary within-session
  label-agreement counts, not general recognition accuracy or agent usefulness.
- Retained the original annotations unchanged, flagging one unclear/specific-label
  overlap. MobileNet semantic accuracy is not applicable. No stuck/hint-benefit
  metrics were calculated from this visual-only CSV.
- Added reproducible evaluation code and six annotation-binding/metric tests;
  all 45 Python tests pass. Raw CSV/notes and per-frame reports remain local.

## 12 December 2026 — matched-input control and pilot delivery

- Re-read the original six-page Proposal. Its permitted frozen-encoder/offline
  route is implemented; the proposed unseen-player/room benefit claim is not
  established by the current pilot.
- Added a matched-input generic-hint policy control sharing visual evidence,
  action/state extraction, gates and timing parameters. Only hint selection
  omits graph prerequisites/node text; this is not a full graph-removal ablation.
- Reused the returned CLIP outputs with zero model calls. All five old journals
  reproduced exactly. Generic and graph multimodal policies both emitted hints
  at 138, 182, 219, 250 and 280 s, with levels 1, 2, 3, 3, 3.
- Added a prediction-hidden fixed-window human help-need review tool and a bound
  evaluator. Missing/uncertain labels are excluded. No timing/level/usefulness
  score is reported before actual help-need annotations are received.
- Prepared consolidated report, presentation, demonstration script and dated
  completion matrix. Existing visual prompts/results remain frozen; no held-out
  experiment or improvement was invented for the delivery deadline.
- 52 Python software tests pass. Chromium verified the local review page,
  non-execution of uploaded HTML, missing-frame handling, required level choice,
  bound JSON export, unanswered windows and mobile layout.

## 12 December 2026 — returned help-window judgements

- Received and validated the actual developer JSON: all 162 frame hashes,
  session, duration and 20 fixed boundaries match. Thirteen windows are assessed
  (five help-positive/eight no-help); seven remain excluded, never filled in.
- Graph and matched-input generic controls: TP=2, FP=1, FN=3, TN=7; window F1=0.50,
  accepted emitted levels 2/3. Timer F1=0.333; visual-only modes and MobileNet
  multimodal F1=0 on these judgements. Results are not actual-player stuck F1.
- Noted annotation scope/quality: novice-oriented designer notes, level 3 only
  in all help-positive windows, five negative windows without fresh images.
  Original labels are preserved, not silently changed to improve results.
- Updated the report, slides, demonstration script and delivery status with
  measured aggregates. Help timing/level audit is no longer listed as pending;
  independent usefulness/spoiler assessment and new-player/room tests remain open.

## 12 December 2026 — submitted Proposal v0.6.1 and one-page poster

- Received the actually submitted Proposal v0.6.1 (cover date 23 October 2026),
  which lists Sukhrob 220386 and Sunnat Po’latov 220063. It supersedes the
  earlier v0.5 individual-project assumption; this is not a claim that team
  membership started in December. Historical documents were not rewritten.
- Typeset a single-page research poster following the supplied two-column
  example: question, data/protocol, method/graph, actual metrics, failure
  inspection, conclusions, limitations, team/code/AI disclosure.
- Exported vector-text A1/A3 PDFs, an editable one-slide PPTX and a preview.
  Three selected rendered-game frames are embedded as poster illustrations;
  complete recordings and original annotations remain outside GitHub.
- Corrected the current report/presentation author fields and reference to the
  submitted Proposal. Role allocation is attributed to that Proposal, without
  inventing completed per-person work or treating two authors as two annotators.

## 12 December 2026 — standalone demonstration and handoff package

- Clarified the distinction between intended in-game assistance and the actual
  offline implementation. No live Unity/Quest helper was claimed or added.
- Exported five real graph-policy intervention snapshots with their matched
  generic-control decisions and verified selected game-image hashes/timestamps.
  Only selected virtual-game images are published, not complete recordings or
  original human annotations. No model call was made for this export.
- Added an offline menu, Russian walkthrough/Q&A, proposal-to-evidence matrix
  and a single archive containing the current poster/report/slides, research
  code and Unity instrumentation sources. Full Unity scene/assets remain in
  the main repository; the code snapshot is labelled accordingly.
- Browser checks verified all five actual image/level/progress snapshots,
  control-text changes, mobile layout, and zero external requests/JS errors.
  All menu targets exist in the archive. All 53 Python tests also pass from
  the clean extracted research-code snapshot.

## Remaining work (not completed)

1. Import/compile in Unity 6000.6.6f1 and follow the desktop/Quest test procedure.
2. Verify capture framing/color/orientation, passthrough exclusion, event completeness, pause/restart behavior and file export on the actual devices.
3. Measure recording overhead and decide the acquisition settings/protocol before collecting study data.
4. Collect approved study sessions and audit their actual contents; only then report dataset statistics.
5. Independently annotate difficulty/hint suitability and evaluate the implemented policy on held-out sessions; keep collection, software verification and experimental results distinct.


## 2026-12-14 — Live desktop integration

Added an optional Unity desktop hint overlay and loopback Python bridge that reuse
scene-only recording, pinned CLIP and the existing graph policy. Added synthetic
HTTP/streaming/lifecycle tests and a local setup guide. Cloud runtime provisioning
failed (session limit), so no Unity gameplay or headset test is claimed on this date.
CI execution and local gameplay verification must be reported separately from implementation.

### 2026-12-14 — Author desktop demonstration and contextual extension

The author supplied Unity screenshots showing the baseline live L1, L2 and L3
hints at 0/10 and 2/10 fragment states. This is a desktop feasibility observation,
not a controlled study or validation of every safeguard. Added live-only controls,
chase-safety and painting-memory tips with separately labelled engine evidence.
The new scenarios require author gameplay checks; frozen offline metrics are unchanged.
