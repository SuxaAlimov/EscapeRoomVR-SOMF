using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// This is editor setup only. Android/Quest keeps its own Mobile quality pipeline.
[InitializeOnLoad]
public class MacProjectSetup : EditorWindow
{
    private const string ModelPath="Assets/Models/Slendrina/Slendrina (merge).fbx";
    private const string ModelGuid="2b542a463db2aa44195f1311fcbbd74c";
    private const string PipelinePath="Assets/Settings/PC_RPAsset.asset";
    private const string SessionKey="EscapeRoom.MacWelcomeShown";

    static MacProjectSetup()
    {
        EditorApplication.delayCall+=ShowOnMac;
    }
    private static void ShowOnMac()
    {
        if(Application.platform!=RuntimePlatform.OSXEditor || Application.isBatchMode || SessionState.GetBool(SessionKey,false))return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating)
        {EditorApplication.delayCall+=ShowOnMac;return;}
        SessionState.SetBool(SessionKey,true);
        ShowWindow();
    }
    [MenuItem("Escape Room/Open updated game")]
    public static void ShowWindow()
    {
        MacProjectSetup window=GetWindow<MacProjectSetup>();
        window.titleContent=new GUIContent("Escape Room — запуск");
        window.minSize=new Vector2(530,380);window.Show();
    }
    private void OnGUI()
    {
        GUILayout.Space(12);
        GUILayout.Label("Escape Room — актуальная версия",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Здесь собраны все изменения игры. Кнопка ниже открывает основную сцену из корня Assets вместе с материалами и моделью Slendrina.",MessageType.Info);
        GUILayout.Label("Открытая папка проекта:",EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(Path.GetFullPath("."),EditorStyles.textField,GUILayout.Height(38));
        GUILayout.Label("Unity: "+Application.unityVersion+"   |   Версия проекта: 6000.6.6f1");
        GUILayout.Space(8);
        string problem;
        bool ready=CheckAssets(out problem);
        EditorGUILayout.HelpBox(ready?"Основная сцена, модель и графика URP найдены.":problem,ready?MessageType.Info:MessageType.Warning);
        using(new EditorGUI.DisabledScope(!ready || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if(GUILayout.Button("Открыть актуальную игру",GUILayout.Height(40)))OpenUpdatedScene();
            if(GUILayout.Button("Настроить графику Mac и открыть игру",GUILayout.Height(30)))ConfigureAndOpen();
        }
        GUILayout.Space(8);
        EditorGUILayout.HelpBox("Игра запускается верхней кнопкой ▶ Play. Переносить отдельный .unity-файл в Scenes не требуется: сцена использует остальные файлы этого проекта.",MessageType.None);
        if(GUILayout.Button("Показать папку проекта"))EditorUtility.RevealInFinder(Path.GetFullPath("Assets"));
    }
    private static bool CheckAssets(out string problem)
    {
        if(!File.Exists(QuestBuildSetup.ScenePath))
        {problem="Не найдена актуальная сцена. Загрузите полный проект, включая Assets, Packages и ProjectSettings.";return false;}
        if(!File.Exists(ModelPath) || AssetDatabase.AssetPathToGUID(ModelPath)!=ModelGuid)
        {problem="Отсутствует модель Slendrina или её исходный .meta. Нужна полная копия проекта с GitHub.";return false;}
        if(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath)==null)
        {problem="Модель Slendrina ещё не импортирована. Дождитесь импорта и проверьте Console.";return false;}
        if(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath)==null)
        {problem="Не найден PC_RPAsset. Дождитесь установки пакета Universal RP или загрузите полный проект.";return false;}
        problem=null;return true;
    }
    private static void OpenUpdatedScene()
    {
        string problem;
        if(!CheckAssets(out problem)){EditorUtility.DisplayDialog("Escape Room",problem,"OK");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(QuestBuildSetup.ScenePath,OpenSceneMode.Single);
        Selection.activeObject=null;
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    [MenuItem("Escape Room/Mac/Configure graphics and open game")]
    public static void ConfigureAndOpen()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        string problem;
        if(!CheckAssets(out problem)){EditorUtility.DisplayDialog("Escape Room",problem,"OK");return;}
        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        int quality=Array.IndexOf(QualitySettings.names,"PC");
        if(quality>=0)QualitySettings.SetQualityLevel(quality,true);
        GraphicsSettings.defaultRenderPipeline=pipeline;
        QualitySettings.renderPipeline=pipeline;
        AssetDatabase.SaveAssets();
        OpenUpdatedScene();
    }
}
