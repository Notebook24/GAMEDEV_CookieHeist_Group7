using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class SimonColors : MonoBehaviour
{
    [SerializeField]
    private Button[] colorButtons; //red, blue, green, yellow
    [SerializeField]
    private int codeLength = 4;
    [SerializeField]
    private float flashTime = 0.35f;
    [SerializeField]
    private float flashGap = 0.15f; //KEEP ABOVE 0 OR THE SAME COLOUR TWICE LOOKS LIKE ONE FLASH
    [SerializeField]
    private float startDelay = 0.9f; //lets the prompt clear before the code plays
    [SerializeField]
    private float retryDelay = 0.6f;
    [SerializeField]
    private Color dimColor = new Color(0.35f, 0.35f, 0.35f); //the other buttons go this dark while the code plays so the lit one pops

    private Lock3_Popups oldLock;
    private Image[] buttonImages;
    private int[] code;
    private int step = 0;
    private bool ready = false;

    //helpers
    private bool playingBack = false;
    private float timeWhenPlaybackStarted = 0;
    private int lastFlash = -1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        oldLock = GetComponent<Lock3_Popups>();
        if (oldLock == null || colorButtons.Length == 0)
        {
            Debug.LogError("SIMON NEEDS LOCK 3 AND THE COLOUR BUTTONS");
            return;
        }
        oldLock.enabled = false; //we only want their buttons and sounds

        buttonImages = new Image[colorButtons.Length];
        for (int i = 0; i < colorButtons.Length; i++)
            HookButton(i);

        ready = true;
        Restart();
    }

    void OnEnable()
    {
        if (!ready) return;
        Restart();
    }

    // Update is called once per frame
    void Update()
    {
        if (!ready || !playingBack) return;
        if (Tablet.Instance != null && !Tablet.Instance.IsUp)
        {
            timeWhenPlaybackStarted += Time.deltaTime; //code waits for you to bring the tablet back up
            return;
        }
        PlayBack();
    }

    //their buttons still call lock 3 even when its turned off, so those calls get switched off here
    private void HookButton(int index)
    {
        Button button = colorButtons[index];
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        button.onClick.AddListener(() =>
        {
            Press(index);
        });

        buttonImages[index] = button.GetComponent<Image>(); //dev4s colours are in the button tint, the image is white
    }

    private void Restart()
    {
        foreach (GameObject popup in oldLock.popupPanels)
        {
            if (popup != null) popup.SetActive(false);
        }

        code = new int[codeLength];
        for (int i = 0; i < codeLength; i++)
        {
            code[i] = Random.Range(0, colorButtons.Length);
            if (i > 0 && code[i] == code[i - 1] && Random.value < 0.7f) //doubles are allowed but rare
                code[i] = (code[i] + Random.Range(1, colorButtons.Length)) % colorButtons.Length;
        }
        StartPlayBack(startDelay);
    }

    private void StartPlayBack(float delay)
    {
        step = 0;
        playingBack = true;
        lastFlash = -1;
        timeWhenPlaybackStarted = Time.time + delay;
        setProgress("WATCH...");
    }

    private void PlayBack()
    {
        float t = Time.time - timeWhenPlaybackStarted;
        if (t < 0)
        {
            lightButton(-1, true);
            return;
        }

        int index = (int)(t / (flashTime + flashGap));
        if (index >= code.Length)
        {
            lightButton(-1, false);
            playingBack = false;
            setProgress($"YOUR TURN  0 / {code.Length}");
            return;
        }

        bool lit = t - index * (flashTime + flashGap) < flashTime;
        lightButton(lit ? code[index] : -1, true);
        if (lit && index != lastFlash)
        {
            lastFlash = index;
            playCue(index, true);
        }
    }

    private void Press(int color)
    {
        if (playingBack || code == null) return;

        if (color != code[step])
        {
            playCue(step, false);
            if (GameManager.Instance != null) GameManager.Instance.PlayError();
            StartPlayBack(retryDelay); //same code again
            return;
        }

        playCue(step, true);
        step++;
        setProgress($"YOUR TURN  {step} / {code.Length}");
        if (step < code.Length) return;

        Debug.Log("SIMON CLEARED");
        if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
    }

    //HELPERS
    //lit = -1 for none, dimOthers off puts them all back to normal
    private void lightButton(int lit, bool dimOthers)
    {
        for (int i = 0; i < buttonImages.Length; i++)
        {
            buttonImages[i].color = i == lit || !dimOthers ? Color.white : dimColor; //graphic skips the rebuild if its the same colour
            buttonImages[i].transform.localScale = Vector3.one * (i == lit ? 1.15f : 1f);
        }
    }

    //uses lock 3's sounds, pitch goes up the further into the code you are
    private void playCue(int index, bool correct)
    {
        AudioClip clip = correct ? oldLock.correctStepClip : oldLock.incorrectStepClip;
        if (oldLock.sfxSource == null || clip == null) return;

        oldLock.sfxSource.pitch = 1f + index * 0.15f;
        oldLock.sfxSource.PlayOneShot(clip);
    }

    private void setProgress(string message)
    {
        if (oldLock.progressText == null || oldLock.progressText.text == message) return;
        oldLock.progressText.text = message;
    }
}
