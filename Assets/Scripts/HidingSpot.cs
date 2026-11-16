using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    private void Start(){InteractableHint.Attach(gameObject);}
    [Header("Hiding Positions")]
    public Transform hidePoint;
    public Transform exitPoint;

    [Header("Interaction")]
    public float interactionDistance = 3f;
    public KeyCode interactionKey = KeyCode.E;

}
