
using System.Collections.Generic;
using UnityEngine;

public class FragmentInventory : MonoBehaviour
{
    public int requiredFragments = 6;
    public event System.Action Completed;

    private HashSet<string> collectedFragments =
        new HashSet<string>();

    public void AddFragment(string fragmentID)
    {
        if (!string.IsNullOrEmpty(fragmentID) && collectedFragments.Count < requiredFragments && collectedFragments.Add(fragmentID))
        {
            if (collectedFragments.Count == requiredFragments) Completed?.Invoke();
            Debug.Log(
                "Fragments collected: " +
                collectedFragments.Count + "/" +
                requiredFragments
            );
        }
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

