using System.Collections.Generic;
using UnityEngine;

// Batch decorative cube parts on Quest, while keeping every animated hinge separate.
public class StaticPropBatching : MonoBehaviour
{
    private void Start()
    {
        HidingSpotPresentation hiding = GetComponent<HidingSpotPresentation>();
        List<GameObject> pieces = new List<GameObject>();
        foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>())
        {
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null || !renderer.enabled || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
            if (hiding != null && (Under(filter.transform, hiding.leftDoor) ||
                Under(filter.transform, hiding.rightDoor) || Under(filter.transform, hiding.lid))) continue;
            pieces.Add(filter.gameObject);
        }
        if (pieces.Count > 1) StaticBatchingUtility.Combine(pieces.ToArray(), gameObject);
    }

    private static bool Under(Transform target, Transform root)
    {
        return root != null && (target == root || target.IsChildOf(root));
    }
}
