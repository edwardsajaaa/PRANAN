using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InspectionUI : MonoBehaviour
{
    [Header("UI Containers")]
    public GameObject inspectionPanel;

    [Header("Clue Information Elements")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI categoryText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI statusLogText;

    [Header("Hotspot / Dwell Feedback")]
    public Image dwellProgressBar;
    public GameObject hotspotIndicator;

    [Header("Action Buttons")]
    public Button saveToJournalButton;
    public Button closeButton;
    public TextMeshProUGUI closeButtonText;
    public Button collectButton;
    public TextMeshProUGUI collectButtonText;

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        EnsureCanvasGroup();

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        if (saveToJournalButton != null)
        {
            saveToJournalButton.onClick.AddListener(OnSaveToJournalClicked);
        }

        if (collectButton != null)
        {
            collectButton.onClick.AddListener(OnCollectClicked);
        }

        if (closeButtonText != null)
        {
            closeButtonText.text = "[Q] Kembali";
        }

        Hide();
    }

    public void Show(InteractableObject clue)
    {
        if (inspectionPanel != null) inspectionPanel.SetActive(true);

        if (titleText != null) titleText.text = clue.GetDisplayClueName();
        if (categoryText != null) categoryText.text = $"Kategori: {clue.category}";
        if (descriptionText != null) descriptionText.text = clue.clueDescription;

        if (collectButton != null)
        {
            collectButton.gameObject.SetActive(clue.isCollectable);
            if (closeButton != null)
            {
                var closeRect = closeButton.GetComponent<RectTransform>();
                var collectRect = collectButton.GetComponent<RectTransform>();
                if (clue.isCollectable)
                {
                    if (closeRect != null)
                    {
                        closeRect.anchoredPosition = new Vector2(-110, 32);
                        closeRect.sizeDelta = new Vector2(200, 42);
                    }
                    if (collectRect != null)
                    {
                        collectRect.anchoredPosition = new Vector2(110, 32);
                        collectRect.sizeDelta = new Vector2(200, 42);
                    }
                }
                else
                {
                    if (closeRect != null)
                    {
                        closeRect.anchoredPosition = new Vector2(0, 32);
                        closeRect.sizeDelta = new Vector2(240, 42);
                    }
                }
            }
        }

        if (statusLogText != null)
        {
            if (clue.isCollectable)
            {
                statusLogText.text = "Putar & periksa titik tanda anomali (klik), atau tekan [F] Ambil untuk mengamankan bukti...";
            }
            else
            {
                statusLogText.text = "Putar & zoom objek, lalu klik titik tanda anomali untuk memeriksa detail...";
            }
            statusLogText.color = Color.white;
        }

        SetSaveButtonState(false);
        UpdateDwellProgress(0f);
    }

    public void EnsureCanvasGroup()
    {
        if (inspectionPanel != null && canvasGroup == null)
        {
            canvasGroup = inspectionPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = inspectionPanel.AddComponent<CanvasGroup>();
            }
        }
    }

    public void SetAlpha(float alpha)
    {
        EnsureCanvasGroup();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
            canvasGroup.interactable = alpha >= 0.85f;
            canvasGroup.blocksRaycasts = alpha >= 0.85f;
        }
    }

    public void Hide()
    {
        if (inspectionPanel != null) inspectionPanel.SetActive(false);
        SetAlpha(1f);
        UpdateDwellProgress(0f);
    }

    public void UpdateDwellProgress(float progress)
    {
        if (dwellProgressBar != null)
        {
            dwellProgressBar.fillAmount = progress;
            dwellProgressBar.gameObject.SetActive(progress > 0.01f);
        }
    }

    public void SetSaveButtonState(bool isUnlocked)
    {
        if (saveToJournalButton != null)
        {
            saveToJournalButton.interactable = isUnlocked;
        }
    }

    public void OnHotspotIdentified(AnomalyHotspot hotspot)
    {
        SetSaveButtonState(true);

        if (statusLogText != null)
        {
            statusLogText.text = $"[ANOMALI TERVERIFIKASI]\n{hotspot.anomalyTitle}: {hotspot.anomalyObservationLog}";
            statusLogText.color = Color.yellow;
        }
    }

    private void OnCloseClicked()
    {
        if (ClueInspector.Instance != null)
        {
            ClueInspector.Instance.CloseInspection();
        }
    }

    private void OnSaveToJournalClicked()
    {
        Debug.Log("[Jurnal Investigasi] Bukti dan anomali forensik berhasil dicatat ke dalam jurnal!");
        if (ClueInspector.Instance != null)
        {
            ClueInspector.Instance.SaveAndClose();
        }
    }

    private void OnCollectClicked()
    {
        if (ClueInspector.Instance != null)
        {
            ClueInspector.Instance.TryCollectActiveClue();
        }
    }
}
