# Hiding visibility and Slenderman apparition

Open the updated `Assets/Escape ROOM BEGINING SLENDRINA.unity` scene with **Escape Room → Open updated game**. Its Assets/Scenes copy is identical. Rebuild the APK to include these changes on Quest.

All 13 hiding places share a world-space eye target. A barrel places the eyes 26 cm above its lid hinge and keeps the lid open while hidden. Wardrobes face their exit, with doors left about 29° ajar for a narrow view of passing Slendrina. Desktop camera height is restored on exit; Quest moves the rig while preserving tracked head motion. Exit markers place the controller on the correct floor. Exit requests first fully open the doors, then check clearance; the peeking panels cannot block repeat exits. Clearance respects the controller skin width so normal floor contact does not reject the saved entry position. A genuinely obstructed exit leaves the player hidden with the doors in their peeking pose. The nursery wardrobe has moved from the bed to the northeast wall, with a clear exit.

`SlendermanScare` is attached to Player in both scenes. It preloads the uploaded real mesh: nine surfaces, five original color textures and the author's hand_idle animation/reaching-hand pose. It has no procedural replacement head or body. `SlendermanVisual` reads native cached geometry, so Windows, Mac and Android need no runtime GLB importer. Attribution and source hashes are recorded in ModelCredits and `Tools/Art/slenderman_source.json`.

No appearance is permitted during the first 60 seconds of active gameplay, including the hiding-exit trigger. The first scheduled appearance becomes eligible after 60–75 active seconds, then after randomized 65–110 active-second intervals while moving. Menu, paused, suspended/cutscene and unfocused time does not advance this clock. Leaving a hiding place can also trigger it (50% chance), respecting the 65-second minimum since the last appearance. It can occur during a chase. It does not spawn inside a hiding spot, in menus, during piano/telephone/capture sequences or another scare's grace period. A sphere cast defers appearances where a wall or obstacle blocks the face position.

The full supplied `rrrr.mp3` plays on appearance; the model is visible for 1.25 seconds. It remains in world space, so the player can look away or run past. There is no damage, movement lock or forced camera rotation. Quest places the face farther away (1.2 m; desktop 1.05 m) with a small haptic pulse. A temporary faint local light keeps the actual face readable without brightening the room.

## Verification

- `python Tools/Validation/check_hiding_and_slenderman.py`: source mesh topology, real animation, textures/material importers, both scene copies, all hiding sightlines at their open/peek hinge poses, exit floor heights, wardrobe/bed separation and scene attachment.
- `python Tools/Validation/check_repeat_hiding_exit.py`: reproduces the former peeking-door overlap on the actual scene geometry; verifies open-door capsule clearance for all six wardrobes and the grounded controller skin tolerance.
- `python Tools/Validation/check_upper_floor.py`: upstairs route and stair clearance.
- `blender -b --python Tools/Art/render_slenderman_preview.py`: renders the actual exported cache to `Docs/Previews/Slenderman.jpg`.

Unity and headset testing are still required. In Play Mode, test hiding in a barrel and wardrobe on each floor, turning to see a passing enemy, exiting with a physically offset Quest headset, then an ambient scare while walking, chasing and leaving a wardrobe. Check that other scripted sequences and the menu suppress the apparition and that it stays comfortable to view in stereo.
