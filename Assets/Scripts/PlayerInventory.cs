
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    private HashSet<string> collectedKeys = new HashSet<string>();

    public void AddKey(string keyID)
    {
        collectedKeys.Add(keyID);
        Debug.Log("Key collected: " + keyID);
    }

    public bool RemoveKey(string keyID) => collectedKeys.Remove(keyID);

    public bool HasKey(string keyID)
    {
        return collectedKeys.Contains(keyID);
    }
}
