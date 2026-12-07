using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Verify actual imported references as well as serialized YAML before shipping another APK.
public class PianoEventBuildValidation : IProcessSceneWithReport
{
    public int callbackOrder => 110;
    public void OnProcessScene(Scene scene,BuildReport report)
    {
        if(report!=null && scene.path==QuestBuildSetup.ScenePath)Check(scene);
    }
    [MenuItem("Escape Room/Validate piano and forest events")]
    private static void ValidateActive()
    {
        Scene scene=SceneManager.GetActiveScene();
        if(scene.path!=QuestBuildSetup.ScenePath && scene.path!="Assets/Escape ROOM BEGINING SLENDRINA.unity")
            throw new BuildFailedException("Open the updated Slendrina scene first.");
        Check(scene);Debug.Log("Piano/forest references validated. Play the complete encounter and both forest outcomes before presenting the Quest demo.");
    }
    private static void Check(Scene scene)
    {
        PianoMemoryDream.ValidateAssets();
        var roots=scene.GetRootGameObjects();
        var pianos=roots.SelectMany(root=>root.GetComponentsInChildren<PianoHaunting>(true)).ToArray();
        if(pianos.Length!=1)Fail("Expected one haunted piano in LivingRoom.");
        PianoHaunting piano=pianos[0];
        if(piano.melody==null || piano.melody.length<60 || piano.melody.length>61)Fail("The full supplied piano recording is missing.");
        if(piano.crying==null || piano.keyScore==null || piano.flameMaterial==null || piano.ghost==null || piano.apparitionSpot==null || piano.flashlightSpot==null)
            Fail("Piano music, sobbing, score, flame, ghost or marker reference is missing.");
        if(piano.keys==null || piano.keys.Length!=61 || piano.keys.Any(key=>key==null) || piano.keys.Distinct().Count()!=61)
            Fail("Piano requires 61 different key pivots.");
        if(piano.candles==null || piano.candles.Length!=2 || piano.candles.Any(candle=>candle==null))Fail("Both piano candles must be assigned.");
        ExitCorridorScare exit=roots.SelectMany(root=>root.GetComponentsInChildren<ExitCorridorScare>(true)).FirstOrDefault();
        if(exit==null || exit.flybyScream==null || exit.rightDoorCorner==null || exit.leftDoorCorner==null || exit.lookPoint==null)
            Fail("Assign the exit ghost's right/left doorway corners, look marker and scream in the updated scene.");
        ForestPursuit pursuit=roots.SelectMany(root=>root.GetComponentsInChildren<ForestPursuit>(true)).FirstOrDefault();
        if(pursuit==null || pursuit.fireMaterial==null || pursuit.lightningMaterial==null || pursuit.fireCrackle==null || pursuit.heroGrowthLine==null)
            Fail("Forest lightning, burning or hero-voice references are missing.");
    }
    private static void Fail(string reason){throw new BuildFailedException("Piano/forest setup: "+reason);}
}
