using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Visual-only human silhouette, cloned without the enemy AI or spider body.
public class ExitHumanoidGhost : MonoBehaviour
{
    private readonly List<Material> materials=new List<Material>();
    private Transform head;
    private Quaternion headRest;
    public bool Build(GhostChase source)
    {
        SlendrinaVisual appearance=source!=null?source.GetComponent<SlendrinaVisual>():null;
        if(appearance==null || appearance.model==null)return false;
        Transform original=appearance.model.parent!=source.transform?appearance.model.parent:appearance.model;
        GameObject visual=Instantiate(original.gameObject,transform,false);visual.name="Pale_Human_Ghost";
        foreach(Animator animator in visual.GetComponentsInChildren<Animator>())animator.enabled=false;
        foreach(Collider shape in visual.GetComponentsInChildren<Collider>())shape.enabled=false;
        foreach(AudioSource audio in visual.GetComponentsInChildren<AudioSource>())Destroy(audio);
        foreach(Renderer renderer in visual.GetComponentsInChildren<Renderer>())
        {
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            Material[] palette=renderer.sharedMaterials;
            for(int i=0;i<palette.Length;i++)
            {
                if(palette[i]==null)continue;
                Material material=new Material(palette[i]);
                if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(.78f,.85f,.91f));
                if(material.HasProperty("_Color"))material.SetColor("_Color",new Color(.78f,.85f,.91f));materials.Add(material);palette[i]=material;
            }
            renderer.sharedMaterials=palette;
        }
        foreach(string side in new[]{"L","R"})
        {
            Transform upper=Find(visual.transform,"Bip01 "+side+" UpperArm"),forearm=Find(visual.transform,"Bip01 "+side+" Forearm"),hand=Find(visual.transform,"Bip01 "+side+" Hand");
            Vector3 reach=transform.forward*.7f+transform.right*(side=="L"?-.18f:.18f)+Vector3.up*.08f;
            if(upper!=null && forearm!=null)Aim(upper,forearm,reach);
            if(forearm!=null && hand!=null)Aim(forearm,hand,reach+Vector3.up*.07f);
        }
        head=Find(visual.transform,"Bip01 Head");if(head!=null)headRest=head.localRotation;
        Renderer[] renderers=visual.GetComponentsInChildren<Renderer>();
        if(renderers.Length>0)
        {
            Bounds bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
            if(bounds.size.y>.001f)visual.transform.localScale*=1.85f/bounds.size.y;
            bounds=renderers[0].bounds;foreach(Renderer renderer in renderers)bounds.Encapsulate(renderer.bounds);
            visual.transform.position+=Vector3.up*(transform.position.y-bounds.min.y);
        }
        GameObject glowObject=new GameObject("Ghost_Cold_Glow");glowObject.transform.SetParent(transform,false);glowObject.transform.localPosition=new Vector3(0,1.4f,.65f);
        Light glow=glowObject.AddComponent<Light>();glow.type=LightType.Point;glow.color=new Color(.60f,.76f,1);glow.range=2.7f;glow.intensity=.8f;glow.shadows=LightShadows.None;
        return true;
    }
    private static void Aim(Transform bone,Transform child,Vector3 worldDirection)
    {
        Vector3 current=bone.parent.InverseTransformVector(child.position-bone.position),desired=bone.parent.InverseTransformVector(worldDirection);
        if(current.sqrMagnitude>.00001f && desired.sqrMagnitude>.00001f)bone.localRotation=Quaternion.FromToRotation(current,desired)*bone.localRotation;
    }
    private static Transform Find(Transform root,string name)
    {foreach(Transform bone in root.GetComponentsInChildren<Transform>())if(bone.name==name)return bone;return null;}
    public void Pose(float phase)
    {if(head!=null)head.localRotation=headRest*Quaternion.Euler(-8,Mathf.Sin(phase*Mathf.PI)*-15,Mathf.Sin(phase*Mathf.PI)*7);}
    private void OnDestroy(){foreach(Material material in materials)if(material!=null)Destroy(material);}
}
