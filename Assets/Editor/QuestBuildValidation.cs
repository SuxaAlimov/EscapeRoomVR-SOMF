using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
using UnityEngine.XR.OpenXR;

// Run on every Android build, including builds started outside our menu.
public class QuestBuildValidation : IPreprocessBuildWithReport, IProcessSceneWithReport
{
    public int callbackOrder => 100;
    public void OnPreprocessBuild(BuildReport report)
    {
        if(report.summary.platform==BuildTarget.Android)Validate();
    }
    [MenuItem("Escape Room/Quest/Validate demo setup")]
    public static void Validate()
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            Fail("Install Android Build Support, Android SDK & NDK Tools and OpenJDK for Unity 6000.6.6f1 in Unity Hub.");
        string player=File.ReadAllText("ProjectSettings/ProjectSettings.asset");
        if(!Regex.IsMatch(player,@"(?m)^\s*activeInputHandler: 1\s*$"))
            Fail("Set Active Input Handling to Input System Package (New), then restart Unity.");
        if(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)!=ScriptingImplementation.IL2CPP)
            Fail("Android requires IL2CPP. Run Escape Room > Quest > 1. Configure Android.");
        if(PlayerSettings.Android.targetArchitectures!=AndroidArchitecture.ARM64)
            Fail("Select ARM64 only for the Quest build.");
        if((int)PlayerSettings.Android.minSdkVersion<29)Fail("Android minimum API must be 29 or newer.");
        var apis=PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        if(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) || apis.Length!=1 || apis[0]!=UnityEngine.Rendering.GraphicsDeviceType.Vulkan)
            Fail("Use the configured Vulkan graphics API for Quest.");
        var perTarget=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
        XRGeneralSettings general=perTarget!=null?perTarget.SettingsForBuildTarget(BuildTargetGroup.Android):null;
        if(general==null || general.Manager==null || !general.InitManagerOnStart || !general.Manager.automaticLoading || !general.Manager.automaticRunning
            || !general.Manager.activeLoaders.Any(loader=>loader!=null && loader.GetType().Name=="OpenXRLoader"))
            Fail("Android OpenXR initialization is missing. Run Configure Android.");
        OpenXRSettings settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if(settings==null || settings.renderMode!=OpenXRSettings.RenderMode.SinglePassInstanced)
            Fail("Android OpenXR must use Single Pass Instanced rendering.");
        var features=new SerializedObject(settings).FindProperty("features");
        foreach(string name in new[]{"MetaQuestFeature","OculusTouchControllerProfile","MetaQuestTouchPlusControllerProfile","MetaQuestTouchProControllerProfile"})
        {
            bool found=false;
            for(int i=0;i<features.arraySize;i++)
            {
                var feature=features.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.XR.OpenXR.Features.OpenXRFeature;
                if(feature!=null && feature.enabled && feature.GetType().Name==name)found=true;
            }
            if(!found)Fail("Enable Android OpenXR feature: "+name);
        }
        if(!EditorBuildSettings.scenes.Any(scene=>scene.enabled && scene.path==QuestBuildSetup.ScenePath))
            Fail("The main Slendrina scene is missing from the build.");
        string main=File.ReadAllText(QuestBuildSetup.ScenePath);
        // Unity can clear m_EditorClassIdentifier on save, and Windows uses CRLF.
        // The serialized MonoScript GUID identifies the actual component in both cases.
        foreach(string required in new[]{"QuestPlayerRig","QuestAimPointer","PlayerInteraction","ForestEnding","GameMenu","VRHudLayout","VRComfort"})
        {
            string scriptGuid=AssetDatabase.AssetPathToGUID("Assets/Scripts/"+required+".cs");
            if(string.IsNullOrEmpty(scriptGuid) || !Regex.IsMatch(main,
                @"(?m)^[ \t]*m_Script:[ \t]*\{[^}\r\n]*\bguid:[ \t]*"+Regex.Escape(scriptGuid)+@"[ \t]*[,}]"))
                Fail("Missing scene component: "+required);
        }
        ForestChildValidation.Validate();
        Debug.Log("Quest demo setup validated: ARM64 / IL2CPP / Vulkan / OpenXR / Touch profiles. Hardware gameplay and frame rate still require a headset test.");
    }
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene,BuildReport report)
    {
        if(report==null || report.summary.platform!=BuildTarget.Android || scene.path!=QuestBuildSetup.ScenePath)return;
        var roots=scene.GetRootGameObjects();
        QuestPlayerRig rig=roots.SelectMany(root=>root.GetComponentsInChildren<QuestPlayerRig>(true)).FirstOrDefault();
        if(rig==null || rig.xrOrigin==null || rig.xrOrigin.Camera==null || rig.xrOrigin.CameraFloorOffsetObject==null)
            Fail("Assign the XR Origin, its tracked camera and Camera Offset on the player.");
        VRHudLayout hud=rig.GetComponent<VRHudLayout>();VRComfort comfort=rig.GetComponent<VRComfort>();
        if(hud==null || hud.overlayMaterial==null || hud.textOverlayShader==null || comfort==null || comfort.maskMaterial==null)
            Fail("Assign the VR HUD text/graphic overlay and comfort mask materials.");
        if(rig.moveSpeed<2.5f || rig.moveSpeed>3.5f || rig.sprintSpeed<=rig.moveSpeed || rig.jumpHeight<=0 || rig.smoothTurnSpeed<20 || rig.smoothTurnSpeed>75)
            Fail("Set the updated Quest walk/sprint/jump settings before building.");
        var tracking=rig.xrOrigin.Camera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        if(tracking==null || !tracking.enabled)Fail("The XR camera requires an enabled Tracked Pose Driver.");
        QuestKeyFlow quest=rig.GetComponent<QuestKeyFlow>();
        if(quest==null || quest.wallPoints==null || quest.hidingPoints==null
            || quest.wallPoints.Where(point=>point!=null).Distinct().Count()<3
            || quest.hidingPoints.Where(point=>point!=null).Distinct().Count()<6)
            Fail("Assign at least three distinct wall anchors and six cache anchors for the key quest.");
        if(quest.fragmentPaintings==null || quest.fragmentPaintings.Where(picture=>picture!=null).Distinct().Count()<2
            || quest.fragmentPaintings.Any(picture=>picture==null || picture.name=="Painting_Frame"))
            Fail("Assign at least two fragment paintings outside Room 1.");
        QuestAimPointer pointer=rig.GetComponent<QuestAimPointer>();
        ForestEnding ending=rig.GetComponent<ForestEnding>();
        if(pointer==null || pointer.material==null || ending==null || ending.weatherParticleMaterial==null || ending.outdoorOrigin==null)
            Fail("Assign the Quest pointer and rain materials so their stereo shader is included in the APK.");
    }
    private static void Fail(string message){throw new BuildFailedException("Quest demo: "+message);}
}
