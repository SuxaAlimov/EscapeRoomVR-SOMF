# Escape Room: Slendrina — launcher icon

Prepared on 2 December 2026. Custom art uses a ghost portrait and golden key with no small lettering. It is an app/launcher icon, separate from the A4 exhibition poster and the game's intro background. The uploaded `432.1.zip` contained six entirely white RGB placeholders at 81, 108, 162, 216, 324 and 432 pixels; those dimensions match the adaptive resource sizes used here, but the blank images are not used as finished artwork.

## Apply in Unity

1. Pull `performance/quest-baked-lighting` and wait for import/compilation. Stop Play mode.
2. Choose **Escape Room → App → 1. Configure name and icons**. The existing name is set to **Escape Room: Slendrina**. This does not rename the project folder or change its Android application identifier.
3. The command configures the default icon and the Android legacy/round/adaptive slots exposed by the installed Android module. Adaptive layer 0 is an opaque dark burgundy **Background**; layer 1 is the transparent portrait/key **Foreground** with additional safe-area padding. Optional monochrome slots and non-square Android TV banners are left alone.
4. Choose **Escape Room → App → 2. Validate name and icons**. Inspect **Edit → Project Settings → Player → Android → Icon**, including adaptive previews. Check the face/key under circular and rounded masks; the generated padding is a starting layout, not an on-device appearance guarantee.
5. Build through **Escape Room → Quest → 2. Build APK**. The existing Configure Android command now also applies the icon settings before building. A standard Android build without that setup fails with a clear missing-icon message instead of silently retaining the Unity default.
6. Install the new APK on Quest and reopen its app library to check the name/icon. A previously installed APK will not change because source files were updated. Meta store/listing artwork is separate; this does not upload promotional images or configure a store listing.

For other platforms, running App/Configure also sets the default icon. Only Android has a new build-time branding check.

API reference: [Unity PlayerSettings.SetPlatformIcons](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SetPlatformIcons.html). The implementation queries the installed module's icon slots rather than hardcoding an Android SDK-specific icon-kind class.

## Assets and export

- `Assets/Branding/Slendrina/LauncherSource.png`: opaque square source artwork.
- `Assets/Branding/Slendrina/ForegroundSource.png`: transparent portrait/key source.
- `Assets/Branding/Slendrina/Generated/`: PNGs written by the Unity command. Includes all six reference sizes plus additional default/legacy sizes required by the current Unity installation. Each adaptive size has separate Background/Foreground files; legacy/round slots use a flattened opaque image.
- Source images are preserved. Only icon exports are resized/padded. All processing is editor-only; no per-frame work or texture creation is added to gameplay.

Source art was created using image-generation assistance. No logos, QR codes or claims of AI assistance inside the shipped game are added. Do not replace the generated foreground with a white square: transparency is needed to reveal the adaptive background.

## Verification scope

Source PNGs were decoded and checked for square dimensions; the foreground has actual alpha transparency and the flattened source is opaque. C# syntax/local-scope checks and a compile/control-flow check using explicit Unity API facades were performed. Icon APIs were checked against Unity's public source. This cloud environment has no Unity Editor/Android build tools or Quest: native PNG export, actual Unity compilation, APK packaging and launcher rendering still require the steps above. Generated size variants and ProjectSettings icon references are created on the user's computer when Configure is run; they are not fabricated in the cloud commit.

The voice attachment was processed locally with offline speech recognition. Recognition was incomplete/multilingual; no exact transcript or reliable full interpretation is claimed and the private audio is not added to Git.
