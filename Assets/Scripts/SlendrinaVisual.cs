using UnityEngine;

[DefaultExecutionOrder(-200)]
public class SlendrinaVisual : MonoBehaviour
{
    public Transform model;
    public float height=1.9f;
    [Range(.4f,1f)] public float widthScale=.82f;
    [Range(.5f,1.1f)] public float depthScale=.94f;
    public bool autoAlignFacing=true;

    private void Awake()
    {
        if(model==null)return;
        MeshRenderer placeholder=GetComponent<MeshRenderer>();if(placeholder!=null)placeholder.enabled=false;
        if(autoAlignFacing)AlignFacing();
        Renderer[] renderers=model.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return;
        Bounds bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
        if(bounds.size.y<.0001f)return;
        model.localScale*=height/bounds.size.y;
        // Scale along the GAMEPLAY body's axes, rather than the FBX's rotated import axes.
        Transform body=new GameObject("Slendrina_Anatomical_Proportions").transform;
        body.SetParent(transform,false);model.SetParent(body,true);body.localScale=new Vector3(widthScale,1,depthScale);
        bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
        model.position+=new Vector3(transform.position.x-bounds.center.x,transform.position.y-bounds.min.y,transform.position.z-bounds.center.z);
    }
    private void AlignFacing()
    {
        Transform left=null,right=null;
        foreach(Transform bone in model.GetComponentsInChildren<Transform>())
        {
            if(bone.name=="Bip01 L UpperArm")left=bone;
            if(bone.name=="Bip01 R UpperArm")right=bone;
        }
        if(left==null || right==null)return;
        Vector3 across=Vector3.ProjectOnPlane(right.position-left.position,transform.up);
        if(across.sqrMagnitude<.0001f)return;
        Vector3 forward=Vector3.Cross(across.normalized,transform.up).normalized;
        // Resolve a possible mirrored skeleton using the face material's surface normals.
        Vector3 faceNormal=Vector3.zero;
        foreach(SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh mesh=renderer.sharedMesh;if(mesh==null || !mesh.isReadable)continue;
            Material[] materials=renderer.sharedMaterials;Vector3[] normals=mesh.normals;
            for(int sub=0;sub<Mathf.Min(materials.Length,mesh.subMeshCount);sub++)
            {
                if(materials[sub]==null || !materials[sub].name.Contains("GrudgeFace"))continue;
                foreach(int index in mesh.GetTriangles(sub))
                    if(index<normals.Length)faceNormal+=renderer.transform.TransformDirection(normals[index]);
            }
        }
        faceNormal=Vector3.ProjectOnPlane(faceNormal,transform.up);
        if(faceNormal.sqrMagnitude>.01f && Vector3.Dot(forward,faceNormal)<0)forward=-forward;
        float correction=Vector3.SignedAngle(forward,transform.forward,transform.up);
        model.RotateAround(transform.position,transform.up,correction);
    }
}
