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
    private float sprintSpeed = 4f; //MAKE SURE THIS IS FASTER THAN MOM'S CHASE SPEED OR RUNNING IS POINTLESS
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
    [SerializeField]
    private float spottedTurnTime = 0.3f; //when mom spots you, how long the head takes to turn to her and back
    [SerializeField]
    private float spottedHoldTime = 0.7f; //time looking at her gasp, KEEP TURN x2 + HOLD SHORTER THAN MOMS CHASE WARNING
    [SerializeField]
    private float momEyeHeight = 1.6f;

    private CharacterController controller;
    private Transform cameraTransform;
    private float pitch = 0;
    private float verticalVelocity = 0;
    private bool crouching = false;
    private bool sprinting = false;
    private float currentHeight;
    private bool spotted = false;
    private float timeWhenSpotted = 0;
    private Quaternion bodyBeforeSpotted;
    private Quaternion cameraBeforeSpotted;

    public bool IsCrouching => crouching;
    public bool IsSprinting => sprinting;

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

        if (MomAI.Instance != null)
        {
            MomAI.Instance.onToddlerSpotted.AddListener(() =>
            {
                spotted = true;
                sprinting = false;
                timeWhenSpotted = Time.time;
                bodyBeforeSpotted = transform.rotation;
                cameraBeforeSpotted = cameraTransform.localRotation;
            });
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (cameraTransform == null) return;
        if (!isGamePlaying()) return;

        if (spotted)
        {
            LookAtMom();
            return;
        }

        Crouch(); //runs with the tablet up too, so hiding under a table keeps you down

        if (isTabletUp())
        {
            sprinting = false;
            return;
        }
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

    //frozen, head turns to mom so you see her gasp, then back to where you were looking
    private void LookAtMom()
    {
        float t = Time.time - timeWhenSpotted;
        if (t >= spottedTurnTime * 2 + spottedHoldTime || MomAI.Instance == null)
        {
            transform.rotation = bodyBeforeSpotted;
            cameraTransform.localRotation = cameraBeforeSpotted;
            spotted = false;
            return;
        }

        float amount = 1;
        if (t < spottedTurnTime)
            amount = t / spottedTurnTime;
        else if (t > spottedTurnTime + spottedHoldTime)
            amount = 1 - (t - spottedTurnTime - spottedHoldTime) / spottedTurnTime;
        amount = Mathf.SmoothStep(0, 1, amount);

        Vector3 toMom = MomAI.Instance.transform.position + Vector3.up * momEyeHeight - cameraTransform.position;
        Vector3 flat = new Vector3(toMom.x, 0, toMom.z);
        if (flat.sqrMagnitude < 0.001f) return;

        float lookPitch = -Mathf.Atan2(toMom.y, flat.magnitude) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Slerp(bodyBeforeSpotted, Quaternion.LookRotation(flat), amount);
        cameraTransform.localRotation = Quaternion.Slerp(cameraBeforeSpotted, Quaternion.Euler(lookPitch, 0, 0), amount);
    }

    private void Move()
    {
        Vector2 input = readMoveInput();
        sprinting = isSprintHeld() && !crouching && input.sqrMagnitude > 0;

        float speed = walkSpeed;
        if (crouching) speed = crouchSpeed;
        else if (sprinting) speed = sprintSpeed;

        Vector3 move = transform.right * input.x + transform.forward * input.y;
        move = Vector3.ClampMagnitude(move, 1) * speed;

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

    private bool isSprintHeld()
    {
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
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
