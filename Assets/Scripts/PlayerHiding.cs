

using UnityEngine;

public class PlayerHiding : MonoBehaviour
{
    public bool IsHidden { get; private set; } = false;
    public HidingSpot CurrentSpot { get; private set; }

    private Vector3 originalPosition;
    private Quaternion originalRotation;


    public void Enter(HidingSpot spot)
    {
        if (spot == null || IsHidden)
            return;

        if (spot.hidePoint == null)
        {
            Debug.LogError("HidePoint is not assigned!");
            return;
        }

        originalPosition = transform.position;
        originalRotation = transform.rotation;

        CurrentSpot = spot;
        IsHidden = true;

        Debug.Log("Player before hiding: " + transform.position);
        Debug.Log("HidePoint world position: " + spot.hidePoint.position);

        transform.position = spot.hidePoint.position;
        transform.rotation = spot.hidePoint.rotation;

        Debug.Log("Player after hiding: " + transform.position);
    }


    public void Exit()
    {
        if (!IsHidden || CurrentSpot == null)
            return;

        HidingSpot spot = CurrentSpot;

        IsHidden = false;
        CurrentSpot = null;

        if (spot.exitPoint != null)
        {
            transform.position = spot.exitPoint.position;
            transform.rotation = spot.exitPoint.rotation;
        }
        else
        {
            transform.position = originalPosition;
            transform.rotation = originalRotation;
        }

        Debug.Log("Player left the hiding spot.");
    }
}




