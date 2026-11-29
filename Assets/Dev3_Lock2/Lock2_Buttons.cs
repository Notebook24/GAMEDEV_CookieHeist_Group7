using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class Lock2_Buttons : MonoBehaviour, IPointerEnterHandler
{
    public RectTransform unlockButtonRect;
    public RectTransform relockButtonRect;
    public TMP_Text counterText;
    public int clicksRequired = 3;
    [Range(0f, 1f)] public float swapChance = 0.65f;

    private int remainingClicks;

    void OnEnable()
    {
        if (unlockButtonRect == null || relockButtonRect == null || counterText == null)
        {
            Debug.LogError("Lock2_Buttons has EMPTY fields on: " + gameObject.name + " | scene: " + gameObject.scene.name, this);
            return;
        }
        remainingClicks = clicksRequired;
        UpdateLabel();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Random.value <= swapChance)
        {
            Vector2 temp = unlockButtonRect.anchoredPosition;
            unlockButtonRect.anchoredPosition = relockButtonRect.anchoredPosition;
            relockButtonRect.anchoredPosition = temp;
        }
    }

    public void OnUnlockClicked()
    {
        remainingClicks--;
        if (GameManager.Instance != null) GameManager.Instance.PlayClick();

        if (remainingClicks <= 0)
        {
            if (GameManager.Instance != null) GameManager.Instance.CompleteCurrentLock();
        }
        else
        {
            UpdateLabel();
        }
    }

    public void OnRelockClicked()
    {
        remainingClicks = clicksRequired;
        UpdateLabel();
        if (GameManager.Instance != null) GameManager.Instance.PlayError();
    }

    private void UpdateLabel()
    {
        counterText.text = $"UNLOCKS NEEDED: {remainingClicks}";
    }
}