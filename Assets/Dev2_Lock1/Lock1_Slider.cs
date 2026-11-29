using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class Lock1_Slider : MonoBehaviour
{
    [SerializeField]
    private Slider gateSlider;
    [SerializeField]
    private TMP_Text statusText;
    [SerializeField]
    private float maxSlideSpeed = 0.9f; //SLIDER VALUE PER SECOND, ANY FASTER SNAPS THE GATE SHUT
    [SerializeField]
    private float speedSmoothing = 10f; //lower = more forgiving of shaky hands
    [SerializeField]
    private float unlockValue = 0.98f;
    [SerializeField]
    private float bobAmplitude = 45f;
    [SerializeField]
    private float bobFrequency = 2.5f;
    [SerializeField]
    private float bobRandomness = 0.15f; //how much the bob speed changes each time the lock shows up
    [SerializeField]
    private float gripMargin = 30f; //how far the cursor can drift from the middle of the slider while dragging, MAKE SURE THIS IS SMALLER THAN BOB AMPLITUDE
    [SerializeField]
    private float gripGraceTime = 0.3f; //how long the cursor can be off before the grip is lost, so tiny slips dont count
    [SerializeField]
    private float snapCooldown = 1f; //KEEP ABOVE 0 OR THE BUZZER SPAMS WHILE THE MOUSE IS HELD

    private RectTransform sliderRect;
    private Vector2 startPos;
    private Camera canvasCamera;
    private bool solved = false;

    //helpers
    private float lastValue = 0;
    private float slideSpeed = 0;
    private float bobPhase = 0;
    private float bobSpeed = 0;
    private float timeWhenSnapped = -100;
    private bool gripping = false;
    private bool slipping = false;
    private float timeWhenSlipped = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (gateSlider == null || statusText == null)
        {
            Debug.LogError("LOCK 1 NEEDS GATE SLIDER AND STATUS TEXT");
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("LOCK 1 NEEDS TO BE IN A CANVAS");
            return;
        }
        canvasCamera = canvas.rootCanvas.worldCamera;

        sliderRect = gateSlider.GetComponent<RectTransform>();
        startPos = sliderRect.anchoredPosition;
    }

    void OnEnable()
    {
        if (gateSlider == null || statusText == null) return;

        solved = false;
        gripping = false;
        slipping = false;
        gateSlider.value = 0;
        gateSlider.interactable = true;
        lastValue = 0;
        slideSpeed = 0;
        setStatus("DRAG GENTLY TO THE RIGHT...");

        bobPhase = Random.Range(0, Mathf.PI * 2);
        bobSpeed = bobFrequency * Random.Range(1 - bobRandomness, 1 + bobRandomness);
    }

    // Update is called once per frame
    void Update()
    {
        if (solved || sliderRect == null || Time.deltaTime <= 0) return;

        float offsetY = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
        sliderRect.anchoredPosition = startPos + new Vector2(0, offsetY);

        bool gripLost = isGripLost(); //tracked even during the cooldown so presses dont get missed
        if (isSnapped()) return;

        if (gripLost)
        {
            SnapShut("LOST GRIP! THE GATE WIGGLED AWAY");
            return;
        }
        setStatus(slipping ? "HOLD ON! KEEP UP WITH THE GATE" : "DRAG GENTLY TO THE RIGHT...");

        float current = gateSlider.value;
        float delta = Mathf.Max(0, current - lastValue); //sliding back is always fine
        lastValue = current;
        slideSpeed = Mathf.Lerp(slideSpeed, delta / Time.deltaTime, Time.deltaTime * speedSmoothing);

        if (slideSpeed > maxSlideSpeed)
        {
            SnapShut("TOO FAST! TODDLER HANDS DETECTED");
            return;
        }

        if (current >= unlockValue)
            UnlockGate();
    }

    private void SnapShut(string message)
    {
        gateSlider.value = 0;
        gateSlider.interactable = false;
        lastValue = 0;
        slideSpeed = 0;
        timeWhenSnapped = Time.time;
        setStatus(message);
        Debug.Log("GATE SNAPPED SHUT");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.PlayError();
        }
    }

    private void UnlockGate()
    {
        solved = true;
        gateSlider.value = 1;
        setStatus("GATE UNLATCHED!");
        Debug.Log("LOCK 1 UNLOCKED");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.CompleteCurrentLock();
        }
    }

    //turns the slider back on once the cooldown is over
    //if they are still holding the mouse it jumps to the cursor and snaps again, so they have to let go
    private bool isSnapped()
    {
        if (gateSlider.interactable) return false;
        if (Time.time - timeWhenSnapped < snapCooldown) return true;

        gateSlider.interactable = true;
        lastValue = gateSlider.value;
        slideSpeed = 0;
        setStatus("DRAG GENTLY TO THE RIGHT...");
        return false;
    }

    //a grip starts when the press lands on the slider
    //its only lost once the cursor has been off it for gripGraceTime, getting back on in time resets the timer
    private bool isGripLost()
    {
        if (Mouse.current == null) return false;
        if (!Mouse.current.leftButton.isPressed)
        {
            gripping = false;
            slipping = false;
            return false;
        }

        bool nearSlider = isCursorNearSlider();
        if (Mouse.current.leftButton.wasPressedThisFrame) gripping = nearSlider;

        if (!gripping || nearSlider)
        {
            slipping = false;
            return false;
        }

        if (!slipping)
        {
            slipping = true;
            timeWhenSlipped = Time.time;
        }
        return Time.time - timeWhenSlipped >= gripGraceTime;
    }

    private bool isCursorNearSlider()
    {
        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(sliderRect, Mouse.current.position.ReadValue(), canvasCamera, out localPoint))
            return false;

        Rect area = sliderRect.rect;
        return Mathf.Abs(localPoint.x - area.center.x) <= area.width / 2 + gripMargin
            && Mathf.Abs(localPoint.y - area.center.y) <= gripMargin;
    }

    //HELPERS
    //wont set the text if its already showing it, since Update calls this every frame
    private void setStatus(string message)
    {
        if (statusText.text == message) return;
        statusText.text = message;
    }
}
