using UnityEngine;
using TMPro;

public class Lock3_Popups : MonoBehaviour
{
    public TMP_Text progressText;
    public GameObject[] popupPanels; // 3 fake ad/distraction panels
    public float popupInterval = 2.2f;

    private readonly int[] targetSequence = { 0, 1, 2, 3 }; // Red, Blue, Green, Yellow
    private int currentStep = 0;
    private float spawnTimer = 0f;

    void OnEnable()
    {
        currentStep = 0;
        spawnTimer = 1.0f;
        UpdateProgress();
        foreach (GameObject popup in popupPanels)
        {
            if (popup != null) popup.SetActive(false);
        }
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= popupInterval)
        {
            spawnTimer = 0f;
            SpawnRandomPopup();
        }
    }

    // Wire buttons with IDs: 0=Red, 1=Blue, 2=Green, 3=Yellow
    public void OnColorButtonPressed(int colorIndex)
    {
        if (currentStep >= targetSequence.Length) return; //to not have any errors when clicking the buttons if winning screen is not shown

        if (colorIndex == targetSequence[currentStep])
        {
            currentStep++;
            UpdateProgress();
            if (GameManager.Instance != null) GameManager.Instance.PlayClick();

            if (currentStep >= targetSequence.Length)
            {
                if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
            }
        }
        else
        {
            currentStep = 0;
            UpdateProgress();
            if (GameManager.Instance != null) GameManager.Instance.PlayError();
        }
    }

    public void ClosePopup(GameObject popup)
    {
        popup.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.PlayClick();
    }

    private void SpawnRandomPopup()
    {
        if (popupPanels.Length == 0) return;
        GameObject chosen = popupPanels[Random.Range(0, popupPanels.Length)];
        RectTransform rt = chosen.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(Random.Range(-220f, 220f), Random.Range(-90f, 70f));
        chosen.SetActive(true);
    }

    private void UpdateProgress()
    {
        progressText.text = $"SEQUENCE: {currentStep} / {targetSequence.Length}";
    }
}
