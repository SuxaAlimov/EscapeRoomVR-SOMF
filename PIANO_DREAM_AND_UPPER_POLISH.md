# Piano dream and upstairs dressing

Open the updated game scene. This update adds a 33-second illustrated memory after the original piano performance, when Slendrina attacks and the player blacks out. The minute-long piano recording, crying entrance at 45 seconds, attack near its end, two candles, flashlight drop and recovery remain connected.

[Watch the standalone 33-second preview](Docs/Previews/SlendrinaDream.mp4). It uses the same artwork, captions and shot durations as the Unity sequence. The in-game version adds stereo-safe UI, dust/embers, animated rain, the film shader and the original player/ghost state handling. The preview is outside Assets and does not enlarge the APK.

## Story timing

| Time | Memory |
| --- | --- |
| 0–4 s | Young Slendrina experiences clairvoyant visions. |
| 4–8 s | Villagers fear her and call her a witch. |
| 8–12 s | She marries the tall, handsome man who will become Slenderman. |
| 12–16 s | Their child is born. |
| 16–20 s | The family buys a manor. |
| 20–24 s | Villagers arrive at night and chain the doors shut. |
| 24–28 s | The mansion burns; the family is trapped inside. |
| 28–33 s | Slendrina's grief becomes a curse and a vow of revenge. |

Eight original, consistent-character illustrations are under Resources/Dream. The film uses restrained image pans/zooms, crossfades, film grain/vignette, English captions, piano underscoring, rain, fire and thunder. No synthetic narrator was added. Controls and enemy patrol remain suspended throughout, and ambient horror sources stay muted until waking. On interruption, the dream canvas/audio/materials and the original piano state are cleaned up.

VR uses a binocular world-space cinema screen 2.2 m from the eyes, with an overlay shader for both eyes. It does not force the tracked head to move or rotate. The existing full blackout stays behind the cinema screen; the general HUD layout skips this dedicated canvas.

## Furniture, paintings and walls

Both scene copies contain the serialized changes, visible without entering Play mode:

- Four floor-reaching legs on each of nine key-cache tables and each of four beds.
- Cradle legs, a washbasin pedestal, mannequin necks and ceiling mounts for the inverted dining set.
- An organ keyboard shelf/brackets; the keys and chair now face into the room rather than passing through the wall.
- 33 framed paintings using four new creepy oil-painting textures. They are decorative and remain clear of door openings; existing interactive key paintings remain in their original randomization pool.
- Upper wall thickness increased from 0.16 to 0.28 m; gameplay camera near planes reduced to 0.025 m.
- In VR, physically leaning through a wall produces a short protective blackout until the head returns. Tracking stays unchanged; this protection resets on scripted moves and does not interfere with the dream.

The ten-part key quota (six downstairs/four upstairs), prior Pennywise lunge and outdoor sequence are unchanged.

## Verification

Offline checks cover the exact 33-second timeline, 12 distinct image textures, stereo shader declarations, recovery/cleanup order, new scene references, furniture floor/ceiling contacts, camera clipping and all upstairs room connections. The standalone preview is exactly 33.000 seconds.

Unity Editor and a Quest headset were not available in the editing environment. In Play mode/on device, test the complete piano → dream → wake-up, flashlight pickup, audio restoration and enemy resumption; inspect the new furniture/art and lean near walls. Rebuild the APK after pulling.

Authoring tools: `Tools/Level/polish_upper_floor.py` is a one-time scene patch and refuses duplicate application. `Tools/Art/render_dream_preview.py` regenerates a review MP4 from the committed art and captions (Python/Pillow/NumPy and FFmpeg). Runtime needs none of those tools.
