using UnityEngine;
using UnityEngine.UI;

public class SwapOnClick : MonoBehaviour
{
    [SerializeField]
    private Button unlockButton;
    [SerializeField]
    private RectTransform otherButton; //the one it trades places with
    [SerializeField]
    private float swapChance = 0.5f; //TURN OFF THE HOVER SWAP ON LOCK 2 OR THEY FIGHT EACH OTHER

    private RectTransform unlockRect;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (unlockButton == null || otherButton == null)
        {
            Debug.LogError("SWAP ON CLICK NEEDS BOTH BUTTONS");
            return;
        }
        unlockRect = unlockButton.GetComponent<RectTransform>();

        unlockButton.onClick.AddListener(() =>
        {
            if (Random.value > swapChance) return;

            Vector2 temp = unlockRect.anchoredPosition;
            unlockRect.anchoredPosition = otherButton.anchoredPosition;
            otherButton.anchoredPosition = temp;
        });
    }
}
