using UnityEngine;
using UnityEngine.Rendering;

// A short controller beam explains the existing point-and-trigger interactions.
public class QuestAimPointer : MonoBehaviour
{
    public Material material;
    private LineRenderer beam;
    private void Start()
    {
        if(material==null)return;
        GameObject go=new GameObject("Right_Hand_Aim_Beam");go.transform.SetParent(transform,false);
        beam=go.AddComponent<LineRenderer>();beam.sharedMaterial=material;beam.positionCount=2;beam.useWorldSpace=true;
        beam.startWidth=.003f;beam.endWidth=.0015f;beam.shadowCastingMode=ShadowCastingMode.Off;beam.receiveShadows=false;
        beam.enabled=false;
    }
    private void LateUpdate()
    {
        if(beam==null)return;
        PlayerInteraction input=PlayerInteraction.Active;
        beam.enabled=input!=null && input.IsVR && input.RightTracked && !input.IsGameOver && !input.InputSuspended;
        if(!beam.enabled)return;
        Ray ray=PlayerInteraction.AimRay;Vector3 end=ray.GetPoint(2.5f);
        bool actionable=false;
        if(Physics.Raycast(ray,out RaycastHit hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            end=hit.point;
            Transform target=hit.transform;
            actionable=target.GetComponentInParent<PaperFragment>()!=null || target.GetComponentInParent<CarKeyPickup>()!=null
                || target.GetComponentInParent<GoldenKeyPickup>()!=null || target.GetComponentInParent<FlashlightPickup>()!=null
                || target.GetComponentInParent<DoorInteract>()!=null || target.GetComponentInParent<RedEscapeDoor>()!=null
                || target.GetComponentInParent<HidingSpot>()!=null || target.GetComponentInParent<EscapeCarVehicle>()!=null;
        }
        Color color=actionable?new Color(.35f,.8f,1,.8f):new Color(.7f,.8f,.9f,.22f);
        beam.startColor=beam.endColor=color;
        beam.SetPosition(0,ray.origin);beam.SetPosition(1,end);
    }
}
