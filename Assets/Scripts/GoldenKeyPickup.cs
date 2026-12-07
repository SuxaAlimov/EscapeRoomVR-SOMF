using UnityEngine;
[DefaultExecutionOrder(-200)]
public class GoldenKeyPickup : MonoBehaviour
{
    private Vector3 origin;
    private bool held;
    public bool IsHeld => held;
    public void Consume()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    private void Start() { origin=transform.position;InteractableHint.Attach(gameObject); }
    private void Update()
    {
        if(held)return;
        transform.position=origin+Vector3.up*Mathf.Sin(Time.time*1.7f)*0.055f;
        transform.Rotate(Vector3.up,35f*Time.deltaTime,Space.World);
        if(!PlayerInteraction.TryPickup(transform,2.4f,KeyCode.E))return;
        PlayerInteraction input=PlayerInteraction.Active;
        Transform hand=input!=null && input.IsVR && input.LeftHand!=null ? input.LeftHand : PlayerInteraction.CameraTransform;
        if(hand==null)return;
        held=true;
        foreach(Collider c in GetComponentsInChildren<Collider>())c.enabled=false;
        transform.SetParent(hand,false);
        bool vr=input!=null && input.IsVR;
        transform.localPosition=vr?new Vector3(0,-.025f,.10f):new Vector3(-.32f,-.23f,.5f);
        transform.localRotation=vr?Quaternion.Euler(-90,0,0):Quaternion.identity;
        QuestKeyFlow.Active.TakeFinalKey();
    }
}
