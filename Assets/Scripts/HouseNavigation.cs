using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

// Rebuild from the current wall colliders, rather than an out-of-date baked floor.
[DefaultExecutionOrder(-100)]
public class HouseNavigation : MonoBehaviour
{
    public NavMeshSurface surface;

    private void Start()
    {
        if (surface == null) return;
        foreach (DoorInteract door in FindObjectsByType<DoorInteract>(FindObjectsSortMode.None))
            Ignore(door.gameObject);
        foreach (PlayerHiding player in FindObjectsByType<PlayerHiding>(FindObjectsSortMode.None))
            Ignore(player.gameObject);
        foreach (FallingPicture picture in FindObjectsByType<FallingPicture>(FindObjectsSortMode.None))
            Ignore(picture.gameObject);
        foreach (PaperFragment fragment in FindObjectsByType<PaperFragment>(FindObjectsSortMode.None))
            Ignore(fragment.gameObject);
        foreach (CarKeyPickup key in FindObjectsByType<CarKeyPickup>(FindObjectsSortMode.None))
            Ignore(key.gameObject);
        // Doors remain physical obstacles and are opened by the enemy on approach.
        // Excluding them here keeps the room connections available for path planning.
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.08f;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
    }

    private static void Ignore(GameObject target)
    {
        NavMeshModifier modifier = target.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = target.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;
    }
}
