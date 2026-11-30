
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    private HashSet<string> collectedKeys = new HashSet<string>();

    public void AddKey(string keyID)
    {
        bool changed=collectedKeys.Add(keyID);
        EscapeRoom.Research.ResearchEvents.Emit(changed?"inventory_changed":"inventory_change_rejected",this,"add_key",changed?"success":"failure",changed?"":"duplicate_key",keyID,"keys",collectedKeys.Count);
        Debug.Log("Key collected: " + keyID);
    }

    public bool RemoveKey(string keyID)
    {
        bool changed=collectedKeys.Remove(keyID);
        EscapeRoom.Research.ResearchEvents.Emit(changed?"inventory_changed":"inventory_change_rejected",this,"remove_key",changed?"success":"failure",changed?"":"key_not_present",keyID,"keys",collectedKeys.Count);
        return changed;
    }
    public string[] GetKeysSnapshot()
    {string[] keys=new string[collectedKeys.Count];collectedKeys.CopyTo(keys);System.Array.Sort(keys,System.StringComparer.Ordinal);return keys;}

    public bool HasKey(string keyID)
    {
        return collectedKeys.Contains(keyID);
    }
}
