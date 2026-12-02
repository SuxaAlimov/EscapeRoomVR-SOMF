using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Explicit, local Unity authoring pass. Never auto-bakes or alters the scene on import/build.
[InitializeOnLoad]
public sealed class InteriorLightingBake : IProcessSceneWithReport, IPreprocessBuildWithReport
{
    private const string RootName="Interior_Baked_Lighting";
    private const string Folder="Assets/EnvironmentDetails/InteriorBake";
    private const string MeshFolder=Folder+"/Meshes";
    private const string SettingsPath=Folder+"/DarkInteriorLighting.lighting";
    private static Scene pendingScene;
    private static InteriorBakeProfile pendingProfile;
    public int callbackOrder=>100;

    static InteriorLightingBake()
    {Lightmapping.bakeCompleted+=BakeCompleted;Lightmapping.bakeCancelled+=()=>{pendingProfile=null;};}

    private static T[] All<T>(Scene scene) where T:Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    private static Scene Current()
    {
        Scene scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded ||
            scene.name!="Escape ROOM BEGINING SLENDRINA")
            throw new InvalidOperationException("Stop Play mode and open the Escape ROOM BEGINING SLENDRINA scene first.");
        if(Lightmapping.isRunning)throw new InvalidOperationException("Wait for the current bake to finish or cancel it first.");
        return scene;
    }
    private static bool DynamicAncestor(Transform transform)
    {
        for(Transform p=transform;p!=null;p=p.parent)
        {
            if(p.GetComponent<Rigidbody>()!=null)return true;
            foreach(MonoBehaviour behaviour in p.GetComponents<MonoBehaviour>())
            {
                if(behaviour==null)continue;
                string name=behaviour.GetType().Name;
                if(name=="DoorInteract" || name=="RedEscapeDoor" || name=="DoorChainLock" ||
                   name=="FallingPicture" || name=="HidingSpot" || name=="PlayerInteraction" ||
                   name=="GhostChase" || name=="HauntedPortrait" || name=="HauntedTelephone" ||
                   name=="PianoHaunting" || name.EndsWith("Pickup") || name=="PaperFragment")return true;
            }
        }
        return false;
    }
    internal static bool ArchitectureName(string n) =>
        n.StartsWith("Floor_") || n.StartsWith("Wall_") || n.StartsWith("Ceiling_") ||
        n=="Upper_Corridor_Floor" || n=="Upper_Corridor_Ceiling" || n=="Upper_Corridor_Wall" ||
        Regex.IsMatch(n,@"^Upper_Room\d+_[NESW]_Wall$") ||
        n=="Stair_Old_Tread" || n=="Stair_Tower_Side_Wall" || n=="Stair_Sloping_Ceiling" ||
        n=="Stair_Entry_Jamb" || n=="Stair_Entry_Lintel" || n=="Stair_Tower_Old_Support";

    private static bool FixedFurniture(Transform t)
    {
        string[] prefixes={"LivingRoom_OldDiningTable","LivingRoom_OldChair","Bedroom_AntiqueBed",
            "Bedroom_BedsideChest","Library_Bookcase_","Kitchen_OldCounter","Storage_OakCrates_",
            "Basement_Workbench","Abandoned_BrokenBench","Junction_OldSideboard"};
        for(Transform p=t;p!=null;p=p.parent)
            if(prefixes.Any(prefix=>p.name.StartsWith(prefix)))return true;
        return false;
    }
    private static bool Eligible(MeshRenderer r,bool furniture) =>
        r.enabled && r.gameObject.activeInHierarchy && !DynamicAncestor(r.transform) &&
        (ArchitectureName(r.name) || (furniture && FixedFurniture(r.transform))) &&
        r.GetComponent<MeshFilter>()!=null && r.GetComponent<MeshFilter>().sharedMesh!=null &&
        r.sharedMaterials.Length>0 && r.sharedMaterials.All(m=>m!=null && m.shader!=null &&
            m.shader.name=="Universal Render Pipeline/Lit" &&
            (!m.HasProperty("_Surface") || m.GetFloat("_Surface")==0));

    private static void EnsureFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        int slash=path.LastIndexOf('/');EnsureFolder(path.Substring(0,slash));
        AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
    }
    private static Mesh PrepareMesh(MeshFilter filter)
    {
        Mesh source=filter.sharedMesh;string assetPath=AssetDatabase.GetAssetPath(source);
        // These per-surface floor UVs are already aligned/padded by the existing floor authoring tool.
        if(assetPath.StartsWith("Assets/EnvironmentDetails/InteriorFloors/NativeMeshes/") &&
            source.uv2.Length==source.vertexCount)return source;
        if(assetPath.StartsWith(MeshFolder+"/") && source.uv2.Length==source.vertexCount)return source;
        if(!source.isReadable)throw new InvalidOperationException("Enable Read/Write on the static mesh before preparing: "+filter.name);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long local);
        string path=MeshFolder+"/Static_"+Hash128.Compute(guid+":"+local+":"+source.name+":"+source.vertexCount)+".asset";
        Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null)
        {
            mesh=UnityEngine.Object.Instantiate(source);mesh.name="QuestBake_"+source.name;
            if(!Unwrapping.GenerateSecondaryUVSet(mesh))
            {UnityEngine.Object.DestroyImmediate(mesh);throw new InvalidOperationException("Cannot unwrap "+filter.name);}
            AssetDatabase.CreateAsset(mesh,path);
        }
        return mesh;
    }

    [MenuItem("Escape Room/Lighting/1. Prepare dark interior bake")]
    public static void Prepare()
    {
        Scene scene=Current();Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Prepare dark interior bake");
        try
        {
            EnsureFolder(MeshFolder);
            InteriorFloorMeshRepair.Repair(scene,true);
            GameObject owner=scene.GetRootGameObjects().FirstOrDefault(o=>o.name==RootName);
            if(owner==null)
            {owner=new GameObject(RootName);SceneManager.MoveGameObjectToScene(owner,scene);Undo.RegisterCreatedObjectUndo(owner,"Bake authoring record");}
            InteriorBakeProfile profile=owner.GetComponent<InteriorBakeProfile>();
            if(profile==null)profile=Undo.AddComponent<InteriorBakeProfile>(owner);
            Undo.RecordObject(profile,"Bake configuration");
            MeshRenderer[] selected=All<MeshRenderer>(scene).Where(r=>Eligible(r,profile.includeFixedFurniture)).ToArray();
            if(selected.Length<100)throw new InvalidOperationException("Expected the authored house structure; fewer than 100 eligible surfaces found. Open the updated scene.");
            for(int i=0;i<selected.Length;i++)
            {
                MeshRenderer r=selected[i];MeshFilter filter=r.GetComponent<MeshFilter>();
                EditorUtility.DisplayProgressBar("Prepare persistent lightmap UVs",r.name,(float)i/selected.Length);
                Mesh mesh=PrepareMesh(filter);Undo.RecordObject(filter,"Persistent lightmap mesh");filter.sharedMesh=mesh;
                Undo.RecordObject(r.gameObject,"Contribute GI");
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)|StaticEditorFlags.ContributeGI|StaticEditorFlags.BatchingStatic);
                Undo.RecordObject(r,"Lightmap receiver");r.receiveGI=ReceiveGI.Lightmaps;
                EditorUtility.SetDirty(filter);EditorUtility.SetDirty(r);
            }
            foreach(InteriorFloorGeometry floor in All<InteriorFloorGeometry>(scene))
            {Undo.RecordObject(floor,"Preserve baked floor UVs");floor.preserveAuthoredMeshes=true;EditorUtility.SetDirty(floor);}
            HashSet<MeshRenderer> selectedSet=new HashSet<MeshRenderer>(selected);
            foreach(Renderer r in All<Renderer>(scene))
            {
                if(r is MeshRenderer mr && selectedSet.Contains(mr))continue;
                if(!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))continue;
                Undo.RecordObject(r,"Probe-lit dynamic object");r.lightProbeUsage=LightProbeUsage.BlendProbes;
                if(DynamicAncestor(r.transform))
                {
                    Undo.RecordObject(r.gameObject,"Keep interactive objects movable");
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)&~(StaticEditorFlags.ContributeGI|StaticEditorFlags.BatchingStatic));
                }
                EditorUtility.SetDirty(r);
            }
            profile.surfaces=selected;
            ConfigureSettings(profile);
            ConfigureLights(scene,profile);
            ConfigureProbes(profile);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=owner;Undo.CollapseUndoOperations(undo);
            Debug.Log("Prepared "+selected.Length+" persistent static surfaces and "+profile.probeGroup.probePositions.Length+
                " probe positions. Room fill is BAKED ONLY; flashlight, encounters and outdoor weather remain realtime. No lightmaps have been generated yet. Save, then run Lighting/2. Bake lighting.",profile);
        }
        catch {Undo.RevertAllDownToGroup(undo);throw;}
        finally {EditorUtility.ClearProgressBar();}
    }
    private static void ConfigureSettings(InteriorBakeProfile profile)
    {
        LightingSettings settings=AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if(settings==null){settings=new LightingSettings();settings.name="DarkInteriorLighting";AssetDatabase.CreateAsset(settings,SettingsPath);}
        Undo.RecordObject(settings,"Mobile bake budget");
        settings.bakedGI=true;settings.realtimeGI=false;
        settings.lightmapper=LightingSettings.Lightmapper.ProgressiveCPU;
        settings.lightmapResolution=Mathf.Clamp(profile.texelsPerUnit,2,16);
        settings.lightmapMaxSize=Mathf.Clamp(Mathf.ClosestPowerOfTwo(profile.atlasSize),256,2048);
        settings.lightmapPadding=4;settings.indirectResolution=1;
        settings.directionalityMode=LightmapsMode.NonDirectional;settings.compressLightmaps=true;
        settings.directSampleCount=32;settings.indirectSampleCount=64;settings.environmentSampleCount=32;
        settings.maxBounces=2;settings.ao=false;
        // No GPU-specific denoiser requirement; progressive CPU is usable on ordinary PCs.
        settings.filteringMode=LightingSettings.FilterMode.Auto;
        Lightmapping.SetLightingSettingsForScene(profile.gameObject.scene,settings);EditorUtility.SetDirty(settings);
    }
    private static bool RoomLight(Light l) => l.name.StartsWith("Light_Room_") || l.name.StartsWith("Light_Corridor_") ||
        l.name.StartsWith("Basement_") && l.name.EndsWith("_Lamp") || l.name.StartsWith("Upper_Room_Light_") ||
        l.name.StartsWith("Upper_Hall_Light_") || l.name=="Stair_Lantern";
    private static void ConfigureLights(Scene scene,InteriorBakeProfile profile)
    {
        Light[] sources=All<Light>(scene).Where(l=>RoomLight(l) && l.gameObject.activeInHierarchy && !DynamicAncestor(l.transform)).ToArray();
        List<Light> lights=new List<Light>();
        foreach(Light source in sources)
        {
            string name="BakedFill_"+GlobalObjectId.GetGlobalObjectIdSlow(source).targetObjectId;
            Transform old=profile.transform.Find(name);Light light;
            if(old==null)
            {GameObject go=new GameObject(name);Undo.RegisterCreatedObjectUndo(go,"Baked room fill");go.transform.SetParent(profile.transform,false);light=go.AddComponent<Light>();}
            else light=old.GetComponent<Light>();
            Undo.RecordObject(light,"Dark baked fill");Undo.RecordObject(light.transform,"Fixed fill position");
            light.transform.position=source.transform.position;light.type=LightType.Point;
            light.color=source.color;light.range=source.range;light.intensity=Mathf.Clamp(profile.fillIntensity,.01f,.5f);
            light.lightmapBakeType=LightmapBakeType.Baked;light.shadows=LightShadows.Soft;
            light.bounceIntensity=1;light.enabled=true;EditorUtility.SetDirty(light);lights.Add(light);
            // Existing authored room lamps stay at their original enabled/intensity values.
        }
        Light sun=All<Light>(scene).FirstOrDefault(l=>l.name=="Directional Light" && l.type==LightType.Directional);
        if(sun!=null)
        {Undo.RecordObject(sun,"Bake fixed house directional");sun.lightmapBakeType=LightmapBakeType.Baked;EditorUtility.SetDirty(sun);lights.Add(sun);}
        profile.bakedLights=lights.ToArray();
        foreach(Transform child in profile.transform.Cast<Transform>().ToArray())
            if(child.name.StartsWith("BakedFill_") && !lights.Contains(child.GetComponent<Light>()))
                Undo.DestroyObjectImmediate(child.gameObject);
    }
    private static void ConfigureProbes(InteriorBakeProfile profile)
    {
        LightProbeGroup probes=profile.GetComponent<LightProbeGroup>();
        if(probes==null)probes=Undo.AddComponent<LightProbeGroup>(profile.gameObject);
        Undo.RecordObject(probes,"House light probes");List<Vector3> positions=new List<Vector3>();HashSet<Vector3Int> keys=new HashSet<Vector3Int>();
        float spacing=Mathf.Clamp(profile.probeSpacing,2,6);
        foreach(MeshRenderer floor in profile.surfaces.Where(r=>r.name.StartsWith("Floor_") || r.name=="Upper_Corridor_Floor" || r.name=="Stair_Old_Tread"))
        {
            Bounds b=floor.bounds;int nx=Mathf.Clamp(Mathf.CeilToInt(b.size.x/spacing),1,6),nz=Mathf.Clamp(Mathf.CeilToInt(b.size.z/spacing),1,6);
            for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)foreach(float height in new[]{.35f,1.25f,2.1f})
            {
                Vector3 world=new Vector3(Mathf.Lerp(b.min.x,b.max.x,(x+.5f)/nx),b.max.y+height,Mathf.Lerp(b.min.z,b.max.z,(z+.5f)/nz));
                Vector3Int key=Vector3Int.RoundToInt(world*10);
                if(keys.Add(key))positions.Add(profile.transform.InverseTransformPoint(world));
            }
        }
        if(positions.Count<4 || positions.Count>2500)throw new InvalidOperationException("Unexpected light probe count: "+positions.Count+". Review the floor selection/spacing before baking.");
        probes.probePositions=positions.ToArray();profile.probeGroup=probes;EditorUtility.SetDirty(probes);
    }
    [MenuItem("Escape Room/Lighting/2. Bake lighting")]
    public static void Bake()
    {
        Scene scene=Current();InteriorBakeProfile profile=All<InteriorBakeProfile>(scene).FirstOrDefault();
        // BakeAsync() operates on loaded scenes in this Unity version. Never silently
        // bake an unrelated scene opened additively alongside the game.
        int loadedScenes=0;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isLoaded)loadedScenes++;
        if(loadedScenes!=1)throw new InvalidOperationException("Keep only the game scene loaded before baking. Save and close other additively opened scenes first.");
        ValidatePrepared(scene,profile);EditorSceneManager.SaveScene(scene);
        pendingScene=scene;pendingProfile=profile;
        try
        {
            if(!Lightmapping.BakeAsync())throw new InvalidOperationException("Unity could not start the lightmapper. Check Console/Lighting window.");
        }
        catch {pendingProfile=null;throw;}
        Debug.Log("Unity lightmapper started. Wait until the Lighting progress finishes; then validate the bake and test the APK. No headset performance improvement has been measured yet.");
    }
    private static void BakeCompleted()
    {
        if(pendingProfile==null || !pendingScene.IsValid() || !pendingScene.isLoaded)return;
        InteriorBakeProfile profile=pendingProfile;Scene scene=pendingScene;pendingProfile=null;
        if(LightmapSettings.lightmaps.Length==0){Debug.LogWarning("Bake completed without lightmap textures. Inspect Unity's Lighting window.");return;}
        profile.lastBakeSignature=Signature(profile);profile.lastBakeUtc=DateTime.UtcNow.ToString("O");
        EditorUtility.SetDirty(profile);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("Interior lightmaps generated and scene saved. Run Lighting/3. Validate baked scene. Refresh floor reflections only after checking the lighting appearance.",profile);
    }
    private static string Signature(InteriorBakeProfile profile)
    {
        StringBuilder text=new StringBuilder();text.Append(EditorJsonUtility.ToJson(Lightmapping.GetLightingSettingsForScene(profile.gameObject.scene)));
        text.Append(profile.fillIntensity).Append(profile.texelsPerUnit).Append(profile.atlasSize).Append(profile.probeSpacing).Append(profile.includeFixedFurniture);
        text.Append(RenderSettings.ambientMode).Append(RenderSettings.ambientIntensity).Append(RenderSettings.ambientLight.ToString("R"));
        if(RenderSettings.skybox!=null)text.Append(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(RenderSettings.skybox)));
        MeshRenderer[] contributors=All<MeshRenderer>(profile.gameObject.scene).Where(r=>
            (GameObjectUtility.GetStaticEditorFlags(r.gameObject)&StaticEditorFlags.ContributeGI)!=0).ToArray();
        foreach(MeshRenderer r in profile.surfaces.Concat(contributors).Distinct())
        {
            if(r==null){text.Append("missing");continue;}
            Mesh mesh=r.GetComponent<MeshFilter>().sharedMesh;
            text.Append(GlobalObjectId.GetGlobalObjectIdSlow(r)).Append(r.transform.localToWorldMatrix.ToString("R"));
            text.Append(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(mesh)));
            text.Append(r.enabled).Append(r.gameObject.activeInHierarchy).Append(GameObjectUtility.GetStaticEditorFlags(r.gameObject));
            foreach(Material m in r.sharedMaterials)if(m!=null)text.Append(AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(m)));
        }
        Light[] contributorsLights=All<Light>(profile.gameObject.scene).Where(l=>l.lightmapBakeType!=LightmapBakeType.Realtime).ToArray();
        foreach(Light l in profile.bakedLights.Concat(contributorsLights).Distinct())
            if(l!=null)text.Append(l.transform.position.ToString("R")).Append(l.transform.rotation.ToString("R")).Append(l.color.ToString("R")).Append(l.intensity).Append(l.range).Append(l.enabled).Append(l.lightmapBakeType).Append(l.shadows).Append(l.bounceIntensity);
        if(profile.probeGroup!=null)foreach(Vector3 p in profile.probeGroup.probePositions)text.Append(p.ToString("R"));
        return Hash128.Compute(text.ToString()).ToString();
    }
    private static void ValidatePrepared(Scene scene,InteriorBakeProfile profile)
    {
        if(profile==null || profile.surfaces==null || profile.surfaces.Length<100 || profile.bakedLights==null || profile.bakedLights.Length==0 || profile.probeGroup==null)
            throw new BuildFailedException("Interior bake: run Lighting/1. Prepare dark interior bake first.");
        if(Lightmapping.GetLightingSettingsForScene(scene)!=AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath))
            throw new BuildFailedException("Interior bake: prepared lighting settings are not assigned.");
        foreach(MeshRenderer r in profile.surfaces)
        {
            if(r==null || !Eligible(r,profile.includeFixedFurniture))throw new BuildFailedException("Interior bake: missing or no longer fixed surface. Prepare again.");
            Mesh mesh=r.GetComponent<MeshFilter>().sharedMesh;
            if(!AssetDatabase.Contains(mesh))throw new BuildFailedException("Interior bake: authoring mesh is not a persistent asset on "+r.name+". Run Prepare, then rebake.");
            if(mesh.vertexCount==0 || mesh.uv2.Length!=mesh.vertexCount)
                throw new BuildFailedException("Interior bake: authoring UV2 missing on "+r.name+". Run Prepare, then rebake.");
            if((GameObjectUtility.GetStaticEditorFlags(r.gameObject)&StaticEditorFlags.ContributeGI)==0)
                throw new BuildFailedException("Interior bake: authoring Contribute GI flag missing on "+r.name+". Run Prepare, then rebake.");
        }
        foreach(InteriorFloorGeometry g in All<InteriorFloorGeometry>(scene))
            if(!g.preserveAuthoredMeshes)throw new BuildFailedException("Interior bake: runtime floor replacement would invalidate baked UVs. Prepare again.");
    }
    [MenuItem("Escape Room/Lighting/3. Validate baked scene")]
    public static void ValidateCurrent()
    {
        Scene scene=Current();InteriorBakeProfile profile=All<InteriorBakeProfile>(scene).FirstOrDefault();ValidatePrepared(scene,profile);
        ValidateBake(profile);Debug.Log("Interior bake validated: "+LightmapSettings.lightmaps.Length+" lightmaps, "+profile.surfaces.Length+" fixed surfaces. Test darkness, doors, flashlight and frame time on Quest; this check is not a performance measurement.");
    }
    private static void ValidateBake(InteriorBakeProfile profile)
    {
        if(LightmapSettings.lightmaps.Length==0 || LightmapSettings.lightmaps.Any(m=>m.lightmapColor==null))throw new BuildFailedException("Interior bake: lightmaps not generated. Run Lighting/2. Bake lighting.");
        if(string.IsNullOrEmpty(profile.lastBakeSignature) || profile.lastBakeSignature!=Signature(profile))throw new BuildFailedException("Interior bake: geometry/materials/lights/settings changed, or bake was not completed through Lighting/2. Rebake before building.");
        int mapped=profile.surfaces.Count(r=>r.lightmapIndex>=0 && r.lightmapIndex<LightmapSettings.lightmaps.Length);
        if(mapped==0)throw new BuildFailedException("Interior bake: no prepared surface has a lightmap assignment.");
        if(LightmapSettings.lightProbes==null || LightmapSettings.lightProbes.bakedProbes.Length==0)throw new BuildFailedException("Interior bake: no baked light probes for movable objects.");
        foreach(Light light in profile.bakedLights)
            if(light==null || light.lightmapBakeType!=LightmapBakeType.Baked)throw new BuildFailedException("Interior bake: a fixed fill reverted to realtime. Prepare and rebake.");
    }
    public void OnProcessScene(Scene scene,BuildReport report)
    {
        // Unity may replace persistent authoring meshes with transient build meshes and
        // strip editor metadata. Do not use AssetDatabase.Contains, static editor flags,
        // GlobalObjectIds or global editor LightmapSettings to validate this build copy.
        InteriorBakeProfile profile=All<InteriorBakeProfile>(scene).FirstOrDefault();
        if(profile==null || report==null)return;
        if(string.IsNullOrEmpty(profile.lastBakeSignature))
            throw new BuildFailedException("Interior bake: no completed source bake is recorded. Run Lighting/2. Bake lighting, then validate and save the scene.");
        ValidateBuildCopy(scene,profile);
    }
    private static void ValidateBuildCopy(Scene scene,InteriorBakeProfile profile)
    {
        if(profile.surfaces==null || profile.surfaces.Length<100)
            throw new BuildFailedException("Interior bake: prepared surface references missing in the build scene.");
        foreach(MeshRenderer renderer in profile.surfaces)
        {
            MeshFilter filter=renderer!=null?renderer.GetComponent<MeshFilter>():null;
            Mesh mesh=filter!=null?filter.sharedMesh:null;
            if(mesh==null || mesh.vertexCount==0 || !mesh.HasVertexAttribute(VertexAttribute.TexCoord1))
                throw new BuildFailedException("Interior bake: build mesh has no geometry/lightmap UV channel on "+(renderer!=null?renderer.name:"missing surface")+".");
        }
        foreach(InteriorFloorGeometry geometry in All<InteriorFloorGeometry>(scene))
            if(!geometry.preserveAuthoredMeshes)throw new BuildFailedException("Interior bake: runtime floor preservation disabled in the build scene.");
    }
    public void OnPreprocessBuild(BuildReport report)
    {
        // Authoring assets, flags and bake data are checked here, before conversion.
        if(Lightmapping.isRunning)throw new BuildFailedException("Interior bake: wait for the bake to finish before building the APK.");
        foreach(EditorBuildSettingsScene entry in EditorBuildSettings.scenes.Where(s=>s.enabled))
        {
            Scene scene=SceneManager.GetSceneByPath(entry.path);
            Scene previous=SceneManager.GetActiveScene();
            bool opened=!scene.IsValid() || !scene.isLoaded;
            try
            {
                if(opened)scene=EditorSceneManager.OpenScene(entry.path,OpenSceneMode.Additive);
                InteriorBakeProfile profile=All<InteriorBakeProfile>(scene).FirstOrDefault();
                if(profile==null)continue;
                SceneManager.SetActiveScene(scene);
                ValidatePrepared(scene,profile);ValidateBake(profile);
            }
            finally
            {
                if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
                if(opened && scene.IsValid() && scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
