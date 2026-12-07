using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Verify visible built-in/native floor geometry and prepared cubemap assets.
public class InteriorFloorValidation : IProcessSceneWithReport
{
    public int callbackOrder => 20;
    private const string MaterialPath="Assets/EnvironmentDetails/HauntedFloor.mat";
    [MenuItem("Escape Room/Validate interior floors")]
    public static void ValidateCurrent()
    {
        Scene scene=SceneManager.GetActiveScene();InteriorFloorMeshRepair.Repair(scene,true);Validate(scene);
        Debug.Log("Interior floors: aligned PBR surface, separate lightmap UVs and static reflection cubemaps validated. Test appearance and frame time on Quest.");
    }
    public void OnProcessScene(Scene scene,BuildReport report)
    {if(scene.name=="Escape ROOM BEGINING SLENDRINA")Validate(scene);}
    private static void Validate(Scene scene)
    {
        InteriorFloorMeshRepair.Repair(scene,false);
        Material material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(material==null || material.shader==null || material.shader.name!="Universal Render Pipeline/Lit")Fail("Missing URP floor material");
        if(material.GetTexture("_BaseMap")==null || material.GetTexture("_BumpMap")==null || material.GetTexture("_SpecGlossMap")==null || material.GetTexture("_ParallaxMap")==null)Fail("Missing aligned floor PBR maps");
        if(Mathf.Abs(material.GetFloat("_Smoothness")-.761f)>.001f || material.GetFloat("_BumpScale")!=2 || material.GetFloat("_WorkflowMode")!=0)Fail("Floor material no longer matches the video reference");
        var roots=scene.GetRootGameObjects();int count=0;
        foreach(MeshRenderer renderer in roots.SelectMany(root=>root.GetComponentsInChildren<MeshRenderer>(true)))
        {
            if(renderer.sharedMaterial!=material || renderer.name=="Escape_Finish")continue;
            count++;MeshFilter filter=renderer.GetComponent<MeshFilter>();Mesh mesh=filter!=null?filter.sharedMesh:null;
            if(mesh==null)Fail("Missing visible floor mesh: "+renderer.name);
            if((mesh.bounds.size-Vector3.one).sqrMagnitude>.00001f || mesh.triangles.Length!=36)Fail("Changed floor physical shape: "+renderer.name);
            if(mesh.uv.Length!=mesh.vertexCount)Fail("Missing floor UV channel: "+renderer.name);
            if(mesh.name=="InteriorFloorCube_Aligned" && mesh.uv2.Length!=mesh.vertexCount)Fail("Missing native floor lightmap UVs: "+renderer.name);
        }
        if(count!=189)Fail("Expected 189 interior floor/tread surfaces, found "+count);
        InteriorFloorGeometry geometry=roots.SelectMany(root=>root.GetComponentsInChildren<InteriorFloorGeometry>(true)).FirstOrDefault();
        if(geometry==null || geometry.floors==null || geometry.floors.Length!=count || geometry.floors.Any(floor=>floor==null))Fail("Missing safe floor geometry/UV generator references");
        var probes=roots.SelectMany(root=>root.GetComponentsInChildren<ReflectionProbe>(true)).Where(probe=>probe.name.StartsWith("FloorProbe_")).ToArray();
        if(probes.Length!=58)Fail("Missing room/corridor floor reflection volumes");
        foreach(ReflectionProbe probe in probes)
        {
            Texture texture=probe.customBakedTexture;
            if(probe.mode!=ReflectionProbeMode.Custom || texture==null || texture.dimension!=TextureDimension.Cube || !probe.boxProjection)
                Fail("Floor reflection must use a prepared, box-projected cubemap: "+probe.name);
        }
    }
    [MenuItem("Escape Room/Refresh floor reflections in Unity")]
    public static void RefreshReflections()
    {
        Scene scene=SceneManager.GetActiveScene();
        ReflectionProbe[] probes=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<ReflectionProbe>(true)).Where(probe=>probe.name.StartsWith("FloorProbe_")).ToArray();
        if(probes.Length==0)throw new InvalidOperationException("Open the updated game scene first");
        try
        {
            for(int i=0;i<probes.Length;i++)
            {
                ReflectionProbe probe=probes[i];
                if(EditorUtility.DisplayCancelableProgressBar("Refresh static floor reflections",probe.name,(float)i/probes.Length))break;
                string path="Assets/EnvironmentDetails/InteriorFloors/Reflections/"+probe.name+".exr";
                ReflectionProbeMode previous=probe.mode;
                try
                {
                    probe.mode=ReflectionProbeMode.Baked;
                    if(!Lightmapping.BakeReflectionProbe(probe,path))throw new InvalidOperationException("Cannot bake "+probe.name);
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                    TextureImporter importer=AssetImporter.GetAtPath(path) as TextureImporter;
                    if(importer!=null)
                    {
                        importer.textureShape=TextureImporterShape.TextureCube;importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
                        TextureImporterSettings settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
                        settings.cubemapConvolution=TextureImporterCubemapConvolution.Specular;importer.SetTextureSettings(settings);
                        importer.mipmapEnabled=true;importer.maxTextureSize=128;importer.SaveAndReimport();
                    }
                    Cubemap cube=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                    if(cube==null)throw new InvalidOperationException("Cannot import reflection cubemap "+path);
                    probe.customBakedTexture=cube;EditorUtility.SetDirty(probe);
                }
                finally {probe.mode=previous;}
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
        finally {EditorUtility.ClearProgressBar();}
    }
    private static void Fail(string message){throw new BuildFailedException("Interior floors: "+message);}
}
