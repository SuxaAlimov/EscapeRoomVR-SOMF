using UnityEngine;

public class FlashlightPickup : MonoBehaviour
{
    [Header("References")]
    public Transform playerCamera;
    public Light flashlightLight;
    public Renderer lens;
    public Material lensOff;
    public Material lensOn;

    [Header("Pickup Settings")]
    public float pickupDistance = 2f;
    public KeyCode pickupKey = KeyCode.E;
    public KeyCode toggleKey = KeyCode.F;

    [Header("Position In Hand")]
    public Vector3 handPosition = new Vector3(0.32f, -0.28f, 0.5f);
    public Vector3 handRotation = Vector3.zero;
    public Vector3 vrHandPosition = new Vector3(0f, -0.08f, 0.08f);

    private bool isPickedUp;
    private Camera playerCam;

    private void Awake()
    {
        InteractableHint.Attach(gameObject);
        if(flashlightLight==null)flashlightLight=GetComponentInChildren<Light>(true);
        foreach(Light light in GetComponentsInChildren<Light>(true))light.enabled=false;
        SetPower(false);
    }

    private void SetPower(bool on,string actor="player")
    {
        bool changed=flashlightLight!=null && flashlightLight.enabled!=on;
        if(flashlightLight!=null)flashlightLight.enabled=on;
        if(changed)EscapeRoom.Research.ResearchEvents.Emit("flashlight_toggle",this,on?"on":"off",actor:actor);
        if(lens!=null && lensOff!=null && lensOn!=null)lens.sharedMaterial=on?lensOn:lensOff;
    }

    private void Start()
    {
        if (playerCamera != null)
            playerCam = playerCamera.GetComponent<Camera>();
        if (playerCam == null)
            playerCam = Camera.main;
        if (playerCam != null)
            playerCamera = playerCam.transform;

        if (flashlightLight == null)
            flashlightLight = GetComponentInChildren<Light>(true);
        if (flashlightLight != null)
            SetPower(false);
        else
            Debug.LogError("FlashlightPickup: Assign a flashlight Light.", this);

        if (playerCam == null)
            Debug.LogError("FlashlightPickup: Assign PlayerCamera with a Camera component.", this);
    }

    private void Update()
    {
        if (isPickedUp)
        {
            if (flashlightLight != null && PlayerInteraction.TogglePressed(toggleKey))
                SetPower(!flashlightLight.enabled);
            return;
        }
        Transform activeView = PlayerInteraction.CameraTransform;
        if (activeView != null) playerCamera = activeView;
        if (playerCamera == null || !PlayerInteraction.Pressed(pickupKey))
            return;

        if (PlayerInteraction.TryInteract(transform, pickupDistance, pickupKey))
            PickUpFlashlight();
    }

    public bool IsHeld => isPickedUp;
    public void DropForHaunting(Vector3 position,Quaternion rotation)
    {
        isPickedUp=false;SetPower(false,"system");transform.SetParent(null,true);transform.SetPositionAndRotation(position,rotation);
        EscapeRoom.Research.ResearchEvents.Emit("flashlight_drop",this,"drop","success","haunting",actor:"system");
        foreach(Rigidbody body in GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.useGravity=false;body.detectCollisions=false;}
        foreach(Collider shape in GetComponentsInChildren<Collider>(true))shape.enabled=false;
        BoxCollider pickup=GetComponent<BoxCollider>();if(pickup==null)pickup=gameObject.AddComponent<BoxCollider>();
        pickup.center=Vector3.zero;pickup.size=new Vector3(.18f,.18f,.6f);pickup.isTrigger=false;pickup.enabled=true;
        Physics.SyncTransforms();
    }

    private void PickUpFlashlight()
    {
        isPickedUp = true;
        EscapeRoom.Research.ResearchEvents.Emit("flashlight_pickup",this,"pickup");

        foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.detectCollisions = false;
        }
        foreach (Collider itemCollider in GetComponentsInChildren<Collider>(true))
            itemCollider.enabled = false;

        PlayerInteraction input = PlayerInteraction.Active;
        Transform hand = input != null && input.IsVR && input.RightHand != null
            ? input.RightHand : playerCamera;
        transform.SetParent(hand, false);
        transform.localPosition = input != null && input.IsVR
            ? vrHandPosition : handPosition;
        transform.localRotation = Quaternion.Euler(handRotation);

        if (flashlightLight != null)
        {
            flashlightLight.transform.rotation = hand.rotation;
            SetPower(true);
        }
    }
}
