# Dark interior bake for Quest

Prepared on **1 December 2026** on `performance/quest-baked-lighting`. This is an explicit Unity authoring workflow, not pre-generated lightmaps. Unity Editor and a headset are unavailable in the cloud workspace. No bake, APK build, lighting appearance, FPS improvement or reduction in sickness is claimed here.

## What the audit found

- The main scene contains 37 authored lights: an enabled directional light, a disabled flashlight and 35 disabled fixed room/corridor/cellar/stair lamps. Most room lights were already off: baking them does not automatically remove an existing realtime cost.
- The directional light is realtime with shadows. The workflow changes this fixed house light to Baked. Runtime forest moonlight, lightning, car headlights, interactable glows and encounters remain realtime.
- Only 189 objects had the Contribute GI static flag. Additional walls/ceilings needed deliberate selection and non-overlapping secondary UVs.
- `InteriorFloorGeometry` used to replace floor meshes in Awake. The preparation pass enables preservation of the native floor assets so baked UV2/static-batch geometry survive at runtime. Legacy/unprepared scenes retain the original fallback.
- The upper floor already performs runtime batching. It now avoids combining again when Unity's build-time static batching is present.
- Existing room reflection cubemaps are prepared assets, not realtime captures. Keep that system; refresh after checking the new lightmaps if reflections look inconsistent.

## Apply in Unity

1. Pull/check out `performance/quest-baked-lighting`. Preserve local scene changes before switching branches. Stop Play mode and wait for script import/compilation.
2. Select Android as the build target **before** baking. Open the authoritative scene `Assets/Escape ROOM BEGINING SLENDRINA.unity`; save local changes. Keep the game scene loaded when validating/building so the authoring signature can be checked before Unity makes build-scene copies.
3. For a performance test or exhibition APK, turn **Recording Enabled off** in `Assets/Resources/ResearchRecordingSettings.asset`. The developer intentionally enabled it on the research branch; this workflow does not overwrite that preference.
4. Choose **Escape Room → Lighting → 1. Prepare dark interior bake**. The selected `Interior_Baked_Lighting` object exposes the profile. Preparation creates persistent local UV mesh assets and a LightingSettings asset. It does not generate lighting or change controller preferences.
5. Defaults are **8 texels/unit, 1024 maximum atlas size, non-directional compressed maps**, low sample counts, two bounces, realtime GI off, Progressive CPU. The maximum atlas size is per texture, not a guarantee of one texture. Check the actual atlas count and texture memory after the bake.
6. Walls, floors, ceilings, stairs and a curated set of fixed downstairs furniture contribute GI. Animated/interactive ancestors, rigidbodies, doors, movable paintings, hiding spots, telephone, piano, pickups and transparent/custom-shader surfaces are excluded. Runtime-generated props/forest are not silently baked. Light Probes supply indirect illumination to movable objects.
7. The 35 original fixed lamps keep their old enabled/intensity values. Separate **Baked-only fills** use their positions/ranges and a low intensity of **0.12**. This introduces a controllable dim base instead of turning the original bright ceiling lamps back on. It changes appearance and needs an in-headset check. It is not an exact match to the old ambient-only render.
8. Save the scene and keep **only the game scene loaded** (save/close any additively opened scenes). Choose **Lighting → 2. Bake lighting**. The tool uses the parameterless `Lightmapping.BakeAsync()` supported by the project's Unity installation. Wait for Unity's progress to finish. Do not start Play, edit geometry, switch scenes, or recompile scripts during the bake. A completion callback records a signature/date and saves the scene. A canceled/failed start is not marked complete.
9. Choose **Lighting → 3. Validate baked scene**. It checks persistent UVs, floor preservation, lightmap assets/assignments, probe data and the prepared configuration. Before builds, the original scenes receive the same strict checks; a closed source scene is temporarily opened additively and then closed without saving over it. The previous active scene is restored. Build-scene copies are checked only for completed-bake records, surface/mesh references, non-empty geometry, the lightmap vertex channel and runtime floor preservation. They must not be rejected for transient meshes, stripped editor static flags, changed object IDs, or the editor's global lightmap state.
10. If too dark, select `Interior_Baked_Lighting`, raise **Fill Intensity** slightly, for example from 0.12 to 0.16, and repeat Prepare → Bake → Validate. If too bright, reduce it. Changing the Inspector field alone does not update the Baked-only lights/maps. Avoid restoring the old bright realtime lamps just to compensate for an incorrect bake.
11. If the floor reflections no longer match, use the existing **Escape Room → Refresh floor reflections in Unity**, then inspect again. If changing materials/geometry/settings after this, rebake and validate. Re-save and revalidate if the reflection update changes a bake dependency.
12. Build the APK using the existing Quest menu. Keep generated **LightingData**, lightmap textures, probe data, `.lighting` asset, prepared mesh assets and the saved scene together. Do not delete generated lighting folders or transfer only script files. Commit/export these Unity-generated assets from your computer after a successful visual test; the cloud commit does not contain fabricated bake outputs.

