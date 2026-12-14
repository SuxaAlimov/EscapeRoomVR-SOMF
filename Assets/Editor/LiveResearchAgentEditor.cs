using UnityEditor;
using UnityEngine;
using EscapeRoom.Research;
using System.IO;

public static class LiveResearchAgentEditor
{
    private const string SettingsPath="Assets/Resources/LiveResearchAgentSettings.asset";
    [MenuItem("Escape Room/Research/Live Agent/1. Enable desktop assistant")]
    public static void Enable()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Exit Play Mode before enabling the live assistant.");return;}
        var settings=AssetDatabase.LoadAssetAtPath<LiveResearchAgentSettings>(SettingsPath);
        if(settings==null)
        {
            settings=ScriptableObject.CreateInstance<LiveResearchAgentSettings>();
            AssetDatabase.CreateAsset(settings,SettingsPath);
        }
        var recording=Resources.Load<ResearchRecordingSettings>("ResearchRecordingSettings");
        if(recording==null){Debug.LogError("ResearchRecordingSettings asset is missing.");return;}
        Undo.RecordObject(settings,"Enable live research assistant");
        Undo.RecordObject(recording,"Enable live research recording");
        settings.liveAgentEnabled=true;
        recording.recordingEnabled=true;recording.startAutomaticallyOnGameplay=true;
        recording.framesPerSecond=1;
        EditorUtility.SetDirty(settings);EditorUtility.SetDirty(recording);AssetDatabase.SaveAssets();
        Selection.activeObject=settings;
        Debug.Log("Live desktop assistant enabled. Run the Python command from menu 2, then enter Play Mode and start gameplay.");
    }
    [MenuItem("Escape Room/Research/Live Agent/2. Copy Python launch command")]
    public static void CopyCommand()
    {
        var settings=AssetDatabase.LoadAssetAtPath<LiveResearchAgentSettings>(SettingsPath);
        int port=settings!=null?settings.serverPort:8765;
        string script=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Research","live_agent_server.py");
        string root=Path.Combine(Application.persistentDataPath,"ResearchData");
        string python=Path.Combine(Directory.GetParent(Application.dataPath).FullName,".venv-research","Scripts","python.exe");
        string command="& \""+python+"\" \""+script+"\" --root \""+root+"\" --port "+port;
        GUIUtility.systemCopyBuffer=command;
        Debug.Log("Paste this command into Windows PowerShell with the research Python environment activated:\n"+command);
    }
    [MenuItem("Escape Room/Research/Live Agent/3. Open live logs")]
    public static void Logs()
    {
        string path=Path.Combine(Application.persistentDataPath,"ResearchData","LiveAgent");
        Directory.CreateDirectory(path);EditorUtility.RevealInFinder(path);
    }
    [MenuItem("Escape Room/Research/Live Agent/Disable desktop assistant")]
    public static void Disable()
    {
        var settings=AssetDatabase.LoadAssetAtPath<LiveResearchAgentSettings>(SettingsPath);
        if(settings==null)return;
        Undo.RecordObject(settings,"Disable live research assistant");settings.liveAgentEnabled=false;
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
        Debug.Log("Live assistant disabled. Recording has its own separate switch.");
    }
}
