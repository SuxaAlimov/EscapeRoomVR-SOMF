using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class JeepBuildValidation : IPreprocessBuildWithReport
{
    public int callbackOrder=>22;
    [MenuItem("Escape Room/Validate Jeep driving assets")]
    public static void Validate()
    {
        ImportedJeepVisual jeep=null;
        try
        {
            jeep=ImportedJeepVisual.Create(null);
            if(jeep.Parts.Length!=9 || jeep.Parts[1].childCount==0 || jeep.Parts[2].childCount==0)
                throw new BuildFailedException("Supplied Jeep is missing its working door or steering wheel");
            for(int i=3;i<=6;i++)if(jeep.Parts[i].childCount==0)throw new BuildFailedException("Missing supplied Jeep wheel "+i);
            Bounds bounds=new Bounds();bool known=false;
            foreach(MeshFilter filter in jeep.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh=filter.sharedMesh;if(mesh==null || mesh.colors.Length!=mesh.vertexCount || mesh.uv2.Length!=mesh.vertexCount || mesh.uv3.Length!=mesh.vertexCount)
                    throw new BuildFailedException("Jeep lost authored color or UV channels");
                Renderer renderer=filter.GetComponent<Renderer>();
                if(renderer.sharedMaterial==null || ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader))throw new BuildFailedException("Jeep material/shader failed");
                if(!known){bounds=renderer.bounds;known=true;}else bounds.Encapsulate(renderer.bounds);
            }
            if(!known || bounds.size.z<4.5f || bounds.size.z>5.2f || bounds.size.y<1.8f || bounds.size.y>2.2f)
                throw new BuildFailedException("Jeep scale is invalid");
            ImportedForestVisual.ValidateSource();
            Debug.Log("Jeep assets validated. Quest testing is still required for steering reach, collision/reverse, frame rate, rain and both ending paths.");
        }
        finally{if(jeep!=null)Object.DestroyImmediate(jeep.gameObject);}
    }
    public void OnPreprocessBuild(BuildReport report){Validate();}
}
