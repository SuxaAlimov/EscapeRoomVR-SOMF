# Phase 1 — research data collection

## Submission package for the requested 13 December demonstration

[Submission_2026-12-13/START_HERE_RU.md](Submission_2026-12-13/START_HERE_RU.md)
describes the single downloadable package: poster, report, slides, research code,
Unity instrumentation snapshot and a standalone five-snapshot recorded demo.
The archive's `OPEN_ME.html` menu works offline after extraction. The demo uses
actual saved decisions/selected virtual frames; it performs no model inference
in the browser and sends no hints to Unity. Live in-game assistance remains
unimplemented; the submitted Proposal permits the offline research route.

## One-page research poster and submitted proposal

The newly supplied submitted Proposal v0.6.1 identifies **Sukhrob (220386)** and
**Sunnat Po’latov (220063)** as the two-person team. Current delivery author fields
are corrected; older individual-project documents remain historical records.
See [Poster/README_RU.md](Poster/README_RU.md) for the one-page A1/A3 PDFs,
editable single-slide PowerPoint, preview and evidence notes.

## Delivery update — 12 December 2026

See [the delivery guide](Delivery_2026-12-12/README_RU.md) for the consolidated
pilot report, slides, actual development dates and remaining evaluation status.
The matched-input `multimodal_generic` policy control reuses the same cached
vision/action evidence and event-state extractor but omits graph-based hint
selection. It does not remove all game facts. On this recording its five
intervention times/levels match the graph policy; no timing/level advantage is
established. `replay_saved_results.py` reproduces all five old journals exactly
without model calls. The subsequently returned help-window JSON yielded 13
assessed windows: graph and generic policies both have window F1 0.50 and
emitted-level acceptance 2/3. These are developer support-opportunity judgements,
not actual-player stuck ground truth. See [the help audit](Delivery_2026-12-12/HELP_WINDOW_AUDIT.md).
The separate visual CSV does not supply help-window labels.

## Visual hint agent added 7 December 2026

**Update, 8 December:** the developer returned a successful CLIP Colab result.
The matching-frame comparison, output counts and observed recognition limitations
are documented in [Comparison_2026-12-08/REPORT.md](Comparison_2026-12-08/REPORT.md).
CLIP execution is now supported by those returned outputs; it was not independently
rerun in the development environment. Earlier pilot documents retain their dated status.

The subsequent [20-frame developer audit](Comparison_2026-12-08/VISUAL_LABEL_EVALUATION.md)
found 14 accepted CLIP top descriptions (70%), versus 13 (65%) for a post-hoc
constant room/corridor reference. This is small-sample visual-label agreement,
not overall agent accuracy or evidence of hint usefulness.

The complete offline runner is now `run_agent.py`: session ZIP → validation →
pretrained vision inference → progress memory/Puzzle Graph → graded hint or
abstention → self-contained `agent.html`. See [the Russian launch guide](AGENT_GUIDE_RU.md)
and [the agent Colab notebook](notebooks/EscapeRoom_Visual_Agent.ipynb).
The verified route uses MobileNetV3 recurrence; CLIP object/scene description
matching requires Hugging Face access and has not been run in this environment.
This is an offline research prototype, not a deployed headset assistant or an
evaluated claim about player benefit. Original collection documentation follows.

Topic: **Rule-conditioned proactive hint assistance from egocentric visual streams in VR escape rooms.**

This branch initially added an optional local recorder to the existing Unity 6 game. The later offline assistant pilot is linked at the end of this document. New settings objects default to off; **the developer subsequently enabled recording and selected layer mask 279 in commit `1c93ea8`, and those choices are preserved**. On this branch gameplay will auto-record until Recording Enabled is unchecked. No scenes, furniture, puzzles, XR providers or movement controls are rebuilt.

## Repository inspection (2026-11-30)

The baseline was `cd85050` on `origin/main`. A search of `Assets`, `Packages` and `ProjectSettings` found no research/session/frame logger. The pre-existing `.gitignore` entry for `/Recordings` is Unity's generic ignore rule, not an implemented recorder.

| Existing system | Reused integration |
| --- | --- |
| `PlayerInteraction.Active.View` | Authoritative active desktop/XR camera; QuestPlayerRig changes this reference when XR becomes ready. |
| `PlayerInteraction.TryInteract/TryPickup` | Accepted input attempts; domain hooks separately report whether an action succeeds. |
| `PlayerInventory` | Key additions/removals and read-only sorted snapshots. |
| `FragmentInventory`, `PaperFragment`, `QuestKeyFlow` | Ten valid fragment IDs, final key and red-door puzzle results. |
| `DoorInteract`, `RedEscapeDoor` | Player/enemy door state commands and blocked closing. |
| `FlashlightPickup`, `PlayerHiding` | Actual power/pickup/drop and completed hiding/exit transitions, including blocked exits. |
| `GhostChase`, `EscapeFinish`, `ForestEnding` | Death, maze-exit milestone and actual successful escape. The car's Slendrina ending is a death, not a win. |
| `GameMenu` | One optional research control on the existing Home/pause page, hidden when research tools are disabled. |

