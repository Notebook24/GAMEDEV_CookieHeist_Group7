using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class ToddlerMovement : MonoBehaviour
{
    [SerializeField]
    private float walkSpeed = 2f;
    [SerializeField]
    private float crouchSpeed = 1f;
    [SerializeField]
    private float lookSensitivity = 0.1f;
    [SerializeField]
    private float maxLookAngle = 80f;
    [SerializeField]
    private float gravity = -20f;
    [SerializeField]
    private float standHeight = 1f;
    [SerializeField]
    private float crouchHeight = 0.5f; //MAKE SURE THIS FITS UNDER THE TABLES AND BEDS
    [SerializeField]
    private float eyeOffset = 0.12f; //how far below the top of the head the camera sits
    [SerializeField]
    private float crouchSmoothing = 10f;

    private CharacterController controller;
    private Transform cameraTransform;
    private float pitch = 0;
    private float verticalVelocity = 0;
    private bool crouching = false;
    private float currentHeight;

    public bool IsCrouching => crouching;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        controller = GetComponent<CharacterController>();

        Camera camera = GetComponentInChildren<Camera>();
        if (camera == null)
        {
            Debug.LogError("TODDLER NEEDS A CAMERA CHILD");
            return;
        }
        cameraTransform = camera.transform;

        currentHeight = standHeight;
        setHeight(currentHeight);
    }

    // Update is called once per frame
    void Update()
    {
        if (cameraTransform == null) return;
        if (!isGamePlaying()) return;

        Crouch(); //runs with the tablet up too, so hiding under a table keeps you down

        if (isTabletUp()) return;
        Look();
        Move();
    }

    private void Look()
    {
        if (Mouse.current == null) return;

        Vector2 delta = Mouse.current.delta.ReadValue() * lookSensitivity;
        transform.Rotate(Vector3.up * delta.x);

        pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    private void Move()
    {
        Vector2 input = readMoveInput();
        Vector3 move = transform.right * input.x + transform.forward * input.y;
        move = Vector3.ClampMagnitude(move, 1) * (crouching ? crouchSpeed : walkSpeed);

        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    //ctrl (or c) toggles, holding ctrl while clicking the tablet is a pain
    private void Crouch()
    {
        if (Keyboard.current != null && (Keyboard.current.leftCtrlKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame))
        {
            if (!crouching)
                crouching = true;
            else if (isRoomToStand())
                crouching = false;
            else
                Debug.Log("NO ROOM TO STAND");
        }

        float targetHeight = crouching ? crouchHeight : standHeight;
        if (Mathf.Abs(currentHeight - targetHeight) < 0.001f) return;

        currentHeight = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * crouchSmoothing);
        setHeight(currentHeight);
    }

    private Vector2 readMoveInput()
    {
        if (Keyboard.current == null) return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) input.y += 1;
        if (Keyboard.current.sKey.isPressed) input.y -= 1;
        if (Keyboard.current.dKey.isPressed) input.x += 1;
        if (Keyboard.current.aKey.isPressed) input.x -= 1;
        return input;
    }

    //spherecast starts inside our own controller so it doesnt hit ourselves
    private bool isRoomToStand()
    {
        float radius = controller.radius * 0.9f;
        Vector3 start = transform.position + Vector3.up * (radius + 0.05f);
        return !Physics.SphereCast(start, radius, Vector3.up, out RaycastHit hit, standHeight - radius * 2, ~0, QueryTriggerInteraction.Ignore);
    }

    private void setHeight(float height)
    {
        controller.height = height;
        controller.center = new Vector3(0, height / 2, 0);
        cameraTransform.localPosition = new Vector3(0, height - eyeOffset, 0);
    }

    //HELPERS
    private bool isGamePlaying()
    {
        return GameManager.Instance == null || GameManager.Instance.IsPlaying;
    }

    private bool isTabletUp()
    {
        return Tablet.Instance != null && Tablet.Instance.IsUp;
    }
}
