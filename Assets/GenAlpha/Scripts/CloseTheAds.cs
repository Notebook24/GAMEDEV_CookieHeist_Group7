using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CloseTheAds : MonoBehaviour
{
    [SerializeField]
    private RectTransform[] ads; //EACH ONE NEEDS A BUTTON, A "Close" BUTTON CHILD AND AN "AdText" CHILD
    [SerializeField]
    private TMP_Text counterText;
    [SerializeField]
    private AudioSource sfxSource;
    [SerializeField]
    private AudioClip popClip;
    [SerializeField]
    private int adsToShow = 6;
    [SerializeField]
    private int maxExtraAds = 3; //misclicks pop more ads, but only this many
    [SerializeField]
    private float minPopGap = 0.25f;
    [SerializeField]
    private float maxPopGap = 0.4f;
    [SerializeField]
    private float startDelay = 0.5f;
    [SerializeField]
    private Vector2 spawnArea = new Vector2(320, 190); //how far from the middle an ad can land, KEEP ADS INSIDE THE SCREEN
    [SerializeField]
    private string[] adTexts = { "YOU WON A FREE TABLET!!", "DOWNLOAD MORE RAM", "1 WEIRD TRICK FOR NAPS", "HOT SNACKS IN YOUR AREA", "CANDY 90% OFF!!!", "YOUR TABLET HAS 3 VIRUSES", "SUBSCRIBE OR ELSE", "MOM HATES THIS APP" };
    [SerializeField]
    private Color[] adColors;

    private int popped = 0;
    private int toPop = 0;
    private bool done = false;

    //helpers
    private float nextPop = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (ads.Length == 0 || counterText == null)
        {
            Debug.LogError("CLOSE THE ADS NEEDS ADS AND A COUNTER");
            return;
        }

        foreach (RectTransform ad in ads)
            HookAd(ad);
    }

    void OnEnable()
    {
        foreach (RectTransform ad in ads)
            ad.gameObject.SetActive(false);

        popped = 0;
        toPop = adsToShow;
        done = false;
        nextPop = Time.time + startDelay;
        updateCounter();
    }

    // Update is called once per frame
    void Update()
    {
        if (done || popped >= toPop) return;
        if (Time.time < nextPop) return;

        PopAd();
    }

    private void HookAd(RectTransform ad)
    {
        Button body = ad.GetComponent<Button>();
        Transform close = ad.Find("Close");
        if (body == null || close == null)
        {
            Debug.LogError("AD IS MISSING ITS BUTTONS " + ad.name);
            return;
        }

        body.onClick.AddListener(() =>
        {
            Misclick();
        });
        close.GetComponent<Button>().onClick.AddListener(() =>
        {
            CloseAd(ad);
        });
    }

    //waits for a free one if theyre all on screen
    private void PopAd()
    {
        nextPop = Time.time + Random.Range(minPopGap, maxPopGap);

        RectTransform ad = freeAd();
        if (ad == null) return;

        ad.anchoredPosition = new Vector2(Random.Range(-spawnArea.x, spawnArea.x), Random.Range(-spawnArea.y, spawnArea.y));
        ad.Find("AdText").GetComponent<TMP_Text>().text = adTexts[Random.Range(0, adTexts.Length)];
        if (adColors.Length > 0) ad.GetComponent<Image>().color = adColors[Random.Range(0, adColors.Length)];
        MoveCloseButton(ad.Find("Close") as RectTransform);
        ad.gameObject.SetActive(true);
        ad.SetAsLastSibling();
        popped++;
        updateCounter();

        if (sfxSource != null && popClip != null)
        {
            sfxSource.pitch = Random.Range(0.9f, 1.3f);
            sfxSource.PlayOneShot(popClip);
        }
    }

    //X ends up in a random corner so you cant just click the same spot
    private void MoveCloseButton(RectTransform close)
    {
        Vector2 corner = new Vector2(Random.value < 0.5f ? 0 : 1, Random.value < 0.5f ? 0 : 1);
        close.anchorMin = corner;
        close.anchorMax = corner;
        close.pivot = corner;
        close.anchoredPosition = new Vector2(corner.x == 0 ? 8 : -8, corner.y == 0 ? 8 : -8);
    }

    private void CloseAd(RectTransform ad)
    {
        if (done) return;

        ad.gameObject.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.PlayClick();
        updateCounter();

        if (popped < toPop || openAds() > 0) return;

        done = true;
        Debug.Log("ADS CLEARED");
        if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
    }

    //clicking the ad itself opens another one, like a real ad
    private void Misclick()
    {
        if (done) return;

        if (GameManager.Instance != null) GameManager.Instance.PlayError();
        if (toPop - adsToShow >= maxExtraAds) return;

        toPop++;
        if (popped >= toPop - 1) nextPop = Time.time; //pops straight away
        updateCounter();
    }

    //HELPERS
    private RectTransform freeAd()
    {
        foreach (RectTransform ad in ads)
        {
            if (!ad.gameObject.activeSelf) return ad;
        }
        return null;
    }

    private int openAds()
    {
        int count = 0;
        foreach (RectTransform ad in ads)
        {
            if (ad.gameObject.activeSelf) count++;
        }
        return count;
    }

    private void updateCounter()
    {
        counterText.text = $"ADS LEFT: {toPop - popped + openAds()}";
    }
}
