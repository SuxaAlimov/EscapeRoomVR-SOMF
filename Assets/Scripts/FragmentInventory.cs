
using System.Collections.Generic;
using UnityEngine;

public class FragmentInventory : MonoBehaviour
{
    public int requiredFragments = 6;
    public event System.Action Completed;

    private HashSet<string> collectedFragments =
        new HashSet<string>();

    // Only the six explicitly spawned quest IDs can advance this objective.
    // The optional car key belongs to PlayerInventory and is never a fragment.
    public static bool IsQuestFragment(string id)
    {
        return id=="GoldenPart0" || id=="GoldenPart1" || id=="GoldenPart2"
            || id=="GoldenPart3" || id=="GoldenPart4" || id=="GoldenPart5";
    }
    public bool AddFragment(string fragmentID)
    {
        if(!IsQuestFragment(fragmentID) || collectedFragments.Count>=requiredFragments || !collectedFragments.Add(fragmentID))return false;
        if(collectedFragments.Count==requiredFragments)Completed?.Invoke();
        Debug.Log("Fragments collected: "+collectedFragments.Count+"/"+requiredFragments);
        return true;
    }

    public int GetFragmentCount()
    {
        return collectedFragments.Count;
    }

    public bool HasAllFragments()
    {
        return collectedFragments.Count >= requiredFragments;
    }
}

