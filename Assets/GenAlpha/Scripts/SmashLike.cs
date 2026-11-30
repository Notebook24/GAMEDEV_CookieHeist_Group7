using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class SmashLike : MonoBehaviour
{
    [SerializeField]
    private Button heart;
    [SerializeField]
    private TMP_Text counterText;
    [SerializeField]
    private AudioSource sfxSource;
    [SerializeField]
    private AudioClip likeClip;
    [SerializeField]
    private int likesNeeded = 12;
    [SerializeField]
    private int likesPerHop = 3; //how many hits before the heart jumps somewhere else
    [SerializeField]
    private Vector2 hopArea = new Vector2(380, 190); //KEEP THE HEART INSIDE THE SCREEN
    [SerializeField]
    private float popScale = 1.3f;
    [SerializeField]
    private float popTime = 0.12f;

    private RectTransform heartRect;
    private int likes = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (heart == null || counterText == null)
        {
            Debug.LogError("SMASH LIKE NEEDS A HEART AND A COUNTER");
            return;
        }

        heartRect = heart.GetComponent<RectTransform>();
        heart.onClick.AddListener(() =>
        {
            Like();
        });
        OnEnable();
    }

    void OnEnable()
    {
        if (heartRect == null) return;

        likes = 0;
        heartRect.anchoredPosition = Vector2.zero;
        heartRect.localScale = Vector3.one;
        updateCounter();
    }

    void OnDisable()
    {
        StopAllCoroutines();
    }

    private void Like()
    {
        if (likes >= likesNeeded) return;

        likes++;
        updateCounter();
        if (sfxSource != null && likeClip != null)
        {
            sfxSource.pitch = 1f + likes * 0.06f; //gets higher as you go
            sfxSource.PlayOneShot(likeClip);
        }

        if (likes >= likesNeeded)
        {
            Debug.Log("LIKES SMASHED");
            if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
            return;
        }

        if (likes % likesPerHop == 0)
            heartRect.anchoredPosition = new Vector2(Random.Range(-hopArea.x, hopArea.x), Random.Range(-hopArea.y, hopArea.y));

        StopAllCoroutines();
        StartCoroutine(pop());
    }

    private IEnumerator pop()
    {
        float t = 0;
        while (t < popTime)
        {
            t += Time.deltaTime;
            heartRect.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, t / popTime);
            yield return null;
        }
        heartRect.localScale = Vector3.one;
    }

    //HELPERS
    private void updateCounter()
    {
        counterText.text = $"LIKES: {likes} / {likesNeeded}";
    }
}