Authoritative scene: `Assets/Escape ROOM BEGINING SLENDRINA.unity`; its `Assets/Scenes/` alias is retained. Other legacy/sample scenes only support recording if they have `PlayerInteraction`; their complete gameplay has not been revalidated. Project versions inspected: Unity **6000.6.6f1**, URP **17.6.0**, XR Management **4.7.0**, OpenXR **1.18.0**, Input System **1.20.0**.

## Inspector configuration

1. Check out `research/phase1-data-collection` and let Unity finish importing/compiling.
2. Open **Escape Room → Research → Select recording settings**, or select `Assets/Resources/ResearchRecordingSettings.asset`.
3. Check **Recording Enabled** to opt into research tools. Leave it unchecked for the original game with no recorder component, capture camera, writer thread or session files.
4. Leave **Start Automatically On Gameplay** checked to begin after leaving the main menu. Uncheck it to start manually. Opening the editor/main menu alone does not create a session.
5. Defaults: 1 frame/s, 512 × 288 JPEG, quality 75; pose/state samples 1/s; write queue capacity 256. Higher resolution/rate requires device profiling. There is no assumption that requested FPS is achieved exactly.
6. Leave **Allow Synchronous Readback** off for normal desktop/Quest use. If asynchronous GPU readback is unsupported, events still record and a skip reason is logged. The explicit synchronous fallback can stall the main thread.
7. Leave **Capture During Input Suspension** off: scripted input locks/dream overlays are excluded from the scene-image stream. Set it only if your protocol accepts the scene-only view during those sequences.
8. **Scene Layers** defaults to all layers except UI. Camera pose is resolved automatically; do not drag in another camera or add a second recorder.
9. Compare an exported image with a readable in-game surface on each graphics backend. If upside down, enable **Flip Images Vertically** for the next session. The applied transform is recorded in metadata. Color/orientation calibration is not asserted without a device test.

Settings affecting a session are copied into metadata at its start. Changing the master switch off stops recording. Change image settings between sessions.

## Controls and session lifecycle

- Desktop: **F9** toggles recording; existing Escape menu still works.
- Desktop/Quest: the existing menu's **Research: Start / Queued / Recording** button starts or stops it using the existing pointer/right-trigger controls. The button exists only when research tools are enabled.
- Editor Play Mode: **Escape Room → Research → Start/Stop recording**, or the recorder component's context menu.
- A start requested while the menu is open is queued until actual gameplay resumes. Canceling a queued start creates no directory.
- A terminal death or successful escape ends the session on the following update; a maze exit is only a milestone. Manual stop, application pause, object/scene destruction, quitting or disabling tools also close the session. After application pause, use Start again; recording does not silently resume the old directory.
- Restart/reload creates a new session when auto-start is enabled. Each start uses a fresh random anonymous session ID and player ID. IDs are not stable participant identifiers across sessions.

Files are written under:

```text
Application.persistentDataPath/ResearchData/
  session_<UTC-start>_<anonymous-session-id>/
    frames/
      <session-id>_f00000001_t000000123456.jpg
    events.jsonl
    session_metadata.json
```

Unity logs the actual absolute directory when recording starts. The `_t` filename field is elapsed microseconds; the journal also contains anchored UTC timestamps. Data is local only and is not uploaded. Session directories never overwrite existing recordings. Keep exports in a local `ResearchData` directory; recordings/test build artifacts are ignored by Git.

On Quest, use Developer Mode/ADB or SideQuest's file browser. A typical path is `/sdcard/Android/data/<actual-package-id>/files/ResearchData`. Use the package ID in Player Settings, not the display name. For example:

```sh
adb logcat -s Unity
adb pull /sdcard/Android/data/<actual-package-id>/files/ResearchData ./ResearchData
```

## Image scope and passthrough boundary

Images are **monoscopic game-scene renders** from the active player's current camera position/orientation and source projection. The source frustum is center-cropped to the output aspect ratio, rather than expanding the view into unseen periphery. For XR, the two eye projection matrices are averaged for the center-pose mono projection before cropping. A disabled private camera submits a low-resolution URP `SingleCameraRequest` with XR rendering disabled and an opaque black background. It never reads the headset compositor, desktop screen, device camera or passthrough textures, and requests no camera permission. Known enabled passthrough/AR-camera/webcam components and loaded passthrough OpenXR features block images. Events can continue with an explicit `capture_skipped` reason.

