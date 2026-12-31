using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public enum ClueEvidenceType
{
    General,
    PermitDocument,
    ManMadeEquipment,
    NaturalEvidence
}

[System.Serializable]
public class JournalEntry
{
    public string clueName;
    public string category;
    public string observationLog;
    public string timestamp;
    public ClueEvidenceType evidenceType;
    public bool isCollected;
}

public class JournalManager : MonoBehaviour
{
    private static JournalManager instance;
    public static JournalManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<JournalManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("JournalManager");
                    instance = go.AddComponent<JournalManager>();
                }
            }
            return instance;
        }
    }

    private enum DeductionClueTag
    {
        None,
        BoundarySign,
        NaturalFallenLog,
        EbonyStump,
        ExcavatorLogbook,
        PermitDocument
    }

    [Header("STADI 2025 Investigation Boolean Variables")]
    public bool hasDocumentClue = false;
    public bool hasPhysicalClue = false;
    public bool hasPermitFraud = false;
    public bool hasManMadeClue = false;
    public bool hasNaturalClue = false;

    [Header("Meja Deduksi (Eureka Moment) Conclusions")]
    [Tooltip("Deduksi 1: Tunggul Bekas Gergaji Mesin + Buku Log Ekskavator = Alibi Bencana Alam Palsu")]
    public bool hasDeducedFakeDisaster = false;
    [Tooltip("Deduksi 2: Papan Batas Hutan Lindung + Surat Izin Kedaluwarsa 2021 = Kejahatan Korporasi & Manipulasi Izin")]
    public bool hasDeducedCorporateFraud = false;

    [Header("Journal Data")]
    public List<JournalEntry> recordedEntries = new List<JournalEntry>();

    [Header("Key Input")]
    public KeyCode toggleKey = KeyCode.J;
    public KeyCode secondaryToggleKey = KeyCode.Tab;
    public KeyCode closeKey = KeyCode.Q;

    [Header("UI Containers")]
    public GameObject journalCanvas;
    public GameObject journalPanel;
    public TextMeshProUGUI statusSummaryText;
    public TextMeshProUGUI clueListText;
    public TextMeshProUGUI stadiEducationalText;
    public Button closeButton;

    // Runtime Deduction Board UI references
    private RectTransform clueCardsContainer;
    private TextMeshProUGUI emptyCluesText;
    private TextMeshProUGUI slotAText;
    private TextMeshProUGUI slotBText;
    private Image slotABackground;
    private Image slotBBackground;
    private Button combineButton;
    private Image combineButtonImage;
    private TextMeshProUGUI combineButtonText;
    private TextMeshProUGUI deductionFeedbackText;
    private TextMeshProUGUI conclusion1TitleText;
    private TextMeshProUGUI conclusion1BodyText;
    private Image conclusion1Bg;
    private TextMeshProUGUI conclusion2TitleText;
    private TextMeshProUGUI conclusion2BodyText;
    private Image conclusion2Bg;

    // Minimalist Exploration Corner HUD & Save Toast
    private GameObject hudHintRoot;
    private TextMeshProUGUI hudHintText;
    private GameObject toastRoot;
    private TextMeshProUGUI toastText;
    private CanvasGroup toastCanvasGroup;
    private float toastTimer = 0f;

    private JournalEntry selectedSlotA;
    private JournalEntry selectedSlotB;
    private bool isJournalOpen = false;
    private TMP_FontAsset cachedFont;

    public bool IsJournalOpen => isJournalOpen;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Start()
    {
        EnsureJournalUI();
        if (!isJournalOpen && journalPanel != null)
        {
            journalPanel.SetActive(false);
        }
        UpdateHudVisibility();
    }

    private void Update()
    {
        UpdateHudVisibility();
        UpdateToastTimer();

        if (PrologueController.IsPrologueRunning) return;

        bool pressedToggle = Input.GetKeyDown(toggleKey) || Input.GetKeyDown(secondaryToggleKey);
        if (pressedToggle)
        {
            if (GameStateManager.Instance == null) return;

            if (GameStateManager.Instance.CurrentState == GameState.Exploration)
            {
                OpenJournal();
            }
            else if (GameStateManager.Instance.CurrentState == GameState.Journal)
            {
                CloseJournal();
            }
        }
        else if (isJournalOpen && (Input.GetKeyDown(closeKey) || Input.GetKeyDown(KeyCode.Escape)))
        {
            CloseJournal();
        }
    }

    public void RecordEvidence(string name, string category, string log, ClueEvidenceType type, bool collected)
    {
        if (string.IsNullOrWhiteSpace(name)) return;

        switch (type)
        {
            case ClueEvidenceType.PermitDocument:
                hasDocumentClue = true;
                hasPermitFraud = true;
                break;
            case ClueEvidenceType.ManMadeEquipment:
                hasPhysicalClue = true;
                hasManMadeClue = true;
                break;
            case ClueEvidenceType.NaturalEvidence:
                hasNaturalClue = true;
                break;
        }

        bool isNewEntry = false;
        JournalEntry existing = recordedEntries.Find(e => string.Equals(e.clueName, name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            if (!string.IsNullOrEmpty(log)) existing.observationLog = log;
            if (collected) existing.isCollected = true;
            if (existing.evidenceType == ClueEvidenceType.General && type != ClueEvidenceType.General)
            {
                existing.evidenceType = type;
            }
        }
        else
        {
            isNewEntry = true;
            JournalEntry newEntry = new JournalEntry
            {
                clueName = name,
                category = category,
                observationLog = string.IsNullOrEmpty(log) ? "Barang bukti fisik telah diperiksa di lokasi." : log,
                timestamp = DateTime.Now.ToString("HH:mm:ss"),
                evidenceType = type,
                isCollected = collected
            };
            recordedEntries.Add(newEntry);
        }

        EnsureJournalUI();
        UpdateJournalDisplay();

        if (isNewEntry)
        {
            ShowEvidenceToast($"Bukti dicatat: {name}  —  Tekan [Tab / J] untuk Meja Deduksi");
        }

        Debug.Log($"[JournalManager] Bukti dicatat: {name} (DocumentClue={hasDocumentClue}, PhysicalClue={hasPhysicalClue}, PermitFraud={hasPermitFraud}, ManMade={hasManMadeClue}, Natural={hasNaturalClue})");
    }

    public void OpenJournal()
    {
        EnsureJournalUI();
        isJournalOpen = true;

        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(GameState.Journal);
        }

        UpdateJournalDisplay();
        if (journalPanel != null) journalPanel.SetActive(true);
        UpdateHudVisibility();
    }

    public void CloseJournal()
    {
        isJournalOpen = false;
        if (journalPanel != null) journalPanel.SetActive(false);

        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Journal)
        {
            GameStateManager.Instance.SetState(GameState.Exploration);
        }
        UpdateHudVisibility();
    }

    public void UpdateJournalDisplay()
    {
        int unlockedDeductions = (hasDeducedFakeDisaster ? 1 : 0) + (hasDeducedCorporateFraud ? 1 : 0);

        if (statusSummaryText != null)
        {
            string docStatus = (hasDocumentClue || hasPermitFraud)
                ? "<color=#81C784>[TERVERIFIKASI]</color> Izin Konsesi"
                : "<color=#E57373>[BELUM]</color> Dokumen Izin";
            string trackStatus = (hasPhysicalClue || hasManMadeClue)
                ? "<color=#81C784>[TERVERIFIKASI]</color> Fisik / Alat Berat"
                : "<color=#E57373>[BELUM]</color> Bukti Fisik";
            string natStatus = hasNaturalClue
                ? "<color=#81C784>[TERCATAT]</color> Alami"
                : "<color=#9E9E9E>[OPSIONAL]</color> Alami";
            string dedStatus = unlockedDeductions == 2
                ? "<color=#FFD54F>2/2 LENGKAP</color>"
                : $"<color=#FFD54F>{unlockedDeductions}/2 TERBUKA</color>";

            statusSummaryText.text =
                $"DOKUMEN: {docStatus}   |   FISIK: {trackStatus}   |   ALAMI: {natStatus}   |   DEDUKSI: {dedStatus}";
        }

        if (hudHintText != null)
        {
            hudHintText.text = $"[Tab / J] Jurnal & Deduksi ({recordedEntries.Count} Bukti | {unlockedDeductions}/2)";
        }

        RebuildClueCards();
        RefreshDeductionSlotsUI();
        RefreshConclusionsUI();

        if (stadiEducationalText != null)
        {
            stadiEducationalText.text =
                "<color=#FFD54F><b>ARSIP FORENSIK STADI 2025</b></color>\n" +
                "• <b>71% Manipulasi Konsesi</b>: Pembalakan liar berlindung di balik izin kedaluwarsa & pergeseran koordinat batas Hutan Lindung.\n" +
                "• <b>Jejak Mekanis</b>: Potongan rata 90° gergaji mesin & jadwal operasi gelap alat berat membantah alibi bencana alam.\n" +
                "• <b>Kontras Alami</b>: Pohon tumbang alami akibat kemarau/petir patah berserat acak, bukan terpotong rapi.";
        }
    }

    private void OnClueCardClicked(JournalEntry entry)
    {
        if (entry == null) return;

        if (selectedSlotA == entry)
        {
            selectedSlotA = null;
        }
        else if (selectedSlotB == entry)
        {
            selectedSlotB = null;
        }
        else if (selectedSlotA == null)
        {
            selectedSlotA = entry;
        }
        else if (selectedSlotB == null)
        {
            selectedSlotB = entry;
        }
        else
        {
            selectedSlotB = entry;
        }

        SetFeedbackMessage(
            selectedSlotA != null && selectedSlotB != null
                ? "Dua bukti terpilih. Klik 'HUBUNGKAN BUKTI' untuk menarik kesimpulan deduksi."
                : "Pilih 2 barang bukti dari daftar di kiri untuk digabungkan di Meja Deduksi.",
            new Color(0.78f, 0.84f, 0.90f, 0.95f)
        );

        RebuildClueCards();
        RefreshDeductionSlotsUI();
    }

    private void ClearSlotA()
    {
        if (selectedSlotA == null) return;
        selectedSlotA = null;
        RebuildClueCards();
        RefreshDeductionSlotsUI();
    }

    private void ClearSlotB()
    {
        if (selectedSlotB == null) return;
        selectedSlotB = null;
        RebuildClueCards();
        RefreshDeductionSlotsUI();
    }

    private void ResetDeductionSelection()
    {
        selectedSlotA = null;
        selectedSlotB = null;
        SetFeedbackMessage(
            "Pilih 2 barang bukti di sebelah kiri untuk menemukan keterkaitan (Eureka Moment).",
            new Color(0.75f, 0.80f, 0.86f, 0.9f)
        );
        RebuildClueCards();
        RefreshDeductionSlotsUI();
    }

    private void TryCombineSelectedClues()
    {
        if (selectedSlotA == null || selectedSlotB == null)
        {
            SetFeedbackMessage(
                "Pilih 2 bukti berbeda terlebih dahulu pada Slot A dan Slot B.",
                new Color(1f, 0.78f, 0.4f, 1f)
            );
            return;
        }

        DeductionClueTag tagA = GetDeductionTag(selectedSlotA);
        DeductionClueTag tagB = GetDeductionTag(selectedSlotB);

        // Deduksi 1: [Tunggul Bekas Gergaji Mesin] + [Catatan Kerja Tengah Malam Ekskavator]
        if (MatchesPair(tagA, tagB, DeductionClueTag.EbonyStump, DeductionClueTag.ExcavatorLogbook))
        {
            bool alreadyDone = hasDeducedFakeDisaster;
            hasDeducedFakeDisaster = true;
            hasPhysicalClue = true;
            hasManMadeClue = true;

            SetFeedbackMessage(
                alreadyDone
                    ? "KESIMPULAN #1 SUDAH TERBUKA: Alibi Bencana Alam Palsu (Pembalakan Liar Terencana)."
                    : "EUREKA! KESIMPULAN #1 TERUNGKAP: Alibi Bencana Alam Palsu — Potongan gergaji mesin + jadwal gelap ekskavator jam 23.00–04.00 membuktikan pembalakan liar terencana!",
                new Color(0.55f, 0.95f, 0.65f, 1f)
            );

            selectedSlotA = null;
            selectedSlotB = null;
            UpdateJournalDisplay();
            return;
        }

        // Deduksi 2: [Papan Batas Hutan Lindung] + [Surat Izin Kedaluwarsa 2021]
        if (MatchesPair(tagA, tagB, DeductionClueTag.BoundarySign, DeductionClueTag.PermitDocument))
        {
            bool alreadyDone = hasDeducedCorporateFraud;
            hasDeducedCorporateFraud = true;
            hasDocumentClue = true;
            hasPermitFraud = true;

            SetFeedbackMessage(
                alreadyDone
                    ? "KESIMPULAN #2 SUDAH TERBUKA: Kejahatan Korporasi & Manipulasi Izin Konsesi."
                    : "EUREKA! KESIMPULAN #2 TERUNGKAP: Kejahatan Korporasi & Manipulasi Izin Konsesi — Batas Hutan Lindung disamarkan sementara surat izin kedaluwarsa 2021 menggeser koordinat ilegal!",
                new Color(0.55f, 0.95f, 0.65f, 1f)
            );

            selectedSlotA = null;
            selectedSlotB = null;
            UpdateJournalDisplay();
            return;
        }

        // Feedback khusus jika membandingkan pohon tumbang alami vs tunggul eboni
        if (MatchesPair(tagA, tagB, DeductionClueTag.NaturalFallenLog, DeductionClueTag.EbonyStump))
        {
            SetFeedbackMessage(
                "Kontras forensik terlihat jelas (patahan alami vs potongan rata 90°). Untuk membongkar operasi terencana mereka, gabungkan Tunggul Kayu Eboni dengan Buku Log Kerja Ekskavator!",
                new Color(1f, 0.85f, 0.45f, 1f)
            );
            return;
        }

        SetFeedbackMessage(
            "Kedua bukti ini belum saling mengunci. Petunjuk: gabungkan [Tunggul Kayu Eboni + Buku Log Ekskavator] atau [Papan Batas Hutan Lindung + Surat Izin Konsesi Palsu].",
            new Color(1f, 0.62f, 0.52f, 1f)
        );
    }

    private static bool MatchesPair(DeductionClueTag a, DeductionClueTag b, DeductionClueTag target1, DeductionClueTag target2)
    {
        return (a == target1 && b == target2) || (a == target2 && b == target1);
    }

    private static DeductionClueTag GetDeductionTag(JournalEntry entry)
    {
        if (entry == null) return DeductionClueTag.None;

        string combined = ((entry.clueName ?? "") + " " + (entry.observationLog ?? "")).ToLowerInvariant();

        if (entry.evidenceType == ClueEvidenceType.PermitDocument
            || combined.Contains("surat izin")
            || combined.Contains("konsesi")
            || combined.Contains("stempel")
            || combined.Contains("kedaluwarsa"))
        {
            return DeductionClueTag.PermitDocument;
        }

        if (combined.Contains("buku log")
            || combined.Contains("ekskavator")
            || combined.Contains("excavator")
            || combined.Contains("tengah malam")
            || combined.Contains("120 kubik"))
        {
            return DeductionClueTag.ExcavatorLogbook;
        }

        if (combined.Contains("tunggul")
            || combined.Contains("eboni")
            || combined.Contains("gergaji"))
        {
            return DeductionClueTag.EbonyStump;
        }

        if (combined.Contains("papan batas")
            || combined.Contains("batas hutan"))
        {
            return DeductionClueTag.BoundarySign;
        }

        if (entry.evidenceType == ClueEvidenceType.NaturalEvidence
            || combined.Contains("tumbang alami")
            || combined.Contains("petir"))
        {
            return DeductionClueTag.NaturalFallenLog;
        }

        return DeductionClueTag.None;
    }

    private void RebuildClueCards()
    {
        if (clueCardsContainer == null) return;

        for (int i = clueCardsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(clueCardsContainer.GetChild(i).gameObject);
        }

        bool hasEntries = recordedEntries.Count > 0;
        if (emptyCluesText != null)
        {
            emptyCluesText.gameObject.SetActive(!hasEntries);
        }

        if (!hasEntries) return;

        TMP_FontAsset font = ResolveFont();

        for (int i = 0; i < recordedEntries.Count; i++)
        {
            JournalEntry entry = recordedEntries[i];
            bool isSlotA = selectedSlotA == entry;
            bool isSlotB = selectedSlotB == entry;

            GameObject cardObj = new GameObject($"ClueCard_{i}");
            cardObj.transform.SetParent(clueCardsContainer, false);

            Image cardBg = cardObj.AddComponent<Image>();
            if (isSlotA || isSlotB)
            {
                cardBg.color = new Color(0.26f, 0.22f, 0.11f, 0.96f);
            }
            else
            {
                cardBg.color = new Color(0.11f, 0.14f, 0.17f, 0.92f);
            }

            Outline cardOutline = cardObj.AddComponent<Outline>();
            cardOutline.effectColor = (isSlotA || isSlotB)
                ? new Color(1f, 0.82f, 0.32f, 0.95f)
                : new Color(0.25f, 0.31f, 0.37f, 0.65f);
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Button cardBtn = cardObj.AddComponent<Button>();
            cardBtn.targetGraphic = cardBg;
            ColorBlock cb = cardBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cardBtn.colors = cb;

            JournalEntry captured = entry;
            cardBtn.onClick.AddListener(() => OnClueCardClicked(captured));

            VerticalLayoutGroup vlg = cardObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.spacing = 4;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            ContentSizeFitter csf = cardObj.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            string badge = GetEvidenceBadge(entry);
            string slotTag = isSlotA ? "  <color=#FFD54F>[SLOT A]</color>" : (isSlotB ? "  <color=#FFD54F>[SLOT B]</color>" : "");

            TextMeshProUGUI titleTmp = CreateTMP("Title", cardObj.transform, font, 16f, FontStyles.Bold, Color.white);
            titleTmp.text = $"{i + 1}. {entry.clueName}  {badge}{slotTag}";
            titleTmp.enableWordWrapping = true;

            string shortLog = entry.observationLog;
            if (!string.IsNullOrEmpty(shortLog) && shortLog.Length > 155)
            {
                shortLog = shortLog.Substring(0, 152) + "...";
            }

            TextMeshProUGUI logTmp = CreateTMP("Log", cardObj.transform, font, 13f, FontStyles.Italic, new Color(0.80f, 0.85f, 0.89f, 0.95f));
            logTmp.text = $"{shortLog}  <color=#78909C>({entry.timestamp})</color>";
            logTmp.enableWordWrapping = true;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(clueCardsContainer);
    }

    private static string GetEvidenceBadge(JournalEntry entry)
    {
        if (entry == null) return "";
        switch (entry.evidenceType)
        {
            case ClueEvidenceType.PermitDocument:
                return "<color=#FFCC80>[DOKUMEN]</color>";
            case ClueEvidenceType.ManMadeEquipment:
                return "<color=#EF9A9A>[FISIK / ALAT]</color>";
            case ClueEvidenceType.NaturalEvidence:
                return "<color=#A5D6A7>[ALAMI]</color>";
            default:
                return "<color=#90CAF9>[LOKASI]</color>";
        }
    }

    private void RefreshDeductionSlotsUI()
    {
        if (slotAText != null)
        {
            slotAText.text = selectedSlotA != null
                ? $"<color=#FFD54F><b>SLOT A</b></color>\n{selectedSlotA.clueName}\n<size=11><color=#90A4AE>(Klik untuk lepas)</color></size>"
                : "<color=#90A4AE><b>SLOT BUKTI A</b>\nKlik bukti di daftar kiri</color>";
        }
        if (slotABackground != null)
        {
            slotABackground.color = selectedSlotA != null
                ? new Color(0.22f, 0.19f, 0.10f, 0.95f)
                : new Color(0.08f, 0.10f, 0.13f, 0.90f);
        }

        if (slotBText != null)
        {
            slotBText.text = selectedSlotB != null
                ? $"<color=#FFD54F><b>SLOT B</b></color>\n{selectedSlotB.clueName}\n<size=11><color=#90A4AE>(Klik untuk lepas)</color></size>"
                : "<color=#90A4AE><b>SLOT BUKTI B</b>\nKlik bukti kedua di kiri</color>";
        }
        if (slotBBackground != null)
        {
            slotBBackground.color = selectedSlotB != null
                ? new Color(0.22f, 0.19f, 0.10f, 0.95f)
                : new Color(0.08f, 0.10f, 0.13f, 0.90f);
        }

        bool ready = selectedSlotA != null && selectedSlotB != null;
        if (combineButton != null) combineButton.interactable = ready;
        if (combineButtonImage != null)
        {
            combineButtonImage.color = ready
                ? new Color(0.76f, 0.56f, 0.14f, 0.96f)
                : new Color(0.18f, 0.21f, 0.25f, 0.75f);
        }
        if (combineButtonText != null)
        {
            combineButtonText.color = ready ? new Color(0.07f, 0.08f, 0.09f, 1f) : new Color(0.6f, 0.65f, 0.7f, 0.85f);
        }
    }

    private void RefreshConclusionsUI()
    {
        if (conclusion1TitleText != null && conclusion1BodyText != null && conclusion1Bg != null)
        {
            if (hasDeducedFakeDisaster)
            {
                conclusion1Bg.color = new Color(0.10f, 0.22f, 0.15f, 0.95f);
                conclusion1TitleText.text = "<color=#81C784>[TERBUKA]</color> <b>Kesimpulan 1: Alibi Bencana Alam Palsu</b>";
                conclusion1BodyText.text = "Tunggul kayu eboni bekas gergaji mesin + catatan operasi gelap ekskavator jam 23.00–04.00 membuktikan pembalakan liar terencana.";
                conclusion1BodyText.color = new Color(0.88f, 0.96f, 0.90f, 1f);
            }
            else
            {
                conclusion1Bg.color = new Color(0.09f, 0.11f, 0.14f, 0.90f);
                conclusion1TitleText.text = "<color=#90A4AE>[TERKUNCI]</color> <b>Kesimpulan 1: Pola Pembalakan Fisik</b>";
                conclusion1BodyText.text = "Gabungkan [Tunggul Bekas Gergaji Mesin] + [Buku Log Kerja Ekskavator] untuk membongkar alibi bencana alam.";
                conclusion1BodyText.color = new Color(0.68f, 0.73f, 0.78f, 0.9f);
            }
        }

        if (conclusion2TitleText != null && conclusion2BodyText != null && conclusion2Bg != null)
        {
            if (hasDeducedCorporateFraud)
            {
                conclusion2Bg.color = new Color(0.10f, 0.22f, 0.15f, 0.95f);
                conclusion2TitleText.text = "<color=#81C784>[TERBUKA]</color> <b>Kesimpulan 2: Kejahatan Korporasi & Manipulasi Izin</b>";
                conclusion2BodyText.text = "Papan batas Hutan Lindung Negara disamarkan sementara surat izin kedaluwarsa 2021 menggeser koordinat ilegal ke kawasan lindung.";
                conclusion2BodyText.color = new Color(0.88f, 0.96f, 0.90f, 1f);
            }
            else
            {
                conclusion2Bg.color = new Color(0.09f, 0.11f, 0.14f, 0.90f);
                conclusion2TitleText.text = "<color=#90A4AE>[TERKUNCI]</color> <b>Kesimpulan 2: Legalitas & Batas Kawasan</b>";
                conclusion2BodyText.text = "Gabungkan [Papan Batas Hutan Lindung] + [Surat Izin Konsesi Palsu] untuk membongkar manipulasi konsesi.";
                conclusion2BodyText.color = new Color(0.68f, 0.73f, 0.78f, 0.9f);
            }
        }
    }

    private void SetFeedbackMessage(string msg, Color color)
    {
        if (deductionFeedbackText != null)
        {
            deductionFeedbackText.text = msg;
            deductionFeedbackText.color = color;
        }
    }

    private void ShowEvidenceToast(string message)
    {
        if (toastRoot == null || toastText == null || toastCanvasGroup == null) return;
        toastText.text = message;
        toastRoot.SetActive(true);
        toastCanvasGroup.alpha = 1f;
        toastTimer = 4.2f;
    }

    private void UpdateToastTimer()
    {
        if (toastTimer <= 0f || toastRoot == null || toastCanvasGroup == null) return;

        toastTimer -= Time.unscaledDeltaTime;
        if (toastTimer <= 0f)
        {
            toastCanvasGroup.alpha = 0f;
            toastRoot.SetActive(false);
        }
        else if (toastTimer < 0.7f)
        {
            toastCanvasGroup.alpha = Mathf.Clamp01(toastTimer / 0.7f);
        }
    }

    private void UpdateHudVisibility()
    {
        if (hudHintRoot == null) return;

        bool canShowHud = !PrologueController.IsPrologueRunning
            && GameStateManager.Instance != null
            && GameStateManager.Instance.CurrentState == GameState.Exploration;

        if (hudHintRoot.activeSelf != canShowHud)
        {
            hudHintRoot.SetActive(canShowHud);
        }
    }

    private TMP_FontAsset ResolveFont()
    {
        if (cachedFont != null) return cachedFont;
        if (RadioDialogueManager.Instance != null && RadioDialogueManager.Instance.CustomFont != null)
        {
            cachedFont = RadioDialogueManager.Instance.CustomFont;
            return cachedFont;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static void EnsureEventSystemExists()
    {
        if (EventSystem.current != null) return;
        EventSystem found = FindObjectOfType<EventSystem>();
        if (found != null) return;

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();
    }

    private void EnsureJournalUI()
    {
        if (journalPanel != null) return;

        EnsureEventSystemExists();
        TMP_FontAsset font = ResolveFont();

        GameObject canvasObj = new GameObject("JournalCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        journalCanvas = canvasObj;

        // 1. Minimalist Exploration HUD Hint (Pojok Kanan Atas)
        hudHintRoot = new GameObject("JournalHudHint");
        hudHintRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform hudRect = hudHintRoot.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(1f, 1f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.pivot = new Vector2(1f, 1f);
        hudRect.anchoredPosition = new Vector2(-28f, -24f);
        hudRect.sizeDelta = new Vector2(400f, 34f);

        Image hudBg = hudHintRoot.AddComponent<Image>();
        hudBg.color = new Color(0.05f, 0.07f, 0.09f, 0.58f);
        hudBg.raycastTarget = false;

        hudHintText = CreateTMP("HudText", hudHintRoot.transform, font, 14f, FontStyles.Normal, new Color(0.92f, 0.90f, 0.80f, 0.92f));
        hudHintText.alignment = TextAlignmentOptions.Center;
        hudHintText.raycastTarget = false;
        StretchFill(hudHintText.rectTransform, 10f, 4f);

        // 2. Toast Notifikasi Bukti Tercatat (Tepat di bawah HUD Hint)
        toastRoot = new GameObject("EvidenceToast");
        toastRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform toastRect = toastRoot.AddComponent<RectTransform>();
        toastRect.anchorMin = new Vector2(1f, 1f);
        toastRect.anchorMax = new Vector2(1f, 1f);
        toastRect.pivot = new Vector2(1f, 1f);
        toastRect.anchoredPosition = new Vector2(-28f, -66f);
        toastRect.sizeDelta = new Vector2(540f, 40f);

        Image toastBg = toastRoot.AddComponent<Image>();
        toastBg.color = new Color(0.12f, 0.19f, 0.13f, 0.92f);
        toastBg.raycastTarget = false;

        Outline toastOutline = toastRoot.AddComponent<Outline>();
        toastOutline.effectColor = new Color(0.55f, 0.90f, 0.62f, 0.7f);
        toastOutline.effectDistance = new Vector2(1f, -1f);

        toastCanvasGroup = toastRoot.AddComponent<CanvasGroup>();
        toastCanvasGroup.blocksRaycasts = false;

        toastText = CreateTMP("ToastText", toastRoot.transform, font, 14f, FontStyles.Bold, new Color(0.90f, 0.98f, 0.91f, 1f));
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.raycastTarget = false;
        StretchFill(toastText.rectTransform, 12f, 4f);
        toastRoot.SetActive(false);

        // 3. Fullscreen Dim Backdrop + Journal Container
        journalPanel = new GameObject("JournalPanel");
        journalPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRect = journalPanel.AddComponent<RectTransform>();
        StretchFill(rootRect, 0f, 0f);
        Image backdropImg = journalPanel.AddComponent<Image>();
        backdropImg.color = new Color(0.02f, 0.03f, 0.04f, 0.76f);

        GameObject windowObj = new GameObject("JournalWindow");
        windowObj.transform.SetParent(journalPanel.transform, false);
        RectTransform winRect = windowObj.AddComponent<RectTransform>();
        winRect.anchorMin = new Vector2(0.055f, 0.06f);
        winRect.anchorMax = new Vector2(0.945f, 0.94f);
        winRect.offsetMin = Vector2.zero;
        winRect.offsetMax = Vector2.zero;

        Image winBg = windowObj.AddComponent<Image>();
        winBg.color = new Color(0.06f, 0.08f, 0.10f, 0.97f);

        Outline winOutline = windowObj.AddComponent<Outline>();
        winOutline.effectColor = new Color(0.85f, 0.72f, 0.38f, 0.38f);
        winOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // Header Bar
        GameObject headerObj = new GameObject("HeaderBar");
        headerObj.transform.SetParent(windowObj.transform, false);
        RectTransform hRect = headerObj.AddComponent<RectTransform>();
        hRect.anchorMin = new Vector2(0f, 0.90f);
        hRect.anchorMax = new Vector2(1f, 1f);
        hRect.offsetMin = Vector2.zero;
        hRect.offsetMax = Vector2.zero;
        Image hBg = headerObj.AddComponent<Image>();
        hBg.color = new Color(0.09f, 0.11f, 0.14f, 0.98f);

        TextMeshProUGUI titleTmp = CreateTMP("Title", headerObj.transform, font, 26f, FontStyles.Bold, new Color(0.96f, 0.85f, 0.52f, 1f));
        titleTmp.text = "JURNAL INVESTIGASI & MEJA DEDUKSI — PRANAN";
        titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform titleRect = titleTmp.rectTransform;
        titleRect.anchorMin = new Vector2(0.025f, 0f);
        titleRect.anchorMax = new Vector2(0.75f, 1f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        // Top-Right Close Button inside Header
        GameObject closeBtnObj = new GameObject("CloseButton");
        closeBtnObj.transform.SetParent(headerObj.transform, false);
        RectTransform cbRect = closeBtnObj.AddComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.80f, 0.18f);
        cbRect.anchorMax = new Vector2(0.975f, 0.82f);
        cbRect.offsetMin = Vector2.zero;
        cbRect.offsetMax = Vector2.zero;
        Image cbImg = closeBtnObj.AddComponent<Image>();
        cbImg.color = new Color(0.20f, 0.24f, 0.29f, 0.95f);
        closeButton = closeBtnObj.AddComponent<Button>();
        closeButton.onClick.AddListener(CloseJournal);

        TextMeshProUGUI cbTmp = CreateTMP("CloseLabel", closeBtnObj.transform, font, 16f, FontStyles.Bold, Color.white);
        cbTmp.text = "[Tab / J / Q] Tutup";
        cbTmp.alignment = TextAlignmentOptions.Center;
        StretchFill(cbTmp.rectTransform, 6f, 2f);

        // Status Summary Strip
        GameObject summaryBar = new GameObject("SummaryStrip");
        summaryBar.transform.SetParent(windowObj.transform, false);
        RectTransform sbRect = summaryBar.AddComponent<RectTransform>();
        sbRect.anchorMin = new Vector2(0.025f, 0.835f);
        sbRect.anchorMax = new Vector2(0.975f, 0.892f);
        sbRect.offsetMin = Vector2.zero;
        sbRect.offsetMax = Vector2.zero;
        Image sbImg = summaryBar.AddComponent<Image>();
        sbImg.color = new Color(0.08f, 0.10f, 0.13f, 0.92f);

        statusSummaryText = CreateTMP("SummaryText", summaryBar.transform, font, 15.5f, FontStyles.Bold, Color.white);
        statusSummaryText.alignment = TextAlignmentOptions.MidlineLeft;
        StretchFill(statusSummaryText.rectTransform, 16f, 4f);

        // ============================================================
        // LEFT COLUMN: DAFTAR BARANG BUKTI (SCROLLABLE CLICKABLE CARDS)
        // ============================================================
        GameObject leftPanel = new GameObject("LeftEvidenceColumn");
        leftPanel.transform.SetParent(windowObj.transform, false);
        RectTransform lpRect = leftPanel.AddComponent<RectTransform>();
        lpRect.anchorMin = new Vector2(0.025f, 0.035f);
        lpRect.anchorMax = new Vector2(0.475f, 0.818f);
        lpRect.offsetMin = Vector2.zero;
        lpRect.offsetMax = Vector2.zero;
        Image lpImg = leftPanel.AddComponent<Image>();
        lpImg.color = new Color(0.075f, 0.095f, 0.12f, 0.92f);

        TextMeshProUGUI leftHeader = CreateTMP("LeftHeader", leftPanel.transform, font, 18f, FontStyles.Bold, new Color(0.95f, 0.85f, 0.55f, 1f));
        leftHeader.text = "BARANG BUKTI TERCATAT (KLIK UNTUK PILIH)";
        leftHeader.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform lhRect = leftHeader.rectTransform;
        lhRect.anchorMin = new Vector2(0.03f, 0.91f);
        lhRect.anchorMax = new Vector2(0.97f, 0.99f);
        lhRect.offsetMin = Vector2.zero;
        lhRect.offsetMax = Vector2.zero;

        // ScrollRect for Clue Cards
        GameObject scrollObj = new GameObject("EvidenceScrollView");
        scrollObj.transform.SetParent(leftPanel.transform, false);
        RectTransform scRect = scrollObj.AddComponent<RectTransform>();
        scRect.anchorMin = new Vector2(0.025f, 0.025f);
        scRect.anchorMax = new Vector2(0.975f, 0.90f);
        scRect.offsetMin = Vector2.zero;
        scRect.offsetMax = Vector2.zero;

        ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;

        GameObject viewportObj = new GameObject("Viewport");
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform vpRect = viewportObj.AddComponent<RectTransform>();
        StretchFill(vpRect, 0f, 0f);
        Image vpImg = viewportObj.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        Mask vpMask = viewportObj.AddComponent<Mask>();
        vpMask.showMaskGraphic = false;

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(viewportObj.transform, false);
        clueCardsContainer = contentObj.AddComponent<RectTransform>();
        clueCardsContainer.anchorMin = new Vector2(0f, 1f);
        clueCardsContainer.anchorMax = new Vector2(1f, 1f);
        clueCardsContainer.pivot = new Vector2(0.5f, 1f);
        clueCardsContainer.anchoredPosition = Vector2.zero;
        clueCardsContainer.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup contentVlg = contentObj.AddComponent<VerticalLayoutGroup>();
        contentVlg.spacing = 10f;
        contentVlg.padding = new RectOffset(4, 4, 4, 12);
        contentVlg.childForceExpandWidth = true;
        contentVlg.childForceExpandHeight = false;
        contentVlg.childControlWidth = true;
        contentVlg.childControlHeight = true;

        ContentSizeFitter contentCsf = contentObj.AddComponent<ContentSizeFitter>();
        contentCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = vpRect;
        scrollRect.content = clueCardsContainer;

        emptyCluesText = CreateTMP("EmptyCluesText", viewportObj.transform, font, 16f, FontStyles.Italic, new Color(0.68f, 0.74f, 0.80f, 0.9f));
        emptyCluesText.text =
            "Belum ada barang bukti yang tercatat.\n\n" +
            "Jelajahi Hutan Lindung Rano Towa dan periksa:\n" +
            "• Papan Batas Hutan Lindung\n" +
            "• Pohon Tumbang Alami\n" +
            "• Tunggul Kayu Eboni\n" +
            "• Buku Log Kerja Ekskavator\n" +
            "• Surat Izin Konsesi Palsu";
        emptyCluesText.alignment = TextAlignmentOptions.TopLeft;
        emptyCluesText.enableWordWrapping = true;
        StretchFill(emptyCluesText.rectTransform, 14f, 14f);

        // ============================================================
        // RIGHT COLUMN: MEJA DEDUKSI (EUREKA MOMENT) + ARSIP STADI 2025
        // ============================================================
        GameObject rightPanel = new GameObject("RightDeductionColumn");
        rightPanel.transform.SetParent(windowObj.transform, false);
        RectTransform rpRect = rightPanel.AddComponent<RectTransform>();
        rpRect.anchorMin = new Vector2(0.495f, 0.035f);
        rpRect.anchorMax = new Vector2(0.975f, 0.818f);
        rpRect.offsetMin = Vector2.zero;
        rpRect.offsetMax = Vector2.zero;
        Image rpImg = rightPanel.AddComponent<Image>();
        rpImg.color = new Color(0.075f, 0.095f, 0.12f, 0.92f);

        TextMeshProUGUI rightHeader = CreateTMP("RightHeader", rightPanel.transform, font, 18f, FontStyles.Bold, new Color(0.95f, 0.85f, 0.55f, 1f));
        rightHeader.text = "MEJA DEDUKSI (HUBUNGKAN 2 BUKTI)";
        rightHeader.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform rhRect = rightHeader.rectTransform;
        rhRect.anchorMin = new Vector2(0.03f, 0.91f);
        rhRect.anchorMax = new Vector2(0.97f, 0.99f);
        rhRect.offsetMin = Vector2.zero;
        rhRect.offsetMax = Vector2.zero;

        // Slot A + "+" + Slot B
        GameObject slotAObj = CreateSlotButton("SlotA", rightPanel.transform, new Vector2(0.03f, 0.72f), new Vector2(0.46f, 0.895f), font, out slotABackground, out slotAText);
        slotAObj.GetComponent<Button>().onClick.AddListener(ClearSlotA);

        TextMeshProUGUI plusTmp = CreateTMP("PlusSymbol", rightPanel.transform, font, 32f, FontStyles.Bold, new Color(0.95f, 0.82f, 0.35f, 1f));
        plusTmp.text = "+";
        plusTmp.alignment = TextAlignmentOptions.Center;
        RectTransform plusRect = plusTmp.rectTransform;
        plusRect.anchorMin = new Vector2(0.46f, 0.72f);
        plusRect.anchorMax = new Vector2(0.54f, 0.895f);
        plusRect.offsetMin = Vector2.zero;
        plusRect.offsetMax = Vector2.zero;

        GameObject slotBObj = CreateSlotButton("SlotB", rightPanel.transform, new Vector2(0.54f, 0.72f), new Vector2(0.97f, 0.895f), font, out slotBBackground, out slotBText);
        slotBObj.GetComponent<Button>().onClick.AddListener(ClearSlotB);

        // Action Buttons Row (HUBUNGKAN BUKTI + RESET)
        GameObject combineObj = new GameObject("CombineButton");
        combineObj.transform.SetParent(rightPanel.transform, false);
        RectTransform combRect = combineObj.AddComponent<RectTransform>();
        combRect.anchorMin = new Vector2(0.03f, 0.635f);
        combRect.anchorMax = new Vector2(0.73f, 0.702f);
        combRect.offsetMin = Vector2.zero;
        combRect.offsetMax = Vector2.zero;
        combineButtonImage = combineObj.AddComponent<Image>();
        combineButtonImage.color = new Color(0.76f, 0.56f, 0.14f, 0.96f);
        combineButton = combineObj.AddComponent<Button>();
        combineButton.onClick.AddListener(TryCombineSelectedClues);

        combineButtonText = CreateTMP("CombineLabel", combineObj.transform, font, 16f, FontStyles.Bold, new Color(0.07f, 0.08f, 0.09f, 1f));
        combineButtonText.text = "HUBUNGKAN BUKTI (DEDUKSI)";
        combineButtonText.alignment = TextAlignmentOptions.Center;
        StretchFill(combineButtonText.rectTransform, 6f, 2f);

        GameObject resetObj = new GameObject("ResetButton");
        resetObj.transform.SetParent(rightPanel.transform, false);
        RectTransform rstRect = resetObj.AddComponent<RectTransform>();
        rstRect.anchorMin = new Vector2(0.75f, 0.635f);
        rstRect.anchorMax = new Vector2(0.97f, 0.702f);
        rstRect.offsetMin = Vector2.zero;
        rstRect.offsetMax = Vector2.zero;
        Image rstImg = resetObj.AddComponent<Image>();
        rstImg.color = new Color(0.18f, 0.22f, 0.27f, 0.95f);
        Button rstBtn = resetObj.AddComponent<Button>();
        rstBtn.onClick.AddListener(ResetDeductionSelection);

        TextMeshProUGUI rstTmp = CreateTMP("ResetLabel", resetObj.transform, font, 15f, FontStyles.Bold, Color.white);
        rstTmp.text = "RESET";
        rstTmp.alignment = TextAlignmentOptions.Center;
        StretchFill(rstTmp.rectTransform, 4f, 2f);

        // Feedback Banner
        GameObject fbBox = new GameObject("FeedbackBox");
        fbBox.transform.SetParent(rightPanel.transform, false);
        RectTransform fbRect = fbBox.AddComponent<RectTransform>();
        fbRect.anchorMin = new Vector2(0.03f, 0.52f);
        fbRect.anchorMax = new Vector2(0.97f, 0.622f);
        fbRect.offsetMin = Vector2.zero;
        fbRect.offsetMax = Vector2.zero;
        Image fbImg = fbBox.AddComponent<Image>();
        fbImg.color = new Color(0.05f, 0.07f, 0.09f, 0.90f);

        deductionFeedbackText = CreateTMP("FeedbackText", fbBox.transform, font, 14f, FontStyles.Normal, new Color(0.78f, 0.84f, 0.90f, 0.95f));
        deductionFeedbackText.text = "Pilih 2 barang bukti di sebelah kiri, lalu klik 'HUBUNGKAN BUKTI' untuk membuka kesimpulan (Eureka Moment).";
        deductionFeedbackText.alignment = TextAlignmentOptions.MidlineLeft;
        deductionFeedbackText.enableWordWrapping = true;
        StretchFill(deductionFeedbackText.rectTransform, 14f, 6f);

        // Conclusion Card 1
        CreateConclusionCard(
            "Conclusion1",
            rightPanel.transform,
            new Vector2(0.03f, 0.37f),
            new Vector2(0.97f, 0.505f),
            font,
            out conclusion1Bg,
            out conclusion1TitleText,
            out conclusion1BodyText
        );

        // Conclusion Card 2
        CreateConclusionCard(
            "Conclusion2",
            rightPanel.transform,
            new Vector2(0.03f, 0.22f),
            new Vector2(0.97f, 0.355f),
            font,
            out conclusion2Bg,
            out conclusion2TitleText,
            out conclusion2BodyText
        );

        // Compact STADI 2025 Educational Box (Bottom of Right Column)
        GameObject stadiBox = new GameObject("StadiSection");
        stadiBox.transform.SetParent(rightPanel.transform, false);
        RectTransform stRect = stadiBox.AddComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0.03f, 0.025f);
        stRect.anchorMax = new Vector2(0.97f, 0.205f);
        stRect.offsetMin = Vector2.zero;
        stRect.offsetMax = Vector2.zero;
        Image stImg = stadiBox.AddComponent<Image>();
        stImg.color = new Color(0.06f, 0.08f, 0.10f, 0.92f);

        stadiEducationalText = CreateTMP("StadiText", stadiBox.transform, font, 12.5f, FontStyles.Normal, new Color(0.82f, 0.88f, 0.84f, 0.95f));
        stadiEducationalText.alignment = TextAlignmentOptions.TopLeft;
        stadiEducationalText.enableWordWrapping = true;
        StretchFill(stadiEducationalText.rectTransform, 12f, 8f);

        UpdateJournalDisplay();
    }

    private GameObject CreateSlotButton(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset font,
        out Image bgImg,
        out TextMeshProUGUI labelTmp)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        bgImg = obj.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.10f, 0.13f, 0.90f);

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.72f, 0.35f, 0.55f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        obj.AddComponent<Button>();

        labelTmp = CreateTMP("Label", obj.transform, font, 14.5f, FontStyles.Normal, Color.white);
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.enableWordWrapping = true;
        StretchFill(labelTmp.rectTransform, 10f, 8f);

        return obj;
    }

    private void CreateConclusionCard(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        TMP_FontAsset font,
        out Image bgImg,
        out TextMeshProUGUI titleTmp,
        out TextMeshProUGUI bodyTmp)
    {
        GameObject card = new GameObject(name);
        card.transform.SetParent(parent, false);
        RectTransform rect = card.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        bgImg = card.AddComponent<Image>();
        bgImg.color = new Color(0.09f, 0.11f, 0.14f, 0.90f);

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(0.32f, 0.38f, 0.45f, 0.55f);
        outline.effectDistance = new Vector2(1f, -1f);

        titleTmp = CreateTMP("Title", card.transform, font, 15f, FontStyles.Bold, Color.white);
        titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform tRect = titleTmp.rectTransform;
        tRect.anchorMin = new Vector2(0.025f, 0.62f);
        tRect.anchorMax = new Vector2(0.975f, 0.96f);
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        bodyTmp = CreateTMP("Body", card.transform, font, 13.5f, FontStyles.Normal, new Color(0.75f, 0.80f, 0.85f, 0.95f));
        bodyTmp.alignment = TextAlignmentOptions.TopLeft;
        bodyTmp.enableWordWrapping = true;
        RectTransform bRect = bodyTmp.rectTransform;
        bRect.anchorMin = new Vector2(0.025f, 0.06f);
        bRect.anchorMax = new Vector2(0.975f, 0.60f);
        bRect.offsetMin = Vector2.zero;
        bRect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        return tmp;
    }

    private static void StretchFill(RectTransform rect, float padX, float padY)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padX, padY);
        rect.offsetMax = new Vector2(-padX, -padY);
    }
}
