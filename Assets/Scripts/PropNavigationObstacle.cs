using UnityEngine;
using UnityEngine.AI;

// Newly placed props carve the existing NavMesh without requiring a runtime rebake.
public class PropNavigationObstacle : MonoBehaviour
{
    private void Awake()
    {
        Collider shape = GetComponent<Collider>();
        if (shape == null || shape.isTrigger) return;
        NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
        Vector3 scale = transform.lossyScale;
        Vector3 size = shape.bounds.size;
        // Table and chair seat colliders sit above the floor; extend the carving
        // volume down through the walkable surface so agents route around them.
        size.y = Mathf.Max(size.y, 2f);
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = transform.InverseTransformPoint(shape.bounds.center);
        obstacle.size = new Vector3(size.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
            size.y / Mathf.Max(0.001f, Mathf.Abs(scale.y)),
            size.z / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
        obstacle.carving = true;
        obstacle.carveOnlyStationary = true;
    }
}
