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


### Jeep driving pursuit

The supplied 1991 Jeep Grand Wagoneer replaces the complete primitive sedan, including its cabin, source paint/wood/trim colors, steering wheel, driver door, wheels and wipers. Explicit native geometry preserves vertex colors and three independently mapped PBR UV sets. Provenance/license are in both ModelCredits files. The source has 212,480 triangles; actual Quest GPU/CPU cost must be measured on hardware.

After boarding, the player drives a physical upright Jeep on a 1.52 km extension built from the **current supplied forest geometry**, textures and breakable trees. The central lane is graded, terrain sections meet with solid collision, distant renderers are culled and sections are prepared ahead of the car. Desktop: **W/S or up/down** accelerate/brake/reverse, **A/D or left/right** steer, mouse looks around. Quest: reach for the source wheel and **hold either grip** to turn it with the tracked hand(s); **right trigger** accelerates, **left trigger** brakes and then reverses. Thumbstick walking is disabled while seated; tracked head/hand poses and pause menu remain available. The VR comfort vignette stays active; capture never spins or launches the tracked camera.

The downpour intensifies on boarding. Asphalt is prebuilt with a fixed, ragged 22 m blend into forest ground at route z=420 m (about 31 seconds of uninterrupted acceleration from the starting position); it never disappears under or in front of a stopped car. The imported forest continues as a dirt route with physical boulders and tree trunks; there is always a Jeep-sized opening. Collisions stop the vehicle, and holding reverse lets the player back out. The actual child starts following on the first driving frame, accelerating smoothly from a 32 m starting gap, with animated heavy footfalls; there is no stationary six-second grace period. It can catch a stopped car. Capture throws the Jeep and leads to the existing creature devour/death menu. After a random 60–90 active driving seconds, lightning strikes the child, which burns and dies. **The original final Slendrina scene is preserved:** after stopping, the player still looks behind them at the back seat, Slendrina attacks, and The END appears. The former stationary mirror/sky roar is removed.

Rebuild the uploaded source with `blender -b --python Tools/Art/import_jeep.py -- /path/to/jeep.glb`, then `python Tools/Art/configure_jeep.py`. `python Tools/Validation/check_jeep_drive.py` checks native geometry, source colors/parts, route seams/clearance, simplified survival/reverse scenarios, timings and the retained ending. **Escape Room → Validate Jeep driving assets** validates actual Unity mesh/material/shader imports before building. Offline checks do not replace Unity compilation or a new APK and Quest test: verify steering reach/direction, real collision/reversing, visibility, rain, frame time and both capture/survival paths.


Jeep visibility update: paired headlights sit ahead of the real front lenses, aim down at the road and use a 60 m range with an inverse-square lighting budget suited to the grazing angle on asphalt. The forest ambient/moon settings are unchanged. The actual source headlamp, front/rear indicator and tail-light surfaces now use per-renderer HDR emission, including their transparent lenses; hazard flashes and light beams share the alarm phase. A bounded warm cabin spotlight illuminates the real steering wheel and tracked hands while the engine is running. The original steering mesh rotates with A/D or gripped tracked-hand input; no detached replacement wheel is used.

Both the driver's side mirror and the new inside rear-view mirror render actual stereo reflections, sharing their refresh budget on Quest. The exterior mirror can show the giant's head; the interior mirror aims through the rear window below the roof, showing the pursuit behind the car. The original final look-back/Slendrina attack is retained. `python Tools/Validation/check_jeep_visibility.py` covers the illumination budget, semantic source-lens mapping, static road blend, immediate pursuit/reaction-time scenarios, steering mesh displacement and rear-window mirror sightline. `python Tools/Art/configure_jeep_details.py` regenerates the small lamp-map and fixed-road material resources without re-exporting the model. These are offline checks: actual headset brightness, mirror images, hand reach and performance still need a newly built APK and Unity/Quest testing.


### First encountered haunted portraits / intro soundtrack

Only **one Slendrina portrait and one family portrait per playthrough** can animate. Each is claimed when first actually approached in front with line of sight (3.1 m), or when the held, powered flashlight illuminates it (up to 6 m). Selection follows player encounter order, not scene hierarchy order. Other copies retain their original idle artwork. Only the existing fixed `Upper_Horror_Canvas_1` and `_4` canvases are candidates; FallingPicture/key pictures are excluded. Configuration happens before upper-floor static batching, and effects use per-canvas shader properties without moving the frame, adding collision or overriding the tracked camera.

