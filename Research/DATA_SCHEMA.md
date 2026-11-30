# Research session schema — version 1.0

All text is UTF-8 without a BOM. One recording has one directory, `frames/`, `events.jsonl` and `session_metadata.json`. No participant data is committed to the repository.

## Clock and identity

- `session_id`, `player_id`: independent random UUIDs represented by 32 lowercase hexadecimal characters. New values on every recording start; no device/account-derived identifiers.
- `time_s`: double-precision elapsed seconds from a session `Stopwatch`. It continues across game-menu/timeScale pauses. It is not game simulation time.
- `utc`: session-start UTC plus `time_s`, formatted ISO 8601 with a UTC suffix. The UTC anchor is sampled once; wall-clock adjustments do not reorder later events.
- `event_id`: `<session_id>_e<9-digit sequence>`. Journal order follows main-thread observation/enqueue order. Sequence gaps are possible if recording fails; they must not be silently treated as observed events.
- `frame_id`: `<session_id>_f<8-digit sequence>`. Failed attempts can leave gaps. Image filename adds `_t<12-digit elapsed-microseconds>.jpg`.
- Object IDs are anonymous `object_<6-digit number>` values assigned by managed object-reference identity within the session. They remain stable when an object is carried/reparented. They are not stable across runs. `target_path` records the current authored scene/hierarchy path with sibling indices for context, not a filesystem path.

## `session_metadata.json`

| Field | Meaning |
| --- | --- |
| `schema_version` | `1.0` |
| `session_id`, `player_id` | Anonymous identifiers above |
| `start_utc`, `end_utc`, `duration_s` | UTC clock anchor, closure time and elapsed duration |
| `state` | `recording` provisionally; `closed` after healthy drain; `failed` on known loss/error. `closed` is a storage status, not a player win. |
| `end_reason` | E.g. `manual_stop`, `player_death`, `escape_success`, `application_paused`, `application_quit`, `configuration_disabled`, scene/recorder destruction or an I/O/queue reason |
| `unity_version`, `application_version`, `platform`, `start_scene` | Software/runtime context; no device name/serial/account |
| `capture_view`, `timebase`, `image_encoding`, `capture_backend` | Explicit interpretation of mono scene images and timing |
| `real_world_capture`, `passthrough_api_used`, `screen_capture_used` | Always false for this implementation |
| `screen_space_overlays_included` | False: not a full display screenshot |
| `image_width`, `image_height`, `jpeg_quality` | Session capture settings |
| `requested_frames_per_second`, `requested_pose_samples_per_second` | Requested schedules; actual spacing must be read from timestamps |
| `scene_layer_mask`, `max_queued_writes` | Included layer bits and bounded I/O queue capacity |
| `capture_during_input_suspension`, `allow_synchronous_readback`, `vertical_flip_applied` | Operator-selected session configuration |
| `events_written`, `frames_written`, `frames_failed`, `writes_rejected` | Actual writer/readback counters, finalized on normal stop |
| `writer_error` | Exception type only, without machine-specific filesystem paths |

Provisional metadata is written first; final metadata replaces it after queue drain. A killed process may leave `recording` or a temporary file. Metadata cannot truthfully be finalized on a disk that refuses all writes. Do not treat incomplete/failed sessions as complete experiments.

## `events.jsonl`

Each line is an independent JSON object. Common fields:

| Field | Meaning |
| --- | --- |
| `schema_version`, `session_id`, `player_id`, `event_id` | Identity/version |
| `event_type`, `time_s`, `utc`, `unity_frame`, `scene` | Event kind, main-thread observation/notification time, Unity frame and active scene |
| `actor` | `player`, `enemy` or `system`; door commands from NPCs are distinguished |
| `target_id`, `target_path`, `target_type`, `has_target`, `target_position` | Stable-in-session target identity, current authored hierarchy/type and virtual world position |
| `action`, `outcome`, `reason` | Type-specific action/result; `accepted` input is not equivalent to puzzle success |
| `item_id`, `inventory_kind`, `count`, `required` | Item/counter fields when applicable; otherwise empty/zero |
| `previous_frame_id`, `previous_frame_capture_time_s` | Last successfully written image known to the main thread. Empty/−1 before any success. This is not guaranteed to be the nearest image in time. |
| `pose`, `inventory` | Observation snapshot described below |
| `frame` | Capture payload for `frame_saved`/`frame_failed`; unused otherwise |

Unity serializes plain DTOs. Unused optional sections can be null/empty/default objects; interpret them according to `event_type`, not the presence of an empty field. World coordinates are Unity metres and Unity world-axis conventions, rotations are `{x,y,z,w}` quaternions.

### Pose snapshot

