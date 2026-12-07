using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    private void Start(){InteractableHint.Attach(gameObject);}
    [Header("Hiding Positions")]
    public Transform hidePoint;
    public Transform exitPoint;

    // World-space eye height is independent of the furniture's non-uniform scale.
    public Vector3 HiddenEyePosition
    {
        get
        {
            HidingSpotPresentation presentation=GetComponent<HidingSpotPresentation>();
            if(presentation!=null && presentation.lid!=null)
                return new Vector3(hidePoint.position.x,presentation.lid.position.y+.26f,hidePoint.position.z);
            return hidePoint.position+Vector3.up*.65f;
        }
    }
    public Quaternion HiddenFacing
    {
        get
        {
            Vector3 direction=exitPoint!=null?exitPoint.position-transform.position:-transform.forward;
            direction=Vector3.ProjectOnPlane(direction,Vector3.up);
            return direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):hidePoint.rotation;
        }
    }

    [Header("Interaction")]
    public float interactionDistance = 3f;
    public KeyCode interactionKey = KeyCode.E;

}
