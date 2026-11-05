using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    [Header("Hiding Positions")]
    public Transform hidePoint;
    public Transform exitPoint;

    [Header("Interaction")]
    public float interactionDistance = 3f;
    public KeyCode interactionKey = KeyCode.E;

}
