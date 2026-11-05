using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

public static class QuestBuildSetup
{
    public const string ScenePath = "Assets/Escape ROOM BEGINING SLENDRINA.unity";
    private const string XRPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
    private const string OpenXRPath = "Assets/XR/Settings/OpenXR Package Settings.asset";

    [MenuItem("Escape Room/Quest/1. Configure Android")]
    public static void Configure()
    {
        var target = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // Legacy Input remains available for desktop; Quest reads UnityEngine.XR devices.

        var perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XRPath);
        if (perTarget == null) throw new InvalidOperationException("Missing XR Management settings.");
        var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (general == null)
        {
            general = ScriptableObject.CreateInstance<XRGeneralSettings>();
            general.name = "Android Settings";
            AssetDatabase.AddObjectToAsset(general, perTarget);
            perTarget.SetSettingsForBuildTarget(BuildTargetGroup.Android, general);
        }
        var generalData = new SerializedObject(general);
        var managerProperty = generalData.FindProperty("m_Manager");
        var manager = managerProperty.objectReferenceValue as XRManagerSettings;
        if (manager == null)
        {
            manager = ScriptableObject.CreateInstance<XRManagerSettings>();
            manager.name = "Android Providers";
            AssetDatabase.AddObjectToAsset(manager, perTarget);
            managerProperty.objectReferenceValue = manager;
        }
        generalData.FindProperty("m_InitManagerOnStart").boolValue = true;
        generalData.ApplyModifiedPropertiesWithoutUndo();
        manager.automaticLoading = true;
        manager.automaticRunning = true;
        if (!XRPackageMetadataStore.AssignLoader(manager,
            "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android))
            throw new InvalidOperationException("Could not assign the Android OpenXR loader.");
        ConfigureOpenXR();

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(perTarget);
        AssetDatabase.SaveAssets();
        Debug.Log("Quest Android configured. Select Android in Build Profiles, run OpenXR Project Validation, then build the APK.");
    }

    private static void ConfigureOpenXR()
    {
        // Preserve desktop settings and store a separate Android settings instance.
        var package = AssetDatabase.LoadAssetAtPath<ScriptableObject>(OpenXRPath);
        if (package == null) throw new InvalidOperationException("Missing OpenXR package settings.");
        OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if (settings == null)
            throw new InvalidOperationException("Install Android Build Support in Unity Hub first.");
        settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
        var settingsData = new SerializedObject(settings);
        var features = settingsData.FindProperty("features");
        var types = TypeCache.GetTypesDerivedFrom<OpenXRFeature>();
        string[] controllerProfiles = { "OculusTouchControllerProfile",
            "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile" };
        Type quest = types.FirstOrDefault(t => t.Name == "MetaQuestFeature");
        if (quest == null) throw new InvalidOperationException("Meta Quest Support feature is missing from the OpenXR package.");
        foreach (Type type in types.Where(t => controllerProfiles.Contains(t.Name)).Concat(new[] { quest }))
        {
            OpenXRFeature feature = null;
            for (int i = 0; i < features.arraySize; i++)
            {
                var existing = features.GetArrayElementAtIndex(i).objectReferenceValue as OpenXRFeature;
                if (existing != null && existing.GetType() == type) feature = existing;
            }
            if (feature == null)
            {
                feature = (OpenXRFeature)ScriptableObject.CreateInstance(type);
                feature.name = type.Name + " Android";
                AssetDatabase.AddObjectToAsset(feature, package);
                int i = features.arraySize++;
                features.GetArrayElementAtIndex(i).objectReferenceValue = feature;
            }
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        settingsData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(package);
    }

    [MenuItem("Escape Room/Quest/2. Build APK")]
    public static void BuildApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Select Android in File > Build Profiles first (Android Build Support is required).");
        Configure();
        Directory.CreateDirectory("Builds/Quest");
        EditorUserBuildSettings.buildAppBundle = false;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = BuildTarget.Android,
            locationPathName = "Builds/Quest/EscapeRoom.apk",
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Quest APK build failed. Check the Unity Console.");
        EditorUtility.RevealInFinder("Builds/Quest/EscapeRoom.apk");
    }
}
