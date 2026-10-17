
using System.Collections.Generic;
using UnityEngine;

public class FragmentInventory : MonoBehaviour
{
    public int requiredFragments = 6;

    private HashSet<string> collectedFragments =
        new HashSet<string>();

    public void AddFragment(string fragmentID)
    {
        if (collectedFragments.Add(fragmentID))
        {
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

