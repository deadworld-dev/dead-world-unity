
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3.2f;
    [SerializeField] private float runSpeed = 5.2f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private Transform cameraRoot;

    private CharacterController controller;
    private Vector2 moveInput;
    private float verticalVelocity;
    private bool runHeld;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    public void SetMoveInput(Vector2 value)
    {
        moveInput = Vector2.ClampMagnitude(value, 1f);
    }

    public void SetRunHeld(bool value)
    {
        runHeld = value;
    }

    private void Update()
    {
        Vector3 forward = cameraRoot ? cameraRoot.forward : transform.forward;
        Vector3 right = cameraRoot ? cameraRoot.right : transform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 horizontal =
            (forward * moveInput.y + right * moveInput.x) *
            (runHeld ? runSpeed : walkSpeed);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }
}