Slendrina's painted black eyes develop animated dark-red blood tears over 2.4 seconds. Getting within 1.4 m after at least a 0.8-second blood lead-in opens the painted bloody, sharp-toothed mouth in 0.18 seconds and plays the complete supplied `penniwais-padaet-effekt.mp3` at that canvas. The chosen family painting snaps its five painted head/neck poses over 0.62 seconds when approached within 1.9 m, using the supplied `floraphonic-bone-break-6-218517.mp3`. New registered oil-paint variants are restricted to face/neck regions; the original pictures and dream-slideshow images remain unchanged. Each scare plays once; an eight-second shared cooldown prevents overlapping portrait scares. Menus, hidden players, cutscenes, vehicle driving and lost focus cannot trigger them; walls and the back of the canvas block detection.

The original 20-second `muzyka-iz-filma-uzhasov-1.mp3` now loops only during the main-menu intro. Its quiet recording was raised 9 dB without clipping before import; music source volume is 0.65, rain 0.04 and thunder source 0.12 with a 0.65 one-shot multiplier. All intro sources respect the master volume, play through the paused menu, and stop on entering the game. Gameplay rain/thunder and the piano/dream music are unchanged.

`python Tools/Validation/check_haunted_portraits.py` checks asset/audio integrity, peak/RMS levels, original-picture references, first-encounter selection scenarios, source gating and preservation of key/falling pictures, scenes, dream and Jeep code. **Escape Room → Validate haunted portraits** checks actual shader/material/audio imports before building. The changed picture maps import at up to 1K with mipmaps and the shader includes stereo and fog support. Animation appearance, flashlight occlusion and listening balance still require Unity and Quest testing with a newly rebuilt APK. Metadata/materials can be regenerated with `python Tools/Art/configure_haunted_portraits.py`; source recording hashes and processing notes are recorded in `Tools/Art/haunted_portraits_manifest.json`.


Portrait shader repair: HLSL reserves `line` for geometry primitives; the blood-trail local was renamed to `bloodTrail`. The original error is reproduced and the corrected painting functions compile to SPIR-V using `python Tools/Validation/check_haunted_portrait_hlsl.py --compiler /path/to/glslangValidator --check-regression`. This tests the real blood/mouth/family HLSL functions, rather than only checking source strings, but does not replace Unity's URP/Direct3D/Quest variant compilation. Normal portrait copies now retain their original URP Lit materials. The effect material is assigned only when its first eligible canvas is claimed; unsupported/errored shaders retain the original painting instead of showing magenta.


### XR lifecycle ownership

Both target settings retain `m_InitManagerOnStart: 1` and their assigned OpenXR loader. Startup/shutdown is owned by XR Plug-in Management's `XRGeneralSettings`, which calls `InitializeLoaderSync`, starts the loaded subsystems, and deinitializes the active loader. Manager-level `automaticLoading`/`automaticRunning` stay false, matching the values `XRGeneralSettings.InitXRSDK` sets itself at runtime. This prevents an unused/uninitialized Android manager asset from attempting `StopSubsystems` in its own `OnDisable` (or duplicate deinitialization in `OnDestroy`) when Unity unloads it. It does not disable XR startup on the Quest, remove providers, or change gameplay locomotion. Configure Android and build validation preserve this ownership.

References: [XRGeneralSettings source](https://github.com/needle-mirror/com.unity.xr.management/blob/master/Runtime/XRGeneralSettings.cs) and [XRManagerSettings source](https://github.com/needle-mirror/com.unity.xr.management/blob/master/Runtime/XRManagerSettings.cs). `python Tools/Validation/check_xr_lifecycle.py` checks the target settings, setup/validation consistency, unchanged OpenXR features/packages and absence of competing gameplay lifecycle calls. Actual Unity Play/Stop and headset startup/shutdown still require editor/device testing. Stop Play Mode and reload Unity after pulling so already-loaded settings assets are refreshed.


### Optional research collection (Phase 1)

The `research/phase1-data-collection` branch adds disabled-by-default, local egocentric scene-frame and gameplay-event recording. See [Research/README.md](Research/README.md) for Inspector configuration, desktop/Quest controls, privacy/rendering scope, file export and testing; [DATA_SCHEMA.md](Research/DATA_SCHEMA.md) defines synchronization and records, and [DEVELOPMENT_TIMELINE.md](Research/DEVELOPMENT_TIMELINE.md) separates actual development/checks from unperformed device tests and experiments. No hint model or experimental result is claimed.
