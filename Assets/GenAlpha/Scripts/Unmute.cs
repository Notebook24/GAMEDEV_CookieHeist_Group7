using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class Unmute : MonoBehaviour, IDragHandler
{
    [SerializeField]
    private RectTransform bar;
    [SerializeField]
    private Image fill;
    [SerializeField]
    private TMP_Text volumeText;
    [SerializeField]
    private AudioSource music; //LOOPING 2D SOURCE, ITS VOLUME FOLLOWS THE BAR
    [SerializeField]
    private float dragGain = 0.45f; //how much one full bar width of dragging adds
    [SerializeField]
    private float decayRate = 0.3f; //per second, MAKE SURE THIS IS SLOWER THAN A PLAYER CAN DRAG OR ITS IMPOSSIBLE
    [SerializeField]
    private float winVolume = 0.98f;

    private Canvas canvas;
    private float volume = 0;
    private bool done = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        canvas = GetComponentInParent<Canvas>();
        if (bar == null || fill == null || volumeText == null || canvas == null)
        {
            Debug.LogError("UNMUTE NEEDS A BAR, FILL, TEXT AND A CANVAS");
            return;
        }
    }

    void OnEnable()
    {
        volume = 0;
        done = false;
        if (music != null)
        {
            music.volume = 0;
            music.Play();
        }
    }

    void OnDisable()
    {
        if (music != null) music.Stop();
    }

    // Update is called once per frame
    void Update()
    {
        if (canvas == null || done) return;

        volume = Mathf.Max(0, volume - decayRate * Time.deltaTime);
        showVolume();
    }

    //only dragging right counts, so you crank it like a wheel
    public void OnDrag(PointerEventData eventData)
    {
        if (canvas == null || done) return;

        float dx = eventData.delta.x / canvas.rootCanvas.scaleFactor;
        volume = Mathf.Min(1, volume + Mathf.Max(0, dx) / bar.rect.width * dragGain);
        showVolume();
        if (volume < winVolume) return;

        done = true;
        Debug.Log("VOLUME MAXED");
        if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
    }

    //HELPERS
    private void showVolume()
    {
        fill.fillAmount = volume;
        if (music != null) music.volume = volume;
        volumeText.text = volume < 0.05f ? "MUTED" : $"VOLUME {Mathf.RoundToInt(volume * 100)}%";
    }
}