This is not a pixel-identical screenshot of what a participant sees: it omits screen-space overlays, post-processing and shadows in the auxiliary render; excluded layers are absent. VR is a center-pose, center-cropped mono view, not a stereo-eye stream or hardware camera timestamp. The capture projection and pose are saved. The current game has no real-world camera feed. The guard cannot recognize every arbitrary future video material or renamed third-party integration: review any such additions before collecting; do not weaken this boundary to capture passthrough.

## Performance and failure behavior

Normal capture uses asynchronous RGBA GPU readback, then copies one bounded buffer and encodes JPEG on a worker using Unity's thread-safe `EncodeArrayToJPG`. File I/O and metadata finalization use one background writer. JSON event/pose construction and the auxiliary render still cost main-thread/GPU time. At most one GPU request and one queued/encoding frame are allowed; a busy writer skips images rather than building an image backlog. No catch-up burst is made after stalls. Each 512 × 288 RGBA buffer is 589,824 bytes before JPEG compression.

The event queue is bounded and never blocks gameplay. Overflow or a writer error ends the recording with an error status instead of silently claiming a complete dataset. Encode/readback failures are journaled. Stop waits for this recorder's outstanding readback and up to 1.5 seconds for its writer; an unusually slow writer may finish draining afterward. Unexpected process termination, power loss or full storage can leave provisional metadata, temporary/orphan images or a missing journal tail. Treat those sessions as interrupted and review them. The writer flushes at roughly one-second processing checkpoints and at normal stop; filesystem durability is not guaranteed against power loss.

No username, account name, device name, device serial or hardware identifier is collected. Random IDs do not make arbitrary future game content automatically anonymous; the stored virtual poses and imagery remain research data to handle under the study's own protocol.

## Step-by-step Unity/desktop test

1. With Recording Enabled off, Play/Start and perform interactions. Confirm no `ResearchRecorder` component or new `ResearchData` session appears.
2. Enable tools, keep defaults, enter Play and remain at the main menu. Confirm a queued state and no session directory. Start the game.
3. Wait several seconds. Confirm `frames/`, `events.jsonl` and initial metadata appear. Stop normally and inspect final `state: closed`.
4. Start a new recording, then collect a fragment, a key, and the flashlight; toggle its power. Open/close a door and attempt to close it while standing in its way. Check accepted-attempt and domain-result events separately.
5. Try the red door before requirements are met: expect a failed `unlock_red_exit`. Collect ten fragments and the final key, unlock it: expect success, key removal and `maze_exit` after crossing.
6. Hide and exit twice. Deliberately block an exit if possible; expect `hiding_exit_failed` without `hiding_exited` until clearance exists.
7. Pause/resume: state events continue but scene images are skipped. Request stop/start from the menu. Confirm a new directory and new IDs, without overwriting the prior session.
8. Test Slendrina death, forest capture, foot-escape win, and car back-seat death on separate playthroughs. Confirm exactly one terminal outcome and session closure per recording. Do not label the narrative car ending as escape success.
9. Compare exported image orientation, FOV and virtual content with gameplay; open several JPEGs with an image viewer. Inspect source-camera ID changes if switching to XR.
10. Validate the export: `python Research/validate_session.py /path/to/session_...`. It checks JSON, IDs, clocks, references, files and JPEG SOF dimensions, not full JPEG decoding or research correctness.

## Quest test

Build this branch normally after enabling research tools. Existing Android/OpenXR settings are unchanged. Install the APK, start gameplay and repeat steps 3–9 with the active XR camera, controllers and research menu button. Remove/reseat the headset or background/resume the app; verify session closure and explicit restart behavior. Export the data and run the validator. Check images are virtual game content, projection/orientation are usable, no device-camera permission is requested, and mirrors/UI do not produce unintended frames. Measure headset frame time, responsiveness, dropped frames, storage usage and thermal behavior with recording off/on before a study. No such measurements are claimed here.

## Automated checks and their limits

Prerequisites: Python 3 and a .NET 8 SDK. Python checks use only the standard library; the C# projects require no third-party NuGet packages. Test API facades are outside `Assets` and are not compiled into the Unity game.

```sh
python Research/audit_integration.py
python -m unittest discover -s Research/Tests -p 'test_*.py'
dotnet run --project Research/Tests/WriterTests.csproj
dotnet run --project Research/Tests/UnityCompile/UnityCompile.csproj
```

