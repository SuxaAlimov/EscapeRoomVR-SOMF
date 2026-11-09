using UnityEngine;

[DefaultExecutionOrder(500)]
public class HorrorCameraImpact : MonoBehaviour
{
    private Vector3 applied;
    private float until,duration,amplitude;
    public void Pulse(float strength,float seconds){amplitude=Mathf.Max(amplitude,strength);duration=Mathf.Max(.01f,seconds);until=Time.time+duration;}
    private void LateUpdate()
    {
        transform.localPosition-=applied;applied=Vector3.zero;
        float remaining=until-Time.time;if(remaining<=0){amplitude=0;return;}
        applied=new Vector3(Mathf.Sin(Time.time*71),Mathf.Sin(Time.time*53),Mathf.Cos(Time.time*67))*(amplitude*Mathf.Clamp01(remaining/duration));transform.localPosition+=applied;
    }
    private void OnDisable(){transform.localPosition-=applied;applied=Vector3.zero;}
}
