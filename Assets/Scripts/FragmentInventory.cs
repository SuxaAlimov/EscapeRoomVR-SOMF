
using System.Collections.Generic;
using UnityEngine;

public class FragmentInventory : MonoBehaviour
{
    public int requiredFragments = QuestKeyFlow.TotalFragments;
    public event System.Action Completed;

    private HashSet<string> collectedFragments =
        new HashSet<string>();

    // Only the explicitly spawned quest IDs can advance this objective.
    // The optional car key belongs to PlayerInventory and is never a fragment.
    public static bool IsQuestFragment(string id)
    {
        const string prefix="GoldenPart";
        return id!=null && id.StartsWith(prefix) && int.TryParse(id.Substring(prefix.Length),out int index)
            && index>=0 && index<QuestKeyFlow.TotalFragments && id==prefix+index;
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

