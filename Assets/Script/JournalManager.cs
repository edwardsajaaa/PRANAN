using System;
using System.Collections.Generic;
using UnityEngine;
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

    public enum ClueSlotId
    {
        Clue01_BoundarySign = 0,
        Pembanding_NaturalLog = 1,
        Clue02_EbonyStump = 2,
        Clue03_ExcavatorLogbook = 3,
        Clue04_PermitDocument = 4
    }

    [Header("STADI 2025 Investigation Boolean Variables")]
    public bool hasDocumentClue = false;
    public bool hasPhysicalClue = false;
    public bool hasPermitFraud = false;
    public bool hasManMadeClue = false;
    public bool hasNaturalClue = false;

    [Header("Meja Deduksi (Eureka Moment)")]
    [Tooltip("Deduksi 1: CLUE-02 (Tunggul Eboni) + CLUE-03 (Log Ekskavator) = Alibi Bencana Alam Palsu")]
    public bool hasDeducedFakeDisaster = false;
    [Tooltip("Deduksi 2: CLUE-01 (Papan Batas) + CLUE-04 (Izin Kedaluwarsa 2021) = Manipulasi Izin Konsesi")]
    public bool hasDeducedCorporateFraud = false;

    [Header("Status Penemuan 5 Clue (0:Papan Batas, 1:Pembanding, 2:Tunggul, 3:Log, 4:Izin)")]
    public bool[] discoveredClues = new bool[5];

    [Header("Journal Data")]
    public List<JournalEntry> recordedEntries = new List<JournalEntry>();

    [Header("Key Input")]
    public KeyCode toggleKey = KeyCode.J;
    public KeyCode secondaryToggleKey = KeyCode.Tab;
    public KeyCode closeKey = KeyCode.Q;

    [Header("UI Manual — Panel Utama & Tab (Drag dari Canvas Manual Anda)")]
    public GameObject journalPanel;
    public GameObject tabBuktiPanel;
    public GameObject tabDeduksiPanel;
    public Button tabBuktiButton;
    public Button tabDeduksiButton;
    public Button closeButton;

    [Header("UI Manual — Tab Bukti (Opsional, 5 Slot Urut: 0..4)")]
    [Tooltip("Panel detail kanan untuk masing-masing 5 bukti (jika dibuat terpisah per clue)")]
    public GameObject[] buktiDetailPanels;
    [Tooltip("Overlay/ikon terkunci pada daftar 5 bukti jika belum ditemukan di lapangan")]
    public GameObject[] buktiLockedOverlays;

    [Header("UI Manual — Tab Deduksi (Opsional, 4 Kartu: 0:CLUE-01, 1:CLUE-02, 2:CLUE-03, 3:CLUE-04)")]
    public GameObject[] deduksiSelectedHighlights;
    public GameObject[] deduksiConnectedBadges;
    public GameObject[] deduksiLockedOverlays;
    public GameObject benangMerahFisikObj;
    public GameObject benangMerahDokumenObj;
    public GameObject pesanSalahObj;
    public TextMeshProUGUI pesanSalahText;

    [Header("UI Manual — Kesimpulan & Status Konfrontasi (Opsional)")]
    public GameObject kesimpulan1LockedObj;
    public GameObject kesimpulan1UnlockedObj;
    public GameObject kesimpulan2LockedObj;
    public GameObject kesimpulan2UnlockedObj;
    public TextMeshProUGUI deduksiCountText;
    public TextMeshProUGUI statusKonfrontasiHeadlineText;
    public TextMeshProUGUI statusKonfrontasiBodyText;
    public Button resetDeduksiButton;

    [Header("UI Manual — Ringkasan Teks Opsional")]
    public TextMeshProUGUI statusSummaryText;
    public TextMeshProUGUI clueListText;

    private bool isJournalOpen = false;
    private bool isShowingDeduksiTab = false;
    private int selectedBuktiIndex = 0;
    private int selectedDeduksiCard = -1;

    public bool IsJournalOpen => isJournalOpen;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        if (discoveredClues == null || discoveredClues.Length != 5)
        {
            discoveredClues = new bool[5];
        }
    }

    private void Start()
    {
        WireManualButtons();

        if (!isJournalOpen && journalPanel != null)
        {
            journalPanel.SetActive(false);
        }

        UpdateJournalDisplay();
    }

    private void WireManualButtons()
    {
        if (tabBuktiButton != null) tabBuktiButton.onClick.AddListener(OpenTabBukti);
        if (tabDeduksiButton != null) tabDeduksiButton.onClick.AddListener(OpenTabDeduksi);
        if (closeButton != null) closeButton.onClick.AddListener(CloseJournal);
        if (resetDeduksiButton != null) resetDeduksiButton.onClick.AddListener(ResetDeduksi);
    }

    private void Update()
    {
        if (PrologueController.IsPrologueRunning) return;

        bool pressedToggle = Input.GetKeyDown(toggleKey) || Input.GetKeyDown(secondaryToggleKey);
        if (pressedToggle)
        {
            ToggleJournal();
        }
        else if (isJournalOpen && (Input.GetKeyDown(closeKey) || Input.GetKeyDown(KeyCode.Escape)))
        {
            CloseJournal();
        }
    }

    public void ToggleJournal()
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

    public void OpenJournal()
    {
        if (journalPanel == null)
        {
            Debug.LogWarning("[JournalManager] journalPanel belum di-assign di Inspector. Pasang panel UI Jurnal manual Anda terlebih dahulu.");
            return;
        }

        isJournalOpen = true;

        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(GameState.Journal);
        }

        journalPanel.SetActive(true);
        UpdateJournalDisplay();
    }

    public void CloseJournal()
    {
        isJournalOpen = false;
        if (journalPanel != null) journalPanel.SetActive(false);

        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Journal)
        {
            GameStateManager.Instance.SetState(GameState.Exploration);
        }
    }

    public void OpenTabBukti()
    {
        isShowingDeduksiTab = false;
        selectedDeduksiCard = -1;
        HidePesanSalah();
        UpdateJournalDisplay();
    }

    public void OpenTabDeduksi()
    {
        isShowingDeduksiTab = true;
        UpdateJournalDisplay();
    }

    /// <summary>
    /// Hubungkan ke OnClick() tombol 5 baris bukti di Tab Bukti (0=CLUE-01, 1=Pembanding, 2=CLUE-02, 3=CLUE-03, 4=CLUE-04).
    /// </summary>
    public void SelectBukti(int index)
    {
        if (index < 0 || index >= 5) return;
        selectedBuktiIndex = index;
        UpdateJournalDisplay();
    }

    /// <summary>
    /// Hubungkan ke OnClick() 4 kartu Polaroid di Tab Deduksi (0=CLUE-01, 1=CLUE-02, 2=CLUE-03, 3=CLUE-04).
    /// </summary>
    public void OnClickDeduksiCard(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= 4) return;

        int clueIdx = DeduksiCardToClueIndex(cardIndex);
        if (!IsClueDiscovered(clueIdx))
        {
            ShowPesanSalah("Bukti ini belum ditemukan di lapangan. Jelajahi hutan terlebih dahulu untuk mencatatnya.");
            return;
        }

        if ((cardIndex == 1 || cardIndex == 2) && hasDeducedFakeDisaster)
        {
            ShowPesanSalah("CLUE-02 dan CLUE-03 sudah terhubung membentuk Kesimpulan 1.");
            return;
        }

        if ((cardIndex == 0 || cardIndex == 3) && hasDeducedCorporateFraud)
        {
            ShowPesanSalah("CLUE-01 dan CLUE-04 sudah terhubung membentuk Kesimpulan 2.");
            return;
        }

        if (selectedDeduksiCard == -1)
        {
            selectedDeduksiCard = cardIndex;
            HidePesanSalah();
            UpdateJournalDisplay();
            return;
        }

        if (selectedDeduksiCard == cardIndex)
        {
            selectedDeduksiCard = -1;
            HidePesanSalah();
            UpdateJournalDisplay();
            return;
        }

        int a = selectedDeduksiCard;
        int b = cardIndex;
        selectedDeduksiCard = -1;

        bool isPhysicalPair = (a == 1 && b == 2) || (a == 2 && b == 1); // CLUE-02 + CLUE-03
        bool isDocumentPair = (a == 0 && b == 3) || (a == 3 && b == 0); // CLUE-01 + CLUE-04

        if (isPhysicalPair)
        {
            hasDeducedFakeDisaster = true;
            hasPhysicalClue = true;
            hasManMadeClue = true;
            HidePesanSalah();
            UpdateJournalDisplay();
            return;
        }

        if (isDocumentPair)
        {
            hasDeducedCorporateFraud = true;
            hasDocumentClue = true;
            hasPermitFraud = true;
            HidePesanSalah();
            UpdateJournalDisplay();
            return;
        }

        ShowPesanSalah("Hmm, dua bukti ini belum langsung nyambung. Coba cocokkan Tunggul Eboni + Log Ekskavator, atau Papan Batas + Izin Kedaluwarsa.");
        UpdateJournalDisplay();
    }

    public void ResetDeduksi()
    {
        selectedDeduksiCard = -1;
        hasDeducedFakeDisaster = false;
        hasDeducedCorporateFraud = false;
        HidePesanSalah();
        UpdateJournalDisplay();
    }

    public bool IsClueDiscovered(int clueIndex)
    {
        return discoveredClues != null && clueIndex >= 0 && clueIndex < discoveredClues.Length && discoveredClues[clueIndex];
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

        int slotIdx = ResolveClueSlotIndex(name, log, type);
        if (slotIdx >= 0 && slotIdx < discoveredClues.Length)
        {
            discoveredClues[slotIdx] = true;
            selectedBuktiIndex = slotIdx;
        }

        UpdateJournalDisplay();
        Debug.Log($"[JournalManager] Bukti dicatat: {name} (Slot={slotIdx}, DocumentClue={hasDocumentClue}, PhysicalClue={hasPhysicalClue}, Natural={hasNaturalClue})");
    }

    public void UpdateJournalDisplay()
    {
        SyncDiscoveredFlags();

        if (tabBuktiPanel != null) tabBuktiPanel.SetActive(!isShowingDeduksiTab);
        if (tabDeduksiPanel != null) tabDeduksiPanel.SetActive(isShowingDeduksiTab);

        // Update Tab Bukti (jika referensi UI manual dipasang)
        if (buktiDetailPanels != null)
        {
            for (int i = 0; i < buktiDetailPanels.Length; i++)
            {
                if (buktiDetailPanels[i] != null)
                {
                    buktiDetailPanels[i].SetActive(i == selectedBuktiIndex);
                }
            }
        }

        if (buktiLockedOverlays != null)
        {
            for (int i = 0; i < buktiLockedOverlays.Length; i++)
            {
                if (buktiLockedOverlays[i] != null)
                {
                    buktiLockedOverlays[i].SetActive(!IsClueDiscovered(i));
                }
            }
        }

        // Update Tab Deduksi (jika referensi UI manual dipasang)
        bool[] connected = new bool[]
        {
            hasDeducedCorporateFraud, // 0: CLUE-01
            hasDeducedFakeDisaster,   // 1: CLUE-02
            hasDeducedFakeDisaster,   // 2: CLUE-03
            hasDeducedCorporateFraud  // 3: CLUE-04
        };

        for (int i = 0; i < 4; i++)
        {
            int clueIdx = DeduksiCardToClueIndex(i);
            bool found = IsClueDiscovered(clueIdx);

            if (deduksiSelectedHighlights != null && i < deduksiSelectedHighlights.Length && deduksiSelectedHighlights[i] != null)
            {
                deduksiSelectedHighlights[i].SetActive(selectedDeduksiCard == i);
            }
            if (deduksiConnectedBadges != null && i < deduksiConnectedBadges.Length && deduksiConnectedBadges[i] != null)
            {
                deduksiConnectedBadges[i].SetActive(connected[i]);
            }
            if (deduksiLockedOverlays != null && i < deduksiLockedOverlays.Length && deduksiLockedOverlays[i] != null)
            {
                deduksiLockedOverlays[i].SetActive(!found);
            }
        }

        if (benangMerahFisikObj != null) benangMerahFisikObj.SetActive(hasDeducedFakeDisaster);
        if (benangMerahDokumenObj != null) benangMerahDokumenObj.SetActive(hasDeducedCorporateFraud);

        if (kesimpulan1LockedObj != null) kesimpulan1LockedObj.SetActive(!hasDeducedFakeDisaster);
        if (kesimpulan1UnlockedObj != null) kesimpulan1UnlockedObj.SetActive(hasDeducedFakeDisaster);
        if (kesimpulan2LockedObj != null) kesimpulan2LockedObj.SetActive(!hasDeducedCorporateFraud);
        if (kesimpulan2UnlockedObj != null) kesimpulan2UnlockedObj.SetActive(hasDeducedCorporateFraud);

        int dedCount = (hasDeducedFakeDisaster ? 1 : 0) + (hasDeducedCorporateFraud ? 1 : 0);
        if (deduksiCountText != null) deduksiCountText.text = $"{dedCount}/2 Deduksi";

        if (statusKonfrontasiHeadlineText != null)
        {
            if (hasDeducedFakeDisaster && hasDeducedCorporateFraud)
                statusKonfrontasiHeadlineText.text = "2/2 Bukti Lengkap — SIAP KONFRONTASI! (Good Ending)";
            else if (hasDeducedFakeDisaster)
                statusKonfrontasiHeadlineText.text = "1/2 Hanya Bukti Fisik — Neutral Ending (Opsi Gertak)";
            else if (hasDeducedCorporateFraud)
                statusKonfrontasiHeadlineText.text = "1/2 Hanya Bukti Dokumen — Neutral Ending";
            else
                statusKonfrontasiHeadlineText.text = "0/2 Tanpa Bukti — Bad Ending (Bencana Terabaikan)";
        }

        if (statusKonfrontasiBodyText != null)
        {
            if (hasDeducedFakeDisaster && hasDeducedCorporateFraud)
                statusKonfrontasiBodyText.text = "Pak Hendra tak bisa mengelak. Polisi kehutanan menyegel lokasi, menyita alat berat, dan program restorasi Hutan Lindung Rano-Tawa dimulai.";
            else if (hasDeducedFakeDisaster)
                statusKonfrontasiBodyText.text = "Kamu bisa menggertak Pak Hendra soal nomor rangka ekskavator & limbah solar, namun tanpa bukti izin aktor utama lolos.";
            else if (hasDeducedCorporateFraud)
                statusKonfrontasiBodyText.text = "Operasi dihentikan sementara karena izin mati 2021, namun tanpa bukti fisik lapangan tuntutan pidana gagal dilanjutkan.";
            else
                statusKonfrontasiBodyText.text = "Investigasi gagal total. Pak Hendra akan mengusirmu dan pembalakan liar terus menghancurkan Hutan Lindung Rano-Tawa.";
        }

        // Update ringkasan opsional (jika dipakai)
        if (statusSummaryText != null)
        {
            string docStatus = (hasDocumentClue || hasPermitFraud) ? "[TERVERIFIKASI]" : "[BELUM]";
            string physStatus = (hasPhysicalClue || hasManMadeClue) ? "[TERVERIFIKASI]" : "[BELUM]";
            statusSummaryText.text = $"Dokumen: {docStatus} | Fisik: {physStatus} | Deduksi: {dedCount}/2";
        }

        if (clueListText != null)
        {
            if (recordedEntries.Count == 0)
            {
                clueListText.text = "Belum ada barang bukti yang tercatat.";
            }
            else
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < recordedEntries.Count; i++)
                {
                    var e = recordedEntries[i];
                    sb.AppendLine($"{i + 1}. {e.clueName} ({e.timestamp})");
                    sb.AppendLine($"   {e.observationLog}");
                }
                clueListText.text = sb.ToString();
            }
        }
    }

    private void ShowPesanSalah(string msg)
    {
        if (pesanSalahObj != null) pesanSalahObj.SetActive(true);
        if (pesanSalahText != null) pesanSalahText.text = msg;
    }

    private void HidePesanSalah()
    {
        if (pesanSalahObj != null) pesanSalahObj.SetActive(false);
    }

    private void SyncDiscoveredFlags()
    {
        for (int i = 0; i < recordedEntries.Count; i++)
        {
            JournalEntry e = recordedEntries[i];
            if (e == null) continue;
            int idx = ResolveClueSlotIndex(e.clueName, e.observationLog, e.evidenceType);
            if (idx >= 0 && idx < discoveredClues.Length)
            {
                discoveredClues[idx] = true;
            }
        }
        if (hasNaturalClue) discoveredClues[(int)ClueSlotId.Pembanding_NaturalLog] = true;
        if (hasDocumentClue || hasPermitFraud) discoveredClues[(int)ClueSlotId.Clue04_PermitDocument] = true;
    }

    private static int DeduksiCardToClueIndex(int cardIndex)
    {
        switch (cardIndex)
        {
            case 0: return (int)ClueSlotId.Clue01_BoundarySign;
            case 1: return (int)ClueSlotId.Clue02_EbonyStump;
            case 2: return (int)ClueSlotId.Clue03_ExcavatorLogbook;
            case 3: return (int)ClueSlotId.Clue04_PermitDocument;
            default: return -1;
        }
    }

    private static int ResolveClueSlotIndex(string clueName, string log, ClueEvidenceType type)
    {
        string combined = ((clueName ?? "") + " " + (log ?? "")).ToLowerInvariant();

        if (type == ClueEvidenceType.PermitDocument
            || combined.Contains("surat izin")
            || combined.Contains("konsesi")
            || combined.Contains("stempel")
            || combined.Contains("kedaluwarsa")
            || combined.Contains("papan jalan"))
        {
            return (int)ClueSlotId.Clue04_PermitDocument;
        }

        if (combined.Contains("buku log")
            || combined.Contains("ekskavator")
            || combined.Contains("excavator")
            || combined.Contains("tengah malam")
            || combined.Contains("120 kubik"))
        {
            return (int)ClueSlotId.Clue03_ExcavatorLogbook;
        }

        if (combined.Contains("tunggul")
            || combined.Contains("eboni")
            || combined.Contains("gergaji"))
        {
            return (int)ClueSlotId.Clue02_EbonyStump;
        }

        if (combined.Contains("papan batas")
            || combined.Contains("batas hutan"))
        {
            return (int)ClueSlotId.Clue01_BoundarySign;
        }

        if (type == ClueEvidenceType.NaturalEvidence
            || combined.Contains("tumbang alami")
            || combined.Contains("petir"))
        {
            return (int)ClueSlotId.Pembanding_NaturalLog;
        }

        return -1;
    }
}
