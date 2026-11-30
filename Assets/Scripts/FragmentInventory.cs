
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
        string reason=!IsQuestFragment(fragmentID)?"invalid_fragment_id":collectedFragments.Count>=requiredFragments?"inventory_full":collectedFragments.Contains(fragmentID)?"duplicate_fragment":"";
        if(reason.Length>0){EscapeRoom.Research.ResearchEvents.Emit("inventory_change_rejected",this,"add_fragment","failure",reason,fragmentID,"fragments",collectedFragments.Count,requiredFragments);return false;}
        collectedFragments.Add(fragmentID);
        EscapeRoom.Research.ResearchEvents.Emit("inventory_changed",this,"add_fragment","success","",fragmentID,"fragments",collectedFragments.Count,requiredFragments);
        if(collectedFragments.Count==requiredFragments)Completed?.Invoke();
        Debug.Log("Fragments collected: "+collectedFragments.Count+"/"+requiredFragments);
        return true;
    }

    public string[] GetFragmentsSnapshot()
    {string[] fragments=new string[collectedFragments.Count];collectedFragments.CopyTo(fragments);System.Array.Sort(fragments,System.StringComparer.Ordinal);return fragments;}

    public int GetFragmentCount()
    {
        return collectedFragments.Count;
    }

    public bool HasAllFragments()
    {
        return collectedFragments.Count >= requiredFragments;
    }
}

