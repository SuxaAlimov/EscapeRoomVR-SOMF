# Second floor and supplied Slendrina child

Open `Assets/Escape ROOM BEGINING SLENDRINA.unity` using **Escape Room → Open updated game**. The copy in Assets/Scenes is identical. The addition is serialized under **Second_Floor**, so the structure and furniture are visible without entering Play mode.

The entrance is in the library at **Wall_Right_Back_Room6 (1)** (approximately x=5.94, z=-61). The obsolete end wall is removed; its opening leads to a 12 m stair tower with a continuous collision ramp, individual visual treads and an upper landing at y=4.2. The red exit door still leads to the forest.

Upstairs has **9 rooms and 11 corridors**, matching the original counts, with two loops and a different layout:

- Room 10: portrait gallery and benches.
- Room 11: nursery with bed, cradle and usable wardrobe.
- Room 12: conservatory with an abandoned organ.
- Room 13: infirmary with bed, table and medical jars.
- Room 14: archive with books, desk and a usable hiding barrel.
- Room 15: old washroom and bathtub.
- Room 16: seance room with a table and chairs suspended upside down.
- Room 17: dormitory with two beds and a falling painting.
- Room 18: tailor's room with mannequins and a usable wardrobe.

The floor includes blood smears/drips on walls, ceiling-corner and corridor webs, old furnishings, creaking doors, flashlight-led lighting with ceiling fixtures disabled, patrol/spawn anchors and random key caches. There are ten main-key fragments: exactly six downstairs and four upstairs, randomized within each floor quota. Gallery and dormitory paintings are included in the randomized painting pool.

The forest child uses the uploaded model's painted atlas, normal/glow maps and restrained idle/walk poses and the original attack, eat and electrical death animations. The gameplay growth, heavy footsteps, tree destruction, forest capture and lightning ending remain connected. Native cached geometry works without a GLB/FBX plugin on Windows, Mac and Android. Model provenance is recorded in both ModelCredits files.

## Validation

- `python Tools/Validation/check_upper_floor.py`: duplicate/local/asset reference checks, scene equality and 0.28 m clearance flood-fill through all upstairs rooms; stair opening and slope.
- `python Tools/Validation/check_supplied_child.py`: cached topology, animation data, normals, dimensions, texture metadata and material references.
- In Unity: **Escape Room → Validate second floor** and **Validate child proportions**.
- Enter Play mode: HouseNavigation builds from colliders; UpperFloorSetup then checks complete NavMesh paths from the downstairs stair entrance to all nine upstairs room anchors and reports disconnections in Console.

Unity Editor and a Quest headset were unavailable in the editing environment. Verify real stair traversal, Slendrina pursuit through doors, texture appearance and Quest frame rate in Play mode/on device before the presentation. Rebuild the APK to include these changes; an existing APK does not update automatically.

`Tools/Level/upper_floor_layout.json` contains the room coordinates and corridor routes. `build_upper_floor.py` is a one-time scene generator; it refuses to add a duplicate floor. Do not rerun it on the updated scene. The Blender cache importer expects the extracted supplied FBX/textures via CHILD_SOURCE_DIR.

The obsolete `Wall_Right_Back_Room6 (1)` end cap in `Long_Corridor_2` is removed from both scene assets. An early runtime cleanup also removes that exact cap from older editor scene instances. Side walls, stairs and collision floors remain intact.

Child locomotion keeps the reference torso stable and limits the original limb rotations. Clear routes bypass grid waypoints, and capture starts at the supplied model’s head rather than its root. No tail is added.
