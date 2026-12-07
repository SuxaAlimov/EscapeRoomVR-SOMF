using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UpperFloorValidation : IProcessSceneWithReport
{
    public int callbackOrder=>20;
    [MenuItem("Escape Room/Validate second floor")]
    public static void ValidateCurrent()
    {
        Validate(SceneManager.GetActiveScene());
        Debug.Log("Upper floor structure validated: 9 rooms, 11 corridors, library stair opening. Enter Play mode to check the baked navigation.");
    }
    public void OnProcessScene(Scene scene,BuildReport report)
    {
        if(scene.name=="Escape ROOM BEGINING SLENDRINA")Validate(scene);
    }
    private static void Validate(Scene scene)
    {
        Transform[] all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        UpperFloorSetup setup=all.Select(t=>t.GetComponent<UpperFloorSetup>()).FirstOrDefault(c=>c!=null);
        if(setup==null || setup.structure==null)throw new BuildFailedException("Missing serialized second floor. Open the updated game scene.");
        Transform[] upper=setup.GetComponentsInChildren<Transform>(true);
        if(upper.Count(t=>Regex.IsMatch(t.name,@"^Upper_Room_\d+_(?!Patrol$)"))!=9 ||
            upper.Count(t=>Regex.IsMatch(t.name,@"^Upper_Corridor_\d+$"))!=11)
            throw new BuildFailedException("Second floor must contain nine rooms and eleven corridors");
        Transform opening=all.FirstOrDefault(t=>t.name=="Wall_Right_Back_Room6 (1)");
        if(opening!=null)throw new BuildFailedException("Remove the obsolete Long_Corridor_2 end cap from the updated scene");
        if(!upper.Any(t=>t.name=="Stair_Smooth_Collision_Ramp" && t.GetComponent<Collider>()!=null))
            throw new BuildFailedException("Second floor stairs have no smooth collision ramp");
        if(upper.Count(t=>t.GetComponent<DoorInteract>()!=null)!=9)
            throw new BuildFailedException("Second floor room doors are missing");
        if(Resources.Load<TextAsset>(ImportedChildVisual.ResourceName)==null || Resources.Load<Material>("OfficialChild/Body")==null)
            throw new BuildFailedException("Missing supplied Slendrina child model or material");
    }
}
