Student ID: 230781
Marjona Abduraxmonova 
Main Objective: Develop the ghost's behavior and interactive objects.
Create the ghost model and configure its behavior.
Implement player pursuit using NavMesh.
Configure the ghost's speed, detection range, and player capture distance.
Develop hiding mechanics using wardrobes and barrels.
Implement interactions with doors and other in-game objects in collaboration with the lead developer.
Test the chase logic and hiding mechanics.
Result: A fully functional enemy and hiding mechanics that create tension and suspense during gameplay.

Odina Otayorova — Environment & Level Designer

Student ID: 230159

Main Responsibility: To create the environment in which the game takes place.

- Designing rooms, corridors, walls, floors, and ceilings.
- Creating furniture such as tables, cabinets, barrels, and other objects.
- Setting up materials, lighting, and the atmosphere of an abandoned house.
- Placing paintings, decorations, and visual clues.
- Checking object placement to ensure that players can move freely throughout the level.

**Final Result:** A fully completed and visually designed game environment.

Farangiz Akbarova — Puzzles, VR Testing & Documentation
Student ID: 220849

Main Responsibility:

Developing in-game testing scenarios and overseeing quality assurance and documentation.
- Puzzle Design: Creating puzzles and placing ten key fragments across different rooms.
- Visual Guidance and Logic: Configuring visual hints and designing the logic and progression of testing scenarios.
- Gameplay Testing: Testing scenarios involving item collection, object interaction, and escape mechanics.
- VR Testing: Verifying player controls and gameplay behavior in VR after integration.
- Documentation: Preparing player instructions, documenting game mechanics, and creating materials for project demonstrations.
- Bug Tracking: Maintaining a list of identified bugs and coordinating with the team to verify fixes.
Expected Deliverables: A set of puzzles, tested gameplay scenarios, VR testing results, and complete project documentation.


Sukhrob Alimov — Team Leader & Core Gameplay Developer
Student ID: 220386

Primary Objective: Develop the core gameplay mechanics and integrate all parts of the project.

- Player Setup & Configuration: Creation and setup of the player (Player, PlayerCamera).
- First-Person Movement & VR Readiness: First-person movement mechanics and setting up controls for VR controllers.
- Key Fragment System: System for collecting ten key fragments and tracking found items.
- Final Red Door: Final red door mechanism that opens upon fulfilling the escape conditions.
- System Integration: Integration of scripts and assets created by other team members.
- Quality Assurance: Verification that all game systems function cohesively.


### Interior floors — video reference update

All 189 interior floor/tread surfaces share the existing oak albedo with aligned normal, specular/gloss and height maps. The material follows the reference video (URP Lit Specular, normal strength 2, smoothness 0.761, height 0.005). World-sized UVs keep boards at the same scale across rooms, corridor tiles, cellar and stairs; the original unit-cube bounds, object transforms and physical colliders are retained. The committed scenes use built-in cubes so floor visibility never depends on imported OBJ sub-asset IDs. InteriorFloorGeometry generates aligned UVs and a separate padded lightmap atlas before static batching. In the editor, native Mesh assets are created by Unity itself and assigned through actual object references; there are no guessed imported-mesh IDs.

58 room/corridor volumes use prepared, box-projected static cubemaps, with 128px specular-filtered imports. These initial panoramas are offline Blender captures of the authored house primitives/materials, not a Unity GI/lightmap bake. They omit runtime dressing/actors and approximate ambient lighting. Existing game lighting, outdoor terrain and Mobile/PC quality settings are retained; there is no runtime reflection capture.

Native floor meshes are prepared automatically after compilation/scene opening. **Escape Room → Repair interior floor meshes** reruns that pass if an older open scene retained broken references. The scene has visible built-in cubes as a fallback, and Play Mode regenerates its aligned meshes independently. Use **Escape Room → Validate interior floors** to verify visible geometry, generator references and cubemaps. **Refresh floor reflections in Unity** can replace the initial captures with actual Unity captures after later lighting/decor edits; save the scene afterwards. Actual Unity lightmap baking still uses the Lighting window.

Offline check: `python Tools/Validation/check_interior_floor_surfaces.py`. The source manifest and reference settings are in `Tools/Level/floor_surface_layout.json`. Rebuild assets with `Tools/Art/build_floor_surfaces.py`, then `export_floor_capture_scene.py` and Blender's `bake_floor_reflections.py`; `Tools/Level/apply_floor_surfaces.py` is the one-time scene patch. Unity import/compilation, stereo appearance and Quest frame time still need testing on the actual editor/headset.


### Small outdoor paving remnants

The supplied **Paving Stones (Liquid & Leaves) - PBR Seamless** surface is used in exactly two small areas of the forest path, near local z=24 m and z=214 m. Original 1K color, normal and packed occlusion/roughness maps are retained. Irregular edge weights blend all surface properties into the existing forest ground; exact terrain-triangle UVs/height keep the border attached to the current terrain. These are decorative surfaces 7 mm above the ground, with no extra collider, step or slab. Night lighting, rain, wind-blown leaves, chase routes and the sealed ground remain in place.

The uploaded coplanar grid is reduced from 337,010 vertices to 1,089 while preserving the source UVs modulo seamless repeats. Geometry is read from a native runtime cache, with no imported-model sub-asset references. Two 2,048-triangle meshes are created, sharing one material and culled beyond 80 m. The shader supports URP lighting, fog and stereo eye setup. Attribution/provenance are in both ModelCredits files and `Tools/Art/paving_stones_source.json`.

`python Tools/Validation/check_forest_paving.py` checks topology, UV preservation, texture hashes, terrain fitting, edge masks and unchanged collision/scene assets. **Escape Room → Validate imported forest** additionally checks the paving cache/material and shader errors in Unity. Actual shader compilation, wet appearance, blending at ground level and frame time still need a Unity/Quest test and a newly built APK.