No bake or scene mutation runs automatically on import. Original scenes are unchanged until the explicit Prepare command is used. Undo covers the scene preparation; generated persistent assets may remain on disk after Undo. For a complete rollback, restore the scene and relevant generated assets together from the pre-bake Git state. Do not clear lighting assets while expecting the scene to retain a completed bake.

If an older version fails during `OnProcessScene` with “missing persistent UV2/static flags on Floor_Room1”, update the performance branch. That check incorrectly required a build-converted mesh to remain an editor asset. The fix retains strict source-scene validation and accepts valid transient build meshes; it does not disable bake validation or recreate the floor. A completed, unchanged source bake can be reused. Quest build failures now include the underlying BuildReport error messages and write `Builds/Quest/LastBuildErrors.txt` locally instead of reporting only a generic failure.

The older `InteriorFloorValidation` also required every export mesh to have unit local bounds and exactly 36 indices. Build batching can legitimately change both. Those strict shape checks now run on the original scene before conversion. Export/play-mode scene copies use the recorded 189 floor references, non-empty vertex data, available base/lightmap UV channels, solid box collision and the existing reflection-probe checks. Validation no longer repairs or swaps meshes during export, and delayed auto-repair is suppressed while a player build is running. A real missing floor, missing UV channel or collider still fails validation.

## Desktop / Quest checks

Run before/after on the same headset, refresh rate, route and graphics settings, with research recording disabled in both builds. Measure CPU/GPU frame time and missed frames using the available Unity/Quest profiling tools; a desktop Game view or average FPS alone is insufficient. At 72 Hz the frame budget is approximately **13.9 ms**; at 90 Hz it is **11.1 ms**. Keep the refresh rate consistent when comparing. This project requests 72 FPS; that request is not proof of the headset's actual refresh rate.

- Both house floors, stairs and basement: no black/missing/pink geometry, light leaks or excessive brightness. Check with flashlight off and on.
- Open/close doors and hide/exit twice. No frozen doors, duplicate shadows baked from moving props or broken navigation.
- Walk through moving characters with lighting visible: Light Probes should not make them glaringly bright or invisible. Inspect generated probe positions near walls/low ceilings and adjust/rebake if they lie inside geometry; the initial floor-based grid is a starting layout.
- Phone, piano, portraits, death/restart, main-menu storm and outdoor transition still work. Dynamic lights and weather must respond to scripts.
- Check lightmap count/texture memory, startup time and sustained play, including the forest/vehicle section. A bake of the house does not optimize duplicated forest geometry or all particle/transparent effects.
- Bake may help if uneven frame times cause discomfort. It does not fix artificial smooth turning, forced camera animation, acceleration or tracking problems. Retain the existing turn/vignette preferences and test individual comfort. Do not promise that sickness is eliminated.

## Banner requested for the exam

The banner is a separate **A4 or A3 printed poster**, not an in-game UI and not a video thumbnail. It must have the app name, a short explanation and a large central screenshot. Suggested English wording (confirm the final display name):

**Escape Room: Slendrina**

*A VR horror escape game*

Explore the haunted house. Collect ten key fragments. Find your way out.

Place a clear actual gameplay screenshot in the centre, occupying most of the poster. A small “Meta Quest · Unity” footer is optional. Use a clean frame without Unity Editor/debug panels; avoid a screenshot so dark that visitors cannot see the game. The poster can be designed after the bake appearance is approved and a screenshot is selected. No banner or measured performance result is claimed completed by this tooling change.

## Verification performed in the cloud

C# syntax/local-scope checks, source/API signature review against Unity 6 public reference code, scene/light inventory and a floor-preservation control-flow regression using explicit test facades. These are not compilation against actual Unity 6000.6 assemblies, native UV unwrapping, GI baking, APK execution or Quest performance measurements. Perform the Unity steps above before calling the bake complete.
