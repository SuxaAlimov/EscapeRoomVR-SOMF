using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

// Two compact skinned first-person hands driven by Touch grip/trigger, never by camera animation.
public class VRHandVisual : MonoBehaviour
{
    private bool left;
    private Mesh mesh;
    private readonly List<Transform> bones=new List<Transform>();
    private readonly List<Quaternion> rest=new List<Quaternion>();
    private readonly List<int> digit=new List<int>();
    private float grip,trigger,nextHeldCheck;
    private bool holding;
    public static void Create(Transform controller,bool isLeft)
    {
        GameObject go=new GameObject(isLeft?"Left_Player_Hand":"Right_Player_Hand");go.transform.SetParent(controller,false);go.transform.localPosition=new Vector3(0,-.025f,.015f);
        VRHandVisual hand=go.AddComponent<VRHandVisual>();hand.left=isLeft;hand.Build();
    }
    private Transform Bone(string name,Transform parent,Vector3 position,int finger,Quaternion rotation)
    {Transform bone=new GameObject(name).transform;bone.SetParent(parent,false);bone.localPosition=position;bone.localRotation=rotation;bones.Add(bone);rest.Add(rotation);digit.Add(finger);return bone;}
    private void Build()
    {
        Material skin=Resources.Load<Material>("PlayerHands/Skin"),nails=Resources.Load<Material>("PlayerHands/Nails"),sleeve=Resources.Load<Material>("PlayerHands/Sleeve");
        if(skin==null || nails==null || sleeve==null){Debug.LogError("Missing PlayerHands materials.");return;}
        Bone("Palm",transform,Vector3.zero,-1,Quaternion.identity);
        List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();List<Vector2> uv=new List<Vector2>();List<BoneWeight> weights=new List<BoneWeight>();List<int>[] triangles={new List<int>(),new List<int>(),new List<int>()};
        Ellipsoid(0,new Vector3(0,0,0),new Vector3(.041f,.019f,.052f),0,vertices,normals,uv,weights,triangles);
        Ellipsoid(0,new Vector3(0,-.002f,-.055f),new Vector3(.028f,.017f,.038f),0,vertices,normals,uv,weights,triangles);
        Ellipsoid(0,new Vector3(0,-.002f,-.118f),new Vector3(.032f,.023f,.068f),2,vertices,normals,uv,weights,triangles);
        float side=left?-1:1;
        float[][] lengths={new[]{.036f,.023f,.018f},new[]{.041f,.026f,.020f},new[]{.038f,.024f,.018f},new[]{.029f,.020f,.016f},new[]{.029f,.024f,.018f}};
        for(int finger=0;finger<5;finger++)
        {
            Transform parent=bones[0];
            Vector3 pivot=finger==4?new Vector3(-side*.037f,-.002f,-.005f):new Vector3(side*(finger-1.5f)*.020f,0,finger==3?.028f:.044f);
            Quaternion angle=finger==4?Quaternion.Euler(5,-side*48,side*12):Quaternion.Euler(0,side*(finger-1.5f)*3,0);
            for(int joint=0;joint<3;joint++)
            {
                Transform bone=Bone("Finger_"+finger+"_"+joint,parent,joint==0?pivot:new Vector3(0,0,lengths[finger][joint-1]),finger,joint==0?angle:Quaternion.identity);int index=bones.Count-1;
                float radius=(finger==3?.0073f:finger==4?.011f:.0088f)*(1-joint*.12f),length=lengths[finger][joint];
                Ellipsoid(index,new Vector3(0,0,length*.48f),new Vector3(radius,radius*.85f,length*.64f),0,vertices,normals,uv,weights,triangles);
                if(joint==2)Ellipsoid(index,new Vector3(0,radius*.75f,length*.64f),new Vector3(radius*.66f,.0018f,length*.32f),1,vertices,normals,uv,weights,triangles);
                parent=bone;
            }
        }
        mesh=new Mesh{name=left?"Tracked_Left_Hand":"Tracked_Right_Hand"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.boneWeights=weights.ToArray();mesh.subMeshCount=3;
        for(int i=0;i<3;i++)mesh.SetTriangles(triangles[i],i);
        Matrix4x4[] bind=new Matrix4x4[bones.Count];for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*transform.localToWorldMatrix;mesh.bindposes=bind;mesh.RecalculateBounds();
        SkinnedMeshRenderer renderer=gameObject.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones.ToArray();renderer.rootBone=bones[0];renderer.sharedMaterials=new[]{skin,nails,sleeve};renderer.localBounds=new Bounds(new Vector3(0,0,-.025f),new Vector3(.34f,.32f,.48f));renderer.shadowCastingMode=ShadowCastingMode.Off;
    }
    private void Ellipsoid(int bone,Vector3 center,Vector3 radius,int material,List<Vector3> vertices,List<Vector3> normals,List<Vector2> uv,List<BoneWeight> weights,List<int>[] triangles)
    {
        const int rings=10,sides=14;int start=vertices.Count;Matrix4x4 matrix=transform.worldToLocalMatrix*bones[bone].localToWorldMatrix;
        for(int ring=0;ring<=rings;ring++)for(int side=0;side<=sides;side++)
        {
            float v=ring/(float)rings,u=side/(float)sides,a=u*Mathf.PI*2,b=v*Mathf.PI;
            Vector3 unit=new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a));
            vertices.Add(matrix.MultiplyPoint3x4(center+Vector3.Scale(unit,radius)));normals.Add(matrix.MultiplyVector(new Vector3(unit.x/radius.x,unit.y/radius.y,unit.z/radius.z).normalized).normalized);uv.Add(new Vector2(u,v));weights.Add(new BoneWeight{boneIndex0=bone,weight0=1});
        }
        for(int ring=0;ring<rings;ring++)for(int side=0;side<sides;side++)
        {int a=start+ring*(sides+1)+side,b=a+sides+1;triangles[material].AddRange(new[]{a,a+1,b,a+1,b+1,b});}
    }
    private void LateUpdate()
    {
        if(mesh==null)return;
        InputDevice device=InputDevices.GetDeviceAtXRNode(left?XRNode.LeftHand:XRNode.RightHand);
        device.TryGetFeatureValue(CommonUsages.grip,out float g);device.TryGetFeatureValue(CommonUsages.trigger,out float t);
        if(Time.unscaledTime>=nextHeldCheck)
        {nextHeldCheck=Time.unscaledTime+.2f;FlashlightPickup torch=transform.parent.GetComponentInChildren<FlashlightPickup>();GoldenKeyPickup key=transform.parent.GetComponentInChildren<GoldenKeyPickup>();holding=(torch!=null && torch.IsHeld)||(key!=null && key.IsHeld);}
        grip=Mathf.Lerp(grip,Mathf.Max(g,holding?.82f:.06f),1-Mathf.Exp(-Time.unscaledDeltaTime*18));trigger=Mathf.Lerp(trigger,Mathf.Max(t,holding?.65f:.04f),1-Mathf.Exp(-Time.unscaledDeltaTime*18));
        for(int i=1;i<bones.Count;i++)
        {int finger=digit[i];float curl=finger==0?trigger:finger==4?Mathf.Lerp(.1f,.7f,grip):grip;int joint=(i-1)%3;float angle=(joint==0?65:joint==1?85:65)*curl;bones[i].localRotation=rest[i]*Quaternion.Euler(angle,0,0);}
    }
    private void OnDestroy(){if(mesh!=null)Destroy(mesh);}
}