`valid`, `is_vr`, `player_position`, `player_rotation`, `camera_position`, `camera_rotation`, `camera_id`, `menu_visible`, `input_suspended`, `game_over`, `is_hiding`, `in_vehicle`.

`valid` requires an active player camera. Zero/default coordinates with `valid: false` must not be interpreted as a real observation at the origin. These are virtual scene poses, not eye gaze, real-world room maps or hardware sensor timestamps.

### Inventory snapshot

`keys`, `fragments`: sorted copies, not mutable access to gameplay collections. Also `fragment_count`, `required_fragments`, `has_final_key`, `exit_unlocked`, `flashlight_held`, `flashlight_on`. Item IDs such as `GoldenPart0` are authored puzzle IDs; they are not participant identifiers.

### Event kinds

| `event_type` | Action/result semantics |
| --- | --- |
| `session_start`, `session_end` | Recording boundaries; `session_end.reason` explains closure |
| `state_sample` | Default 1 Hz pose/inventory sample, including paused-menu state |
| `interaction_attempt` | Existing aim/contact/range path consumed a real input press (`interact`/`pickup`, outcome `accepted`). Off-target clicks are not guessed as puzzle attempts. |
| `door_interaction` | Accepted open/close/unlock command, or blocked closing with `player_blocks_door`. Success is the command/state transition, not proof that the animation finished. |
| `inventory_changed` | Actual key/fragment addition or key removal |
| `inventory_change_rejected` | Duplicate/invalid/full/missing item; gameplay remains unchanged |
| `key_fragment_collection` | Physical fragment pickup success or inventory-rejected failure |
| `flashlight_pickup`, `flashlight_toggle`, `flashlight_drop` | Actual flashlight transitions; haunting-induced drop is a `system` action |
| `hiding_enter_started`, `hiding_entered`, `hiding_enter_failed`, `hiding_exited`, `hiding_exit_failed` | Hiding transition milestones and blocked exit |
| `puzzle_interaction` | Final-key collection, red-exit unlock and car boarding with explicit success/failure. Reasons include missing fragments/final key, missing car key and wrong driver-door position. |
| `picture_fell` | Actual physical/touch reveal of a falling picture; `system` actor avoids assuming which collider caused it |
| `maze_exit` | House/maze exit milestone, not the main scene's final win |
| `player_death` | Fatal game-over transition for Slendrina/forest/vehicle capture, or the car back-seat ending; one terminal outcome per session |
| `escape_success` | Actual forest foot-escape win; legacy scene-only maze completion is labeled `legacy_maze_exit` |
| `capture_skipped` | Reason transition such as menu/unfocused, suspended input/cutscene, missing camera, busy writer, unsupported readback/render request or known passthrough component/feature |
| `frame_saved`, `frame_failed` | Frame publication or readback/encoding/write failure. A saved event is journaled only after the image file was written. |

The logger observes existing systems; it does not infer unimplemented puzzle failures, completion times or participant intentions. Future puzzles should emit their own domain result rather than equating an accepted press with success.

## Frame payload and synchronization

`frame` contains `frame_id`, `relative_path`, `capture_time_s`, `capture_utc`, `unity_frame`, `width`, `height`, `source_camera`, `vertical_fov`, `near_clip`, `far_clip`, `projection_row_major` (16 floats), and the captured `pose`.

The projection is center-cropped to the requested image aspect; XR uses the mean eye projection at center pose. `vertical_fov` is the equivalent symmetric vertical FOV, and the full matrix is authoritative. No additional periphery outside the source frustum is added.

The payload pose/time are sampled immediately before the private render request at end-of-frame. Asynchronous readback, encoding and disk I/O occur later. The enclosing event's time is the main-thread callback observation/enqueue time, **not** disk commit time or headset sensor exposure time. Its pose is the captured pose; its top-level Unity frame can be the later callback frame. Use `frame.unity_frame` for the actual requested render frame.

For temporal matching, sort frames by `frame.capture_time_s` and join actions by their `time_s`; choose preceding/nearest/following frames under an explicitly stated tolerance. Prefer this over assuming `previous_frame_id` is nearest. UTC fields use the same anchor. Skips, readback failures, pauses and scene transitions create legitimate gaps. A frame file without a `frame_saved` record is an orphan to review, not an automatically usable observation.

## Validation limits

`validate_session.py` checks clean boundaries, UUIDs, sequence uniqueness/order, monotonic event clocks, anchored UTC, frame references, file existence, JPEG size markers and finalized counts. It rejects incomplete/error/loss sessions. It does not fully decode JPEG pixels, prove visual alignment/orientation, reconstruct missing records, certify privacy of future custom shaders, or establish experimental validity. Open images and verify the device-specific capture/mix/performance separately.
