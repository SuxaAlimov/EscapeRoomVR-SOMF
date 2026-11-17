
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public float moveSpeed = 3.2f;
    public float mouseSensitivity = 2f;
    [Min(0.1f)] public float jumpHeight = 0.85f;
    public Transform playerCamera;

    private CharacterController controller;
    private float verticalVelocity;
    private float cameraPitch;
    private PlayerHiding playerHiding;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        playerHiding = GetComponent<PlayerHiding>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        PlayerInteraction input=PlayerInteraction.Active;
        if (GameMenu.IsVisible || (input!=null && (input.IsVR || input.IsGameOver || input.InputSuspended)) || !Application.isFocused)
        {
            verticalVelocity=0f;
            HandleCursor();
            return;
        }
        // Mouse look
        float mouseX =
            DesktopInput.LookDelta.x * mouseSensitivity;

        float mouseY =
            DesktopInput.LookDelta.y * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, -80f, 80f);

        if (playerCamera != null)
        {
            playerCamera.localRotation =
                Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        if ((playerHiding != null && (playerHiding.IsHidden || playerHiding.IsTransitioning)) || !controller.enabled)
        {
            verticalVelocity = 0f;
            HandleCursor();
            return;
        }

        // WASD movement
        float x = DesktopInput.Move.x;
        float z = DesktopInput.Move.y;

        Vector3 move =
            transform.right * x + transform.forward * z;

        move = Vector3.ClampMagnitude(move, 1f);

        if (controller.isGrounded)
        {
            if(verticalVelocity<0f)verticalVelocity=-2f;
            // Grounded edge press: no double-jump and no automatic repeat while held.
            if(DesktopInput.Pressed(KeyCode.Space))
                verticalVelocity=Mathf.Sqrt(2f*jumpHeight*Mathf.Max(0f,-Physics.gravity.y));
        }

        verticalVelocity +=
            Physics.gravity.y * Time.deltaTime;

        Vector3 velocity =
            move * moveSpeed +
            Vector3.up * verticalVelocity;

        CollisionFlags contact=controller.Move(velocity * Time.deltaTime);
        if((contact & CollisionFlags.Above)!=0 && verticalVelocity>0f)
            verticalVelocity=0f;

        HandleCursor();
    }

    public void ResetLookPitch()
    {
        cameraPitch=0f;
        if(playerCamera!=null)playerCamera.localRotation=Quaternion.identity;
    }

    public void ResetVerticalVelocity()
    {
        verticalVelocity = 0f;
    }

    private void HandleCursor()
    {
        if(GameMenu.IsVisible)return;
        if (DesktopInput.Pressed(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (DesktopInput.Clicked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
