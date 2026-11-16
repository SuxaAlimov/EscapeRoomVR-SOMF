# Supplied forest and ten-part key

The game now uses native Unity meshes converted from **a forest (3) with a road at night for game** by **dasy444**, provided as a Sketchfab GLB. Full attribution, the source page, CC BY 4.0 link and modifications are in both shipped ModelCredits files.

The supplied scene's tree/undergrowth meshes, terrain and UVs are retained. Loose isolated authoring samples outside the terrain are omitted. The terrain is adapted into six 76 m sections for the existing long pursuit. The central route and car-road junction remain clear and level; section edges meet at the same height. The red doorway, ruined house, car and both endings retain their positions.

The original moonlight, ambient values, fog/darkness, rain, lightning, wind-blown leaves, branches, heavy monster steps, alarm and pursuit music remain connected. Trees struck by lightning now also use imported source meshes. The grown child can knock down imported trees; their original variable vertex/index counts are retained when slicing a tree out of a batch. A shared budget caps falling trees at six.

Geometry is batched into spatial chunks, with far renderers culled at 90 m. Physical colliders remain active. Foliage uses double-sided URP alpha cutouts rather than opaque rectangles. Terrain and bark retain their source color/normal maps. Runtime needs no GLB importer on Windows, Mac or Android.

## Key objective

- Ten distinct main-key fragment IDs and ten visible mesh pieces.
- Exactly **six downstairs and four upstairs**, randomized every new game.
- One piece remains behind a random painting outside Room 1; one remains on a wall. Their floors count toward the six/four quota.
- Other pieces use distinct cache anchors within the remaining floor quota.
- The optional car key uses a separate free anchor and never advances the main objective.
- HUD, final-key spawning, red-door prompt and build validation use the ten-part objective.

## Checking in Unity

1. Pull the latest project and use **Escape Room → Open updated game**.
2. Use **Validate imported forest**, **Validate fragment counter** and **Validate second floor**.
3. In Play mode, test collecting all ten parts, opening the red door, rain/wind visibility, tree strikes, grown-child tree breaking, the car and foot escape.
4. Rebuild the APK and check Quest frame rate and controller interactions on the headset. No Unity Editor or Quest was available in the editing environment; offline checks do not establish headset performance.

Offline checks: `Tools/Validation/check_supplied_forest.py`, `check_ten_fragment_layout.py`, `check_upper_floor.py`, `check_supplied_child.py` and `check_imported_characters.py`.

`Tools/Art/import_supplied_forest.py` rebuilds native geometry and textures in Blender from the supplied GLB (FOREST_GLB environment variable); `configure_supplied_forest.py` retains existing GUIDs while generating Unity import/material settings. The native cache is committed; users opening the game do not need Blender.
