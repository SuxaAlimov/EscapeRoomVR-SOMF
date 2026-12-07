using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A charred, clawed 3D furnace apparition. This actor never collides with or damages the player.
public class BoilerAmbushCreature : MonoBehaviour
{
    private Transform rig,head,jaw;
    private Quaternion headRest,jawRest;
    private readonly List<Transform> upper=new List<Transform>(),lower=new List<Transform>(),hands=new List<Transform>(),joints=new List<Transform>();
    private readonly List<Material> materials=new List<Material>();
    private readonly List<Mesh> meshes=new List<Mesh>();
    public Transform Face => head;
    public bool Build(ForestPursuit palette)
    {
        if(palette==null)return false;
        Material skin=Tint(palette.creatureSkin,new Color(.12f,.085f,.065f));
        Material face=Tint(palette.childFace,new Color(.48f,.34f,.27f));
        Material eyes=Tint(palette.creatureEyes,new Color(1,.12f,.018f));eyes.EnableKeyword("_EMISSION");eyes.SetColor("_EmissionColor",new Color(1.6f,.08f,.005f));
        Material mouth=Tint(palette.creatureShell,new Color(.09f,.001f,.002f));
        Material teeth=Tint(palette.creatureSkin,new Color(.74f,.56f,.24f));
        GameObject model=ForestChildGeometry.Create(new[]{skin,face,eyes,mouth,teeth});model.transform.SetParent(transform,false);
        rig=Find(model.transform,"BodyRoot");head=Find(model.transform,"HeadRoot");jaw=Find(model.transform,"JawRoot");headRest=head.localRotation;jawRest=jaw.localRotation;
        foreach(MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())meshes.Add(filter.sharedMesh);
        for(int i=0;i<4;i++)
        {
            upper.Add(Limb("Burnt_Upper_Claw",skin));lower.Add(Limb("Burnt_Lower_Claw",skin));hands.Add(Find(model.transform,"Hand"+i));joints.Add(Find(model.transform,"Joint"+i));
        }
        foreach(Renderer renderer in GetComponentsInChildren<Renderer>()){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
        GameObject light=new GameObject("Furnace_Face_Glow");light.transform.SetParent(head,false);light.transform.localPosition=new Vector3(0,0,.3f);Light glow=light.AddComponent<Light>();glow.type=LightType.Point;glow.range=1.7f;glow.intensity=.85f;glow.color=new Color(1,.24f,.08f);glow.shadows=LightShadows.None;
        Pose(0,0);return true;
    }
    private Material Tint(Material original,Color color)
    {Material material=new Material(original);material.SetColor("_BaseColor",color);material.SetColor("_Color",color);material.DisableKeyword("_EMISSION");materials.Add(material);return material;}
    private static Transform Find(Transform root,string name)
    {foreach(Transform child in root.GetComponentsInChildren<Transform>())if(child.name==name)return child;return null;}
    private Transform Limb(string name,Material material)
    {
        GameObject limb=GameObject.CreatePrimitive(PrimitiveType.Capsule);limb.name=name;limb.transform.SetParent(rig,false);limb.GetComponent<Renderer>().sharedMaterial=material;
        Collider shape=limb.GetComponent<Collider>();shape.enabled=false;Destroy(shape);return limb.transform;
    }
    public void Pose(float reach,float time)
    {
        head.localRotation=headRest*Quaternion.Euler(-12+Mathf.Sin(time*18)*7,Mathf.Sin(time*13)*8,Mathf.Sin(time*21)*6);
        jaw.localRotation=jawRest*Quaternion.Euler(20+reach*35,0,0);
        for(int i=0;i<4;i++)
        {
            float side=i<2?-1:1;bool front=i%2==0;
            Vector3 shoulder=new Vector3(side*.23f,.62f,front?.28f:-.29f);
            Vector3 elbow=new Vector3(side*Mathf.Lerp(.7f,.48f,reach),Mathf.Lerp(.95f,1.3f,reach),front?.4f:-.45f);
            Vector3 claw=new Vector3(side*Mathf.Lerp(.91f,.38f,reach),Mathf.Lerp(.06f,1.0f,reach),Mathf.Lerp(front?.86f:-.94f,front?1.1f:.65f,reach));
            Segment(upper[i],shoulder,elbow,.08f);Segment(lower[i],elbow,claw,.065f);hands[i].localPosition=claw;joints[i].localPosition=elbow;
        }
    }
    private static void Segment(Transform part,Vector3 a,Vector3 b,float width)
    {part.localPosition=(a+b)*.5f;part.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);part.localScale=new Vector3(width,Vector3.Distance(a,b)*.5f,width);}
    private void OnDestroy(){foreach(Material material in materials)if(material!=null)Destroy(material);foreach(Mesh mesh in meshes)if(mesh!=null)Destroy(mesh);}
}
