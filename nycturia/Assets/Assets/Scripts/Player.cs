using UnityEngine;

/// <summary>
/// Slow first-person walking with a camera that turns only while the mouse is moving.
/// Disable this component to freeze the player, e.g. while the laptop is open.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Walking speed in metres per second.")]
    [SerializeField, Min(0f)] private float walkSpeed = 1.2f;

    [Header("Looking")]
    [Tooltip("Camera placed at the player's eyes, as a child of this object.")]
    [SerializeField] private Transform playerCamera;

    [Tooltip("Tells this script whether the cursor is free or locked.")]
    [SerializeField] private CursorClickController cursorController;

    [Tooltip("Degrees turned per unit of mouse movement.")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 2f;

    [Tooltip("How far the player can look up or down, in degrees.")]
    [SerializeField, Range(0f, 89f)] private float maxPitch = 60f;

    [Tooltip("Seconds used to even out mouse movement. Higher is smoother but stops less sharply.")]
    [SerializeField, Range(0f, 0.2f)] private float lookSmoothTime = 0.03f;

    private CharacterController body;
    private float pitch;
    private Vector2 smoothedMouse;

    private void Awake()
    {
        body = GetComponent<CharacterController>();
    }

    private void OnDisable()
    {
        // Forget any leftover turning, so the camera doesn't drift when the player regains control.
        smoothedMouse = Vector2.zero;
    }

    private void Update()
    {
        // While the cursor is free (Tab), the mouse moves the cursor instead of the camera.
        if (cursorController.IsCursorActive)
        {
            smoothedMouse = Vector2.zero;
        }
        else
        {
            Look(new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")), Time.deltaTime);
        }

        Walk(new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical")));
    }

    /// <summary>Turns the body left or right and tilts only the camera up or down.</summary>
    private void Look(Vector2 mouseMovement, float deltaTime)
    {
        // Evens out uneven mouse input at any frame rate, and settles at zero once the mouse stops.
        float blend = lookSmoothTime > 0f ? 1f - Mathf.Exp(-deltaTime / lookSmoothTime) : 1f;
        smoothedMouse = Vector2.Lerp(smoothedMouse, mouseMovement, blend);

        transform.Rotate(0f, smoothedMouse.x * mouseSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - smoothedMouse.y * mouseSensitivity, -maxPitch, maxPitch);
        playerCamera.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Walk(Vector2 input)
    {
        // Clamping stops diagonal walking from being faster.
        Vector3 direction = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);

        // SimpleMove applies gravity and frame time itself.
        body.SimpleMove(direction * walkSpeed);
    }
}
