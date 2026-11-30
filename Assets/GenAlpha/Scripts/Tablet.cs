using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class Tablet : MonoBehaviour
{
    [SerializeField]
    private float toggleCooldown = 0.25f; //KEEP AROUND THE ANIMATOR TRANSITION LENGTH SO SPACE SPAM DOESNT FLICKER IT

    public UnityEvent onRaised = new UnityEvent();
    public UnityEvent onLowered = new UnityEvent();

    public static Tablet Instance { get; private set; }

    private Animator animator;
    private CanvasGroup screenGroup;
    private bool isUp = false;

    //helpers
    private float lastToggle = -100;

    public bool IsUp => isUp;

    void Awake()
    {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("TABLET NEEDS AN ANIMATOR");
            return;
        }

        screenGroup = GetComponent<CanvasGroup>();
        if (screenGroup == null)
        {
            Debug.LogError("TABLET NEEDS A CANVAS GROUP");
            return;
        }

        SetUp(false);
    }

    // Update is called once per frame
    void Update()
    {
        updateCursor();

        if (animator == null || screenGroup == null) return;
        if (!isGamePlaying()) return;
        if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) return;
        if (Time.time - lastToggle < toggleCooldown) return;

        lastToggle = Time.time;
        SetUp(!isUp);
    }

    /// <summary>
    /// Raises or lowers the tablet. IsUp flips straight away so the player isnt punished for the animation.
    /// </summary>
    public void SetUp(bool up)
    {
        if (animator == null || screenGroup == null) return;

        isUp = up;
        animator.SetBool("IsUp", up);
        screenGroup.interactable = up;
        screenGroup.blocksRaycasts = up;

        if (up)
            onRaised.Invoke();
        else
            onLowered.Invoke();
        Debug.Log(up ? "TABLET UP" : "TABLET DOWN");
    }

    //HELPERS
    //cursor is locked for walking around, free for the tablet and menus
    private void updateCursor()
    {
        bool locked = isGamePlaying() && !isUp;
        CursorLockMode mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState == mode) return;

        Cursor.lockState = mode;
        Cursor.visible = !locked;
    }

    private bool isGamePlaying()
    {
        return GameManager.Instance == null || GameManager.Instance.IsPlaying;
    }
}
