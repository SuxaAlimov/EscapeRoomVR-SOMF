using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// AssetDatabase creates the real native Mesh IDs on this Unity installation.
// The committed scenes retain built-in cubes even before this authoring pass runs.
[InitializeOnLoad]
public static class InteriorFloorMeshRepair
{
    private const string Folder="Assets/EnvironmentDetails/InteriorFloors/NativeMeshes";
    static InteriorFloorMeshRepair()
    {
        EditorApplication.delayCall+=RepairActive;
        EditorSceneManager.sceneOpened+=OnSceneOpened;
        EditorApplication.playModeStateChanged+=OnPlayModeChanged;
    }
    private static void OnSceneOpened(Scene scene,OpenSceneMode mode){EditorApplication.delayCall+=RepairActive;}
    private static void OnPlayModeChanged(PlayModeStateChange state)
    {if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=RepairActive;}
    private static void RepairActive()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=RepairActive;return;}
        Scene scene=SceneManager.GetActiveScene();
        if(scene.IsValid() && scene.isLoaded && scene.name=="Escape ROOM BEGINING SLENDRINA")Repair(scene,true);
    }
    [MenuItem("Escape Room/Repair interior floor meshes")]
    public static void RepairCurrent(){Repair(SceneManager.GetActiveScene(),true);}
    public static void Repair(Scene scene,bool createNativeAssets)
    {
        Material material=AssetDatabase.LoadAssetAtPath<Material>("Assets/EnvironmentDetails/HauntedFloor.mat");
        if(material==null)return;
        MeshFilter[] floors=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MeshRenderer>(true))
            .Where(renderer=>renderer.sharedMaterial==material && renderer.name!="Escape_Finish")
            .Select(renderer=>renderer.GetComponent<MeshFilter>()).Where(filter=>filter!=null).ToArray();
        if(floors.Length==0)return;
        Mesh cube=InteriorFloorGeometry.GetBuiltinCube();bool changed=false;
        if(createNativeAssets && !AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/EnvironmentDetails/InteriorFloors","NativeMeshes");
        foreach(MeshFilter floor in floors)
        {
            if(!createNativeAssets)
            {
                if(floor.sharedMesh==null){floor.sharedMesh=cube;changed=true;}
                continue;
            }
            string key=GlobalObjectId.GetGlobalObjectIdSlow(floor).targetObjectId.ToString();
            string path=Folder+"/Surface_"+key+".asset";
            Mesh generated=InteriorFloorGeometry.BuildSurface(cube,floor.transform);
            Mesh asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset==null){AssetDatabase.CreateAsset(generated,path);asset=generated;}
            else
            {
                if(!SameUVs(asset,generated)){EditorUtility.CopySerialized(generated,asset);EditorUtility.SetDirty(asset);}
                Object.DestroyImmediate(generated);
            }
            AssetDatabase.SaveAssetIfDirty(asset);
            if(floor.sharedMesh!=asset){floor.sharedMesh=asset;EditorUtility.SetDirty(floor);changed=true;}
        }
        InteriorFloorGeometry geometry=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<InteriorFloorGeometry>(true)).FirstOrDefault();
        if(geometry==null)
        {
            GameObject owner=scene.GetRootGameObjects().FirstOrDefault(root=>root.name=="Interior_Floor_Reflections");
            if(owner==null){owner=new GameObject("Interior_Floor_Geometry");SceneManager.MoveGameObjectToScene(owner,scene);}
            geometry=owner.AddComponent<InteriorFloorGeometry>();changed=true;
        }
        if(geometry.floors==null || !geometry.floors.SequenceEqual(floors)){geometry.floors=floors;EditorUtility.SetDirty(geometry);changed=true;}
        if(createNativeAssets)
        {
            if(changed)EditorSceneManager.MarkSceneDirty(scene);
        }
    }
    private static bool SameUVs(Mesh first,Mesh second)
    {
        if(!first.isReadable || first.vertexCount!=second.vertexCount)return false;
        Vector2[] a=first.uv,b=second.uv,c=first.uv2,d=second.uv2;
        if(a.Length!=b.Length || c.Length!=d.Length)return false;
        for(int i=0;i<a.Length;i++)if((a[i]-b[i]).sqrMagnitude>1e-10f)return false;
        for(int i=0;i<c.Length;i++)if((c[i]-d[i]).sqrMagnitude>1e-10f)return false;
        return true;
    }
}