The writer tests compile the actual pure C# writer and exercise real temporary filesystem I/O with synthetic encoder payloads. The second project compiles the new recorder/editor classes against clearly labeled API facades and executes real inventory/opt-in/known-feature guard logic. These are **not Unity assemblies, JPEG-native-encoder tests, GPU tests, passthrough capture, real participant data or device experiments**. Python validator fixtures are also synthetic and temporary. Unity import/Console, target-player build and real desktop/Quest testing remain required. See `DEVELOPMENT_TIMELINE.md` for actual dates and checks performed.


## Modified/new file map

New runtime code is in `Assets/Research/`: `ResearchRecordingSettings` (opt-in config), `ResearchRecorder` (camera/session orchestration), `ResearchSessionWriter` (bounded worker I/O), `ResearchData` (DTO schema), `ResearchEvents` (guarded hook bridge), `ResearchCaptureSafety` (known real-world-camera guards) and `ResearchPixelLayout` (optional row conversion). The committed settings asset is `Assets/Resources/ResearchRecordingSettings.asset`; `Assets/Editor/ResearchRecordingEditor.cs` supplies selection/start/stop helpers.

Small hooks/read-only snapshot helpers were added to: `PlayerInteraction`, `PlayerInventory`, `FragmentInventory`, `PaperFragment`, `DoorInteract`, `RedEscapeDoor`, `QuestKeyFlow`, `FlashlightPickup`, `PlayerHiding`, `FallingPicture`, `EscapeFinish`, `GhostChase`, `ForestEnding` and `GameMenu`. No scene/prefab assets, XR configuration, package versions or locomotion scripts were changed. `.gitignore` excludes local recordings and test outputs. This `Research/` folder contains the requested three documents plus the validator, integration audit and isolated synthetic tests.

## Offline assistant pilot added on 30 November 2026

See [PILOT_GUIDE.txt](PILOT_GUIDE.txt) for the code-grounded puzzle graph, actual frozen-MobileNet vision run, causal hint prototype, condition definitions, limitations and reproduction. Open [the Colab notebook](notebooks/EscapeRoom_Research_Pilot.ipynb) to repeat the run. [Aggregate pilot evidence](Pilot_2026-11-30/actual_pilot_summary.json) reports software feasibility only; no independent accuracy or user-benefit results exist. Raw images, embeddings and the local interactive HTML remain in ignored `ResearchData/`. The original Phase 1 implementation/testing history above is retained.


## Live desktop bridge (14 December 2026)

The optional Unity desktop client and a localhost Python CLIP service are documented in
[LIVE_AGENT_SETUP_RU.md](LIVE_AGENT_SETUP_RU.md). This is a new live integration,
not a change to the frozen offline pilot or a claim of tested Quest inference.
The bridge is disabled until explicitly enabled in the Unity menu.


## 14 December: contextual desktop extension and updated materials

[Latest slides, one-page poster and Proposal implementation addendum](Delivery_2026-12-14/README_RU.md).
The live-only engine-augmented policy adds interaction controls, chase safety and
memory of observed painting clues. These are separate from CLIP detections and
from the frozen offline metrics. The author has shown baseline live L1–L3 in Unity;
new contextual gameplay scenarios require the accompanying checklist.


## Course submission: reproduction levels and access

The submitted assessment ZIP contains `Reproduction/inputs`: original developer
help-window annotations, the frozen intervention times and saved aggregate tables.
Recompute the six available temporal conditions and check all seven reported F1
values without downloading models:

```sh
python Research/reproduce_reported_metrics.py --inputs PATH_TO_UNPACKED_ZIP/Reproduction/inputs
```

The script asserts agreement with the frozen tables. It performs **no new visual
inference**, does not revalidate raw image hashes and is not a held-out test.
A complete fresh CLIP/MobileNet run or exact replay additionally needs the original
162-frame session and per-frame model caches, which are not bundled in this ZIP.
They remain local to the team. Data source: the team's own rendered Unity session,
anonymous IDs, no real-world passthrough; one developer supplied the audit labels.

Live setup, environment, pinned model and key thresholds are in
`Research/LIVE_AGENT_SETUP_RU.md`. Code and model reuse and AI assistance are
reported in the paper. The repository is private: the team must grant instructor
access before emailing the GitHub link. Do not assume that a successful owner
login proves instructor accessibility.


## Final exam P38: latest poster, paper and five-photo evidence

[Open the final-exam materials](Delivery_Final_Exam/README_RU.md).
The optional deck now includes all five author screenshots. The compulsory poster
is still one A1 portrait page. The course guide calls for separate student emails,
8 minutes of poster/demo and 7 minutes of questions; no separate slide deck or
printed poster is required. Project code P38 is confirmed by the supplied schedule;
the academic group and complete per-person contributions are not independently confirmed.
