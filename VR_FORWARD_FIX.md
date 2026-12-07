# Quest forward movement and first-minute scare gate

Movement now defaults to the headset's horizontal heading. Tilting or lowering the left controller no longer steers the default walking direction. The first launch of this update migrates old movement-direction preferences to HEAD once; subsequent changes in Settings are preserved. Controller-relative movement remains available, with a headset-heading fallback when the controller points nearly vertically. Looking straight down keeps the last stable horizontal heading.

PlayerInteraction reads left-stick movement and right-stick turning through both Unity XR features and explicitly enabled Input System XRController primary2DAxis/thumbstick bindings. It selects the stronger complete vector rather than adding the two inputs. Existing movement speed, sprint, jump, collision capsule and camera tracking remain in place. Paused/suspended input still becomes zero. Aliases distinguish UnityEngine.XR.CommonUsages/InputDevice from Input System names.

Slenderman uses one active-gameplay clock for initial delay and repeat cooldowns. Every trigger, including leaving a hiding place, is gated until 60 active seconds. The normal first scheduled appearance is randomized between 60 and 75 seconds. A new scene/restart creates a new clock. This is a timing restriction; the starting room is not permanently excluded after the first minute.

## Verification

`python Tools/Validation/check_vr_movement_and_scare_delay.py` checks horizontal movement scenarios, binding/handedness and lifecycle wiring, migrated defaults, and the shared startup guard against pause/cutscene/focus scenarios. These are offline checks, not a headset input test.

In Unity, compile and build a new APK. Install it over the old version on Quest (a GitHub pull alone does not update the installed app). Start a new game and press the left stick forward with the left controller level, pointed down and held sideways; verify forward, back and strafing, sprint, jump and turning. Test walking after hiding and after pausing. During the first minute, enter/exit a wardrobe and wait in the menu: no Slenderman appearance should occur. Then play past one active minute and verify normal appearances resume.

Unity, APK compilation and physical Quest testing are unavailable in this workspace.
