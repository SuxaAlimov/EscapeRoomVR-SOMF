using UnityEditor;
using UnityEngine;
using EscapeRoom.Research;

public static class ResearchRecordingEditor
{
    [MenuItem("Escape Room/Research/Select recording settings")]
    public static void Settings()
    {
        Selection.activeObject=Resources.Load<ResearchRecordingSettings>("ResearchRecordingSettings");
        if(Selection.activeObject!=null)EditorGUIUtility.PingObject(Selection.activeObject);
    }
    [MenuItem("Escape Room/Research/Start recording (Play Mode)")]
    public static void StartRecording()
    {
        if(!EditorApplication.isPlaying){Debug.LogWarning("Enter Play Mode first; research recording is opt-in in its settings asset.");return;}
        if(!ResearchRecorder.ToolsEnabled){Debug.LogWarning("Enable Recording Enabled on the research settings asset first.");return;}
        PlayerInteraction player=PlayerInteraction.Active;if(player==null){Debug.LogWarning("No active PlayerInteraction in this scene.");return;}
        ResearchRecorder.Attach(player);
        ResearchRecorder recorder=player.GetComponent<ResearchRecorder>();if(recorder!=null)recorder.StartRecording();
    }
    [MenuItem("Escape Room/Research/Stop recording (Play Mode)")]
    public static void StopRecording(){if(ResearchRecorder.Active!=null)ResearchRecorder.Active.StopRecording();}
}
