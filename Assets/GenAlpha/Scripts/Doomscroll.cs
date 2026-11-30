using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class Doomscroll : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    [SerializeField]
    private RectTransform card;
    [SerializeField]
    private Image cardVideo;
    [SerializeField]
    private TMP_Text cardText;
    [SerializeField]
    private TMP_Text counterText;
    [SerializeField]
    private int scrollsNeeded = 5;
    [SerializeField]
    private float flickDistance = 100f; //how far up you have to drag, in canvas units
    [SerializeField]
    private float wheelCooldown = 0.3f; //trackpads send a lot of scroll at once, this makes one swipe count once
    [SerializeField]
    private float slideSpeed = 14f;
    [SerializeField]
    private float doneDelay = 0.5f; //time to see the good video before the app ends
    [SerializeField]
    private string[] boringTitles = { "how to fold towels (3 hrs)", "grandpa reviews soup", "TAX TIPS 2026", "a cat (seen it)", "quiet library ambience", "weather for tomorrow", "learn cursive!!" };
    [SerializeField]
    private Sprite[] videoImages; //MAKE SURE THESE LINE UP WITH boringTitles, a title without a picture just gets a colour
    [SerializeField]
    private string finalTitle = "PEAK CONTENT!!";
    [SerializeField]
    private Sprite finalImage;
    [SerializeField]
    private Color[] videoColors;

    private Canvas canvas;
    private int scrolls = 0;
    private bool done = false;
    private int lastVideo = -1;
    private Sprite blankSprite;

    //helpers
    private float dragged = 0;
    private bool flickUsed = false;
    private float lastWheel = -100;
    private float timeWhenDone = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        canvas = GetComponentInParent<Canvas>();
        if (card == null || cardText == null || counterText == null || canvas == null)
        {
            Debug.LogError("DOOMSCROLL NEEDS A CARD, TEXTS AND A CANVAS");
            return;
        }
        if (cardVideo != null) blankSprite = cardVideo.sprite;
        OnEnable();
    }

    void OnEnable()
    {
        if (canvas == null) return;

        scrolls = 0;
        done = false;
        card.anchoredPosition = Vector2.zero;
        showVideo(pickVideo());
        updateCounter();
    }

    // Update is called once per frame
    void Update()
    {
        if (canvas == null) return;

        card.anchoredPosition = Vector2.Lerp(card.anchoredPosition, Vector2.zero, Time.deltaTime * slideSpeed);

        if (done)
        {
            if (Time.time - timeWhenDone >= doneDelay) Finish();
            return;
        }
        CheckWheel();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragged = 0;
        flickUsed = false;
    }

    //one flick per drag, so you have to let go and swipe again
    public void OnDrag(PointerEventData eventData)
    {
        if (done || flickUsed) return;

        dragged += eventData.delta.y / canvas.rootCanvas.scaleFactor;
        if (dragged < flickDistance) return;

        flickUsed = true;
        NextVideo();
    }

    private void CheckWheel()
    {
        if (Mouse.current == null) return;
        if (Tablet.Instance != null && !Tablet.Instance.IsUp) return; //the wheel doesnt go through the canvas so check it ourselves
        if (Time.time - lastWheel < wheelCooldown) return;
        if (Mathf.Abs(Mouse.current.scroll.ReadValue().y) < 0.1f) return;

        lastWheel = Time.time;
        NextVideo();
    }

    private void NextVideo()
    {
        scrolls++;
        updateCounter();
        card.anchoredPosition = new Vector2(0, -card.rect.height); //new one slides in from the bottom
        if (GameManager.Instance != null) GameManager.Instance.PlayClick();

        if (scrolls < scrollsNeeded)
        {
            showVideo(pickVideo());
            return;
        }

        setCard(finalTitle, finalImage);
        done = true;
        timeWhenDone = Time.time;
    }

    private void Finish()
    {
        timeWhenDone = Mathf.Infinity; //so it only finishes once, OnEnable resets it
        Debug.Log("FEED SCROLLED");
        if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
    }

    private void showVideo(int index)
    {
        setCard(boringTitles[index], index < videoImages.Length ? videoImages[index] : null);
    }

    //HELPERS
    //never the same video twice in a row
    private int pickVideo()
    {
        int index = Random.Range(0, boringTitles.Length);
        if (boringTitles.Length > 1)
        {
            while (index == lastVideo)
                index = Random.Range(0, boringTitles.Length);
        }
        lastVideo = index;
        return index;
    }

    //no picture just shows a coloured block
    private void setCard(string title, Sprite image)
    {
        cardText.text = title;
        if (cardVideo == null) return;

        if (image == null)
        {
            cardVideo.sprite = blankSprite;
            cardVideo.type = Image.Type.Sliced;
            if (videoColors.Length > 0) cardVideo.color = videoColors[Random.Range(0, videoColors.Length)];
            return;
        }

        cardVideo.sprite = image;
        cardVideo.type = Image.Type.Simple;
        cardVideo.preserveAspect = true; //portrait screenshots dont get squashed
        cardVideo.color = Color.white;
    }

    private void updateCounter()
    {
        counterText.text = $"SCROLLS LEFT: {Mathf.Max(0, scrollsNeeded - scrolls)}";
    }
}
