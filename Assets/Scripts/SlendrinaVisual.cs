using UnityEngine;

[DefaultExecutionOrder(-200)]
public class SlendrinaVisual : MonoBehaviour
{
    public Transform model;
    public float height = 1.9f;
    [Range(0.4f, 1f)] public float widthScale = 0.72f;

    private void Awake()
    {
        if (model == null) return;
        MeshRenderer placeholder = GetComponent<MeshRenderer>();
        if (placeholder != null) placeholder.enabled = false;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y < 0.0001f) return;
        model.localScale *= height / bounds.size.y;
        model.localScale = Vector3.Scale(model.localScale, new Vector3(widthScale, 1f, widthScale));
        bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        model.position += new Vector3(transform.position.x - bounds.center.x,
            transform.position.y - bounds.min.y, transform.position.z - bounds.center.z);
    }
}
