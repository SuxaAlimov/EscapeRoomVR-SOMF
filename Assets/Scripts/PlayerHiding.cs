
using UnityEngine;

public class PlayerHiding : MonoBehaviour
{
    public bool IsHidden { get; private set; }

    public HidingSpot CurrentSpot { get; private set; }

    public void EnterHidingSpot(HidingSpot spot)
    {
        IsHidden = true;
        CurrentSpot = spot;

        Debug.Log("Player is hiding!");
    }

    public void ExitHidingSpot()
    {
        IsHidden = false;
        CurrentSpot = null;

        Debug.Log("Player left the hiding spot.");
    }
}



