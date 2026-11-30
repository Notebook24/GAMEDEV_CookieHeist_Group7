using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Screens")]
    public GameObject titleScreen;
    public GameObject[] lockPanels; // the apps, a random one each round
    public GameObject winScreen;
    public GameObject loseScreen;
    public GameObject failScreen; // covers the tablet for a bit after an app times out

    [Header("HUD & End Text")]
    public GameObject hudBar;
    public TMP_Text timerText;
    public TMP_Text stageText;
    public TMP_Text winSummaryText;
    public TMP_Text loseReasonText;
    public TMP_Text warningText;
    public TMP_Text promptText; // the big word that flashes when an app starts
    public string[] appPrompts; // MAKE SURE THIS LINES UP WITH lockPanels
    public Image stimMeterFill;

    [Header("Audio & Particles")]
    public AudioSource sfxSource;
    public AudioClip clickClip;
    public AudioClip errorClip;
    public AudioClip unlockClip;
    public AudioClip failBlareClip;
    public AudioClip confiscatedClip;
    public ParticleSystem confettiParticles;

    [Header("Game Settings")]
    public float timeLimit = 45f; // time for the first app
    public float timeShrinkPerApp = 1.5f;
    public float minTimeLimit = 8f;
    public int appsToWin = 10;
    public float stimDrainUp = 1.5f; // per second with the tablet up
    public float stimDrainDown = 3f; // MAKE SURE THIS IS FASTER THAN stimDrainUp OR HIDING IS FREE
    public float stimRefill = 35f;
    public float failStimPenalty = 10f;
    public float lowStimWarning = 25f;
    public float stimDrainSprint = 2f; // on top of stimDrainDown, running away costs you
    public float promptTime = 0.9f;
    public float hurryTime = 3f; // timer goes red under this
    public float failScreenTime = 3f; // how long FAILED stays up, the punishment for letting the timer run out

    [Header("Toddler")]
    public ToddlerMovement toddler;

    private int currentLockIndex = -1;
    private int appsCleared = 0;
    private float timeRemaining;
    private float currentTimeLimit;
    private float stim = 100f;
    private bool isPlaying = false;
    private float timeWhenPrompted = -100f;
    private bool failing = false;
    private float timeWhenFailed = 0f;

    public bool IsPlaying => isPlaying;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ShowOnly(titleScreen);
        hudBar.SetActive(false);
        if (failScreen != null) failScreen.SetActive(false);

        if (MomAI.Instance != null)
        {
            MomAI.Instance.onToddlerCaught.AddListener(() =>
            {
                TriggerLose("TABLET CONFISCATED");
            });

            // tablet drops on its own so the player can run straight away
            MomAI.Instance.onToddlerSpotted.AddListener(() =>
            {
                if (Tablet.Instance != null) Tablet.Instance.SetUp(false);
            });
        }
    }

    void Update()
    {
        if (!isPlaying) return;

        UpdateStim();
        UpdateWarning();
        UpdatePrompt();
        if (stim <= 0f)
        {
            TriggerLose("BORED. TOUCHED GRASS.");
            return;
        }

        if (failing)
        {
            UpdateFail();
            return;
        }

        if (!IsTabletUp()) return; // the app timer pauses while the tablet is down

        timeRemaining -= Time.deltaTime;
        ShowTimer();

        if (timeRemaining <= 0f)
        {
            FailCurrentLock();
        }
    }

    public void StartGame()
    {
        if (isPlaying) return;

        PlayClick();
        currentTimeLimit = timeLimit;
        appsCleared = 0;
        stim = 100f;
        isPlaying = true;
        hudBar.SetActive(true);
        LoadNextLock();

        if (Tablet.Instance != null) Tablet.Instance.SetUp(true);
    }

    public void CompleteCurrentLock()
    {
        if (!isPlaying || failing) return;

        if (sfxSource != null && unlockClip != null) sfxSource.PlayOneShot(unlockClip);
        if (confettiParticles != null) confettiParticles.Play();

        appsCleared++;
        stim = Mathf.Min(stim + stimRefill, 100f);

        if (appsCleared >= appsToWin)
        {
            TriggerWin();
        }
        else
        {
            currentTimeLimit = Mathf.Max(minTimeLimit, currentTimeLimit - timeShrinkPerApp);
            LoadNextLock();
        }
    }

    // never the same app twice in a row
    private void LoadNextLock()
    {
        int next = Random.Range(0, lockPanels.Length);
        if (lockPanels.Length > 1)
        {
            while (next == currentLockIndex)
                next = Random.Range(0, lockPanels.Length);
        }
        currentLockIndex = next;

        timeRemaining = currentTimeLimit;
        ShowTimer();
        ShowOnly(null); // turning it off first so OnEnable resets it even if its the same one
        ShowOnly(lockPanels[currentLockIndex]);
        stageText.text = $"APP {appsCleared + 1} / {appsToWin}";
        ShowPrompt();
    }

    private void ShowPrompt()
    {
        if (promptText == null || appPrompts == null || currentLockIndex >= appPrompts.Length) return;

        promptText.text = appPrompts[currentLockIndex];
        promptText.gameObject.SetActive(true);
        timeWhenPrompted = Time.time;
    }

    private void UpdatePrompt()
    {
        if (promptText == null || !promptText.gameObject.activeSelf) return;

        float t = (Time.time - timeWhenPrompted) / promptTime;
        if (t >= 1f)
        {
            promptText.gameObject.SetActive(false);
            return;
        }
        promptText.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(t * Mathf.PI)); // little punch in and out
    }

    // warioware style, whole seconds only
    private void ShowTimer()
    {
        timerText.text = Mathf.CeilToInt(Mathf.Max(0f, timeRemaining)).ToString();
        timerText.color = timeRemaining <= hurryTime ? new Color(1f, 0.3f, 0.25f) : Color.white;
    }

    // timer ran out, blare goes off where the toddler is and you get a different app
    private void FailCurrentLock()
    {
        Debug.Log("APP FAILED");
        if (sfxSource != null && failBlareClip != null) sfxSource.PlayOneShot(failBlareClip);

        if (MomAI.Instance != null && Camera.main != null)
        {
            MomAI.Instance.HearNoise(Camera.main.transform.position);
        }

        stim -= failStimPenalty;
        failing = true;
        timeWhenFailed = Time.time;
        if (failScreen != null) failScreen.SetActive(true);
    }

    // the next app only shows up once the FAILED screen is done
    private void UpdateFail()
    {
        float t = Time.time - timeWhenFailed;
        if (t < failScreenTime)
        {
            if (failScreen != null) failScreen.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Max(0f, 1f - t * 4f)); // little shake in
            return;
        }

        failing = false;
        if (failScreen != null) failScreen.SetActive(false);
        LoadNextLock();
    }

    private void UpdateStim()
    {
        stim -= (IsTabletUp() ? stimDrainUp : stimDrainDown) * Time.deltaTime;
        if (toddler != null && toddler.IsSprinting) stim -= stimDrainSprint * Time.deltaTime;
        if (stimMeterFill != null) stimMeterFill.fillAmount = Mathf.Max(0f, stim) / 100f;
    }

    private void UpdateWarning()
    {
        if (warningText == null) return;

        string message = "";
        if (MomAI.Instance != null && MomAI.Instance.getCurrentState() == MomAI.State.Chasing)
            message = "SHE SAW YOU!! SHIFT TO RUN!!";
        else if (MomAI.Instance != null && MomAI.Instance.IsSpotting)
            message = "SHE'S LOOKING!! TABLET DOWN!!";
        else if (stim <= lowStimWarning)
            message = "STIM LOW!! NEED CONTENT!!";

        if (warningText.text != message) warningText.text = message;
    }

    private void TriggerWin()
    {
        isPlaying = false;
        hudBar.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);
        if (failScreen != null) failScreen.SetActive(false);
        if (winSummaryText != null)
        {
            winSummaryText.text = $"{appsCleared} APPS CLEARED WITH {stim:F0}% STIM LEFT";
        }
        if (Tablet.Instance != null) Tablet.Instance.SetUp(false);
        ShowOnly(winScreen);
    }

    private void TriggerLose(string reason)
    {
        if (!isPlaying) return;

        isPlaying = false;
        hudBar.SetActive(false);
        if (promptText != null) promptText.gameObject.SetActive(false);
        if (failScreen != null) failScreen.SetActive(false);
        if (sfxSource != null && confiscatedClip != null) sfxSource.PlayOneShot(confiscatedClip);
        else PlayError();

        if (loseReasonText != null) loseReasonText.text = reason;
        if (Tablet.Instance != null) Tablet.Instance.SetUp(false);
        ShowOnly(loseScreen);
    }

    private bool IsTabletUp()
    {
        return Tablet.Instance == null || Tablet.Instance.IsUp;
    }

    private void ShowOnly(GameObject target)
    {
        titleScreen.SetActive(target == titleScreen);
        winScreen.SetActive(target == winScreen);
        loseScreen.SetActive(target == loseScreen);

        foreach (GameObject panel in lockPanels)
        {
            if (panel != null) panel.SetActive(panel == target);
        }
    }

    public void PlayClick()
    {
        if (sfxSource != null && clickClip != null) sfxSource.PlayOneShot(clickClip);
    }

    public void PlayError()
    {
        if (sfxSource != null && errorClip != null) sfxSource.PlayOneShot(errorClip);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
