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

    [Header("HUD & End Text")]
    public GameObject hudBar;
    public TMP_Text timerText;
    public TMP_Text stageText;
    public TMP_Text winSummaryText;
    public TMP_Text loseReasonText;
    public TMP_Text warningText;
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
    public float stimDrainDown = 5f; // MAKE SURE THIS IS FASTER THAN stimDrainUp OR HIDING IS FREE
    public float stimRefill = 35f;
    public float failStimPenalty = 10f;
    public float lowStimWarning = 25f;

    private int currentLockIndex = -1;
    private int appsCleared = 0;
    private float timeRemaining;
    private float currentTimeLimit;
    private float stim = 100f;
    private bool isPlaying = false;

    public bool IsPlaying => isPlaying;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        ShowOnly(titleScreen);
        hudBar.SetActive(false);

        if (MomAI.Instance != null)
        {
            MomAI.Instance.onToddlerCaught.AddListener(() =>
            {
                TriggerLose("TABLET CONFISCATED");
            });
        }
    }

    void Update()
    {
        if (!isPlaying) return;

        UpdateStim();
        UpdateWarning();
        if (stim <= 0f)
        {
            TriggerLose("BORED. TOUCHED GRASS.");
            return;
        }

        if (!IsTabletUp()) return; // the app timer pauses while the tablet is down

        timeRemaining -= Time.deltaTime;
        timerText.text = $"{Mathf.Max(0f, timeRemaining):F1}s";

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
        if (!isPlaying) return;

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
        timerText.text = $"{timeRemaining:F1}s";
        ShowOnly(null); // turning it off first so OnEnable resets it even if its the same one
        ShowOnly(lockPanels[currentLockIndex]);
        stageText.text = $"APP {appsCleared + 1} / {appsToWin}";
    }

    // timer ran out, blare goes off where the toddler is and the app starts over
    private void FailCurrentLock()
    {
        Debug.Log("APP FAILED");
        if (sfxSource != null && failBlareClip != null) sfxSource.PlayOneShot(failBlareClip);

        if (MomAI.Instance != null && Camera.main != null)
        {
            MomAI.Instance.HearNoise(Camera.main.transform.position);
        }

        stim -= failStimPenalty;
        timeRemaining = currentTimeLimit;
        ShowOnly(null);
        ShowOnly(lockPanels[currentLockIndex]);
    }

    private void UpdateStim()
    {
        stim -= (IsTabletUp() ? stimDrainUp : stimDrainDown) * Time.deltaTime;
        if (stimMeterFill != null) stimMeterFill.fillAmount = Mathf.Max(0f, stim) / 100f;
    }

    private void UpdateWarning()
    {
        if (warningText == null) return;

        string message = "";
        if (MomAI.Instance != null && MomAI.Instance.IsSpotting)
            message = "SHE'S LOOKING!! TABLET DOWN!!";
        else if (stim <= lowStimWarning)
            message = "STIM LOW!! NEED CONTENT!!";

        if (warningText.text != message) warningText.text = message;
    }

    private void TriggerWin()
    {
        isPlaying = false;
        hudBar.SetActive(false);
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
