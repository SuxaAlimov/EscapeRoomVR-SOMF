using UnityEngine;

// Keep burning trees/corpses emitting upward even while their parent falls over.
public class HorrorFireMotion : MonoBehaviour
{
    private Light glow;
    private float intensity,seed;
    private void Awake(){seed=Random.Range(0f,100f);}
    private void LateUpdate()
    {
        transform.rotation=Quaternion.identity;
        if(transform.parent!=null)
        {
            Vector3 scale=transform.parent.lossyScale;
            transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(scale.x)),1/Mathf.Max(.001f,Mathf.Abs(scale.y)),1/Mathf.Max(.001f,Mathf.Abs(scale.z)));
        }
        if(glow==null){glow=GetComponent<Light>();if(glow!=null)intensity=glow.intensity;}
        if(glow!=null)glow.intensity=intensity*(.78f+Mathf.PerlinNoise(seed,Time.time*8)*.4f);
    }
}
