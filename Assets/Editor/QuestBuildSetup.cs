using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
#if !ENABLE_INPUT_SYSTEM
        throw new InvalidOperationException("Enable Input System Package (New) in Player Settings > Active Input Handling and restart Unity.");
#endif
        var target = NamedBuildTarget.Android;
        AppBrandingSetup.Configure();
        PlayerSettings.SetApplicationIdentifier(target,"com.somf.escaperoomvr");
        EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
        PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // Desktop now uses the Input System too; Android no longer needs unsupported Both mode.
        var mobile=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if(mobile==null)throw new InvalidOperationException("Missing mobile rendering pipeline.");
        mobile.msaaSampleCount=2;mobile.renderScale=.9f;mobile.supportsHDR=false;mobile.shadowDistance=22f;
        EditorUtility.SetDirty(mobile);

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
        // XRGeneralSettings.InitManagerOnStart owns initialization/start/stop.
        // Inactive target managers must not also run OnDisable/OnDestroy teardown.
        manager.automaticLoading = false;
        manager.automaticRunning = false;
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
    public static void BuildApk() => Build(false);

    [MenuItem("Escape Room/Quest/3. Build and Run on USB Quest")]
    public static void BuildAndRun() => Build(true);

    private static void Build(bool run)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Select Android in File > Build Profiles first (Android Build Support is required).");
        Configure();
        QuestBuildValidation.Validate();
        Directory.CreateDirectory("Builds/Quest");
        EditorUserBuildSettings.buildAppBundle = false;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            target = BuildTarget.Android,
            locationPathName = "Builds/Quest/EscapeRoom.apk",
            options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            string[] errors=report.steps.SelectMany(step=>step.messages)
                .Where(message=>message.type==LogType.Error || message.type==LogType.Exception || message.type==LogType.Assert)
                .Select(message=>message.content).Where(message=>!string.IsNullOrWhiteSpace(message)).Distinct().ToArray();
            string path=Path.GetFullPath("Builds/Quest/LastBuildErrors.txt");
            string details=errors.Length>0?string.Join("\n\n",errors):"Unity did not include a root error in BuildReport. Check the first red Console entry and Editor.log.";
            try{File.WriteAllText(path,details);}
            catch(Exception error){Debug.LogWarning("Could not save the build error report: "+error.Message);}
            throw new BuildFailedException("Quest APK build "+report.summary.result+".\n"+details+"\nBuild error report: "+path);
        }
        if(!Application.isBatchMode)EditorUtility.RevealInFinder("Builds/Quest/EscapeRoom.apk");
    }
}
