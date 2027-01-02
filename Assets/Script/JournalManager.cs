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

    private enum JournalTab
    {
        Bukti,
        Deduksi
    }

    private enum ClueSlotId
    {
        Clue01_BoundarySign = 0,
        Pembanding_NaturalLog = 1,
        Clue02_EbonyStump = 2,
        Clue03_ExcavatorLogbook = 3,
        Clue04_PermitDocument = 4
    }

    private class ClueSpec
    {
        public ClueSlotId id;
        public string listTitle;
        public string listZone;
        public string detailTitle;
        public string fieldNote;
        public string nadiaQuote;
        public string lockedHint;
        public float rowY;
        public float rowHeight;
        public float rowTiltDeg;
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

    [Header("UI References")]
    public GameObject journalCanvas;
    public GameObject journalPanel;
    public JournalUIAssetBank assetBank;

    // Color Palette dari Figma PRANAN Jurnal
    private static readonly Color ColBackdrop = new Color(0.133f, 0.149f, 0.098f, 0.94f);        // #222619
    private static readonly Color ColInkDark = new Color(0.169f, 0.141f, 0.110f, 1f);            // #2B241C
    private static readonly Color ColInkMuted = new Color(0.302f, 0.263f, 0.212f, 1f);           // #4D4336
    private static readonly Color ColInkLocked = new Color(0.490f, 0.447f, 0.365f, 0.85f);
    private static readonly Color ColRedAccent = new Color(0.588f, 0.161f, 0.110f, 1f);          // #96291C
    private static readonly Color ColGreenVerify = new Color(0.176f, 0.290f, 0.169f, 1f);        // #2D4A2B
    private static readonly Color ColAmberStatus = new Color(0.549f, 0.294f, 0.086f, 1f);
    private static readonly Color ColCardCream = new Color(0.914f, 0.886f, 0.788f, 1f);          // #E9E2C9
    private static readonly Color ColCardLocked = new Color(0.827f, 0.780f, 0.659f, 1f);         // #D3C7A8
    private static readonly Color ColTabActive = new Color(0.867f, 0.827f, 0.714f, 1f);          // #DDD3B6
    private static readonly Color ColTabInactive = new Color(0.553f, 0.463f, 0.314f, 1f);        // #8D7650
    private static readonly Color ColBtnTextLight = new Color(0.953f, 0.918f, 0.831f, 1f);       // #F3EAD4

    private static readonly ClueSpec[] ClueCatalog = new ClueSpec[]
    {
        new ClueSpec
        {
            id = ClueSlotId.Clue01_BoundarySign,
            listTitle = "1. Papan batas hutan lindung",
            listZone = "Zona 1, pos perbatasan",
            detailTitle = "Papan batas hutan lindung",
            fieldNote = "Catnya sengaja dikerok pakai parang biar buram, tapi garis merahnya masih kebaca jelas. Harusnya nggak boleh ada penebangan atau alat berat sama sekali di area ini.",
            nadiaQuote = "Hutan lindung dilindungi hukum sebagai penyangga tata air dan pencegah banjir bandang.",
            lockedHint = "Belum diperiksa di lokasi. Periksa papan batas kawasan di Zona 1 (pos perbatasan).",
            rowY = 218f,
            rowHeight = 104f,
            rowTiltDeg = 0.9f
        },
        new ClueSpec
        {
            id = ClueSlotId.Pembanding_NaturalLog,
            listTitle = "–. Pohon tumbang alami (pembanding)",
            listZone = "Antara zona 1 dan 2",
            detailTitle = "Pohon tumbang alami (pembanding)",
            fieldNote = "Nah, kalau pohon tumbang alami karena kemarau dan petir tuh kayak gini. Patahannya nggak beraturan, seratnya mencuat ke mana-mana, dan tunas semak baru udah mulai tumbuh lagi.",
            nadiaQuote = "Ingat alasan pihak pengelola kemarin: mereka ngotot hutan rusak gara-gara kemarau dan angin ribut.",
            lockedHint = "Belum diperiksa di lokasi. Cari pohon tumbang alami yang kering & gosong antara Zona 1 dan 2.",
            rowY = 323f,
            rowHeight = 104f,
            rowTiltDeg = -0.7f
        },
        new ClueSpec
        {
            id = ClueSlotId.Clue02_EbonyStump,
            listTitle = "2. Tunggul eboni raksasa",
            listZone = "Zona 2, lembah batang patah",
            detailTitle = "Tunggul eboni raksasa",
            fieldNote = "Permukaannya rata banget! Potongannya rapi 90 derajat, masih ada serbuk gergaji basah, bau oli rantai, sama tanda cat semprot merah. Angin ribut dari mana yang bisa motong serapi ini?!",
            nadiaQuote = "Laporan STADI 2025: saat kanopi hutan hujan ditebang paksa pas kemarau panjang, lantai hutan kering kerontang dan gampang meledak jadi karhutla!",
            lockedHint = "Belum diperiksa di lokasi. Periksa tunggul kayu eboni di Zona 2 (lembah batang patah).",
            rowY = 428f,
            rowHeight = 102f,
            rowTiltDeg = 0.4f
        },
        new ClueSpec
        {
            id = ClueSlotId.Clue03_ExcavatorLogbook,
            listTitle = "3. Buku log ekskavator",
            listZone = "Zona 2, jalur kubangan rantai",
            detailTitle = "Buku log ekskavator",
            fieldNote = "Jam operasinya tiap jam 11 malam sampai jam 4 subuh, target angkut 120 kubik kayu per minggu. Pelat nomor alat beratnya juga dicopot. Kerja ngumpet-ngumpet kayak maling!",
            nadiaQuote = "Air sungai surut kena kemarau malah kecampur tumpahan solar hitam. Ditambah bakar semak kering, satu bukit bisa ludes!",
            lockedHint = "Belum diperiksa di lokasi. Ikuti jalur kubangan rantai alat berat di Zona 2 dan periksa buku log dekat ekskavator.",
            rowY = 529f,
            rowHeight = 106f,
            rowTiltDeg = -0.9f
        },
        new ClueSpec
        {
            id = ClueSlotId.Clue04_PermitDocument,
            listTitle = "4. Papan jalan & surat izin konsesi",
            listZone = "Zona 3, kamp logistik mandor",
            detailTitle = "Papan jalan & surat izin konsesi",
            fieldNote = "Sekilas kelihatan resmi, tapi lihat stempel dinasnya: udah mati sejak Oktober 2021! Titik koordinat di petanya sengaja digeser biar nerobos ke Hutan Lindung Negara.",
            nadiaQuote = "Persis data STADI 2025: 71% perusakan hutan emang mainnya di balik izin konsesi yang diakalin kayak gini!",
            lockedHint = "Belum diperiksa di lokasi. Cari papan dokumen surat izin di meja tenda kamp logistik mandor (Zona 3).",
            rowY = 635f,
            rowHeight = 104f,
            rowTiltDeg = 0.7f
        }
    };

    private readonly bool[] discoveredClues = new bool[5];
    private JournalTab activeTab = JournalTab.Bukti;
    private int selectedBuktiIndex = 0;
    private int selectedDeduksiCard = -1; // 0=CLUE01, 1=CLUE02, 2=CLUE03, 3=CLUE04

    // Tab Roots & Buttons
    private GameObject buktiRoot;
    private GameObject deduksiRoot;
    private Image tabBuktiBg;
    private Image tabDeduksiBg;

    // Tab Bukti UI
    private readonly TextMeshProUGUI[] buktiRowTitleTexts = new TextMeshProUGUI[5];
    private readonly TextMeshProUGUI[] buktiRowZoneTexts = new TextMeshProUGUI[5];
    private RectTransform pencilCircleRect;
    private Image detailPolaroidImg;
    private GameObject detailLockedOverlay;
    private Image detailStempelImg;
    private TextMeshProUGUI detailTitleText;
    private TextMeshProUGUI detailFieldNoteText;
    private GameObject detailNadiaBox;
    private TextMeshProUGUI detailNadiaBodyText;

    // Tab Deduksi UI (index 0=CLUE01, 1=CLUE02, 2=CLUE03, 3=CLUE04)
    private readonly Image[] dedCardImages = new Image[4];
    private readonly Outline[] dedCardOutlines = new Outline[4];
    private readonly RectTransform[] dedPinRects = new RectTransform[4];
    private readonly GameObject[] dedConnectedBadges = new GameObject[4];
    private readonly GameObject[] dedLockedOverlays = new GameObject[4];
    private GameObject benangFisikObj;
    private GameObject benangDokumenObj;
    private GameObject mismatchBoxObj;
    private TextMeshProUGUI mismatchBoxText;

    // Kesimpulan 1 & 2 UI
    private Image concl1Bg;
    private RectTransform concl1Rect;
    private TextMeshProUGUI concl1TopText;
    private TextMeshProUGUI concl1TitleText;
    private TextMeshProUGUI concl1BodyText;
    private GameObject concl1EurekaObj;

    private Image concl2Bg;
    private RectTransform concl2Rect;
    private TextMeshProUGUI concl2TopText;
    private TextMeshProUGUI concl2TitleText;
    private TextMeshProUGUI concl2BodyText;
    private GameObject concl2EurekaObj;

    // Status Konfrontasi UI
    private TextMeshProUGUI dedCountText;
    private TextMeshProUGUI confrontHeadlineText;
    private TextMeshProUGUI confrontBodyText;

    // Minimalist Exploration Corner HUD & Save Toast
    private GameObject hudHintRoot;
    private TextMeshProUGUI hudHintText;
    private GameObject toastRoot;
    private TextMeshProUGUI toastText;
    private CanvasGroup toastCanvasGroup;
    private float toastTimer = 0f;

    private bool isJournalOpen = false;
    private TMP_FontAsset fontTypewriter;
    private TMP_FontAsset fontHandwriting;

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

        int matchedSlot = ResolveClueSlotIndex(name, log, type);
        if (matchedSlot >= 0 && matchedSlot < discoveredClues.Length)
        {
            if (!discoveredClues[matchedSlot])
            {
                discoveredClues[matchedSlot] = true;
                selectedBuktiIndex = matchedSlot;
            }
        }

        EnsureJournalUI();
        UpdateJournalDisplay();

        if (isNewEntry)
        {
            ShowEvidenceToast($"Tercatat di Jurnal: {name}  —  [Tab / J]");
        }

        Debug.Log($"[JournalManager] Bukti dicatat: {name} (Slot={matchedSlot}, DocumentClue={hasDocumentClue}, PhysicalClue={hasPhysicalClue}, Natural={hasNaturalClue})");
    }

    private int ResolveClueSlotIndex(string clueName, string log, ClueEvidenceType type)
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

    private void SyncDiscoveredFromRecordedEntries()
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

    private int CountDiscoveredClues()
    {
        int c = 0;
        for (int i = 0; i < discoveredClues.Length; i++)
        {
            if (discoveredClues[i]) c++;
        }
        return c;
    }

    private static int DeduksiCardToCatalogIndex(int dedCardIdx)
    {
        switch (dedCardIdx)
        {
            case 0: return (int)ClueSlotId.Clue01_BoundarySign;
            case 1: return (int)ClueSlotId.Clue02_EbonyStump;
            case 2: return (int)ClueSlotId.Clue03_ExcavatorLogbook;
            case 3: return (int)ClueSlotId.Clue04_PermitDocument;
            default: return -1;
        }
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

    private void SwitchTab(JournalTab tab)
    {
        activeTab = tab;
        if (tab == JournalTab.Bukti)
        {
            HideMismatchBox();
            selectedDeduksiCard = -1;
        }
        UpdateJournalDisplay();
    }

    private void SelectBuktiRow(int index)
    {
        if (index < 0 || index >= ClueCatalog.Length) return;
        selectedBuktiIndex = index;
        UpdateBuktiTabUI();
    }

    private void OnDeduksiCardClicked(int cardIndex)
    {
        if (cardIndex < 0 || cardIndex >= 4) return;

        int catIndex = DeduksiCardToCatalogIndex(cardIndex);
        if (!discoveredClues[catIndex])
        {
            ShowMismatchBox($"Bukti ini belum ditemukan di lapangan. {ClueCatalog[catIndex].lockedHint}");
            return;
        }

        // Jika kartu sudah terhubung di deduksi yang terbuka, beri tahu singkat
        if ((cardIndex == 1 || cardIndex == 2) && hasDeducedFakeDisaster)
        {
            ShowMismatchBox("Pasangan CLUE-02 & CLUE-03 sudah terhubung membentuk Kesimpulan 1 (Alibi Bencana Alam Palsu).");
            return;
        }
        if ((cardIndex == 0 || cardIndex == 3) && hasDeducedCorporateFraud)
        {
            ShowMismatchBox("Pasangan CLUE-01 & CLUE-04 sudah terhubung membentuk Kesimpulan 2 (Manipulasi Izin Konsesi).");
            return;
        }

        // Pilih kartu pertama atau batal pilih
        if (selectedDeduksiCard == -1)
        {
            selectedDeduksiCard = cardIndex;
            HideMismatchBox();
            UpdateDeduksiTabUI();
            return;
        }

        if (selectedDeduksiCard == cardIndex)
        {
            selectedDeduksiCard = -1;
            HideMismatchBox();
            UpdateDeduksiTabUI();
            return;
        }

        // Evaluasi pasangan 2 kartu (sesuai Figma PRANAN Jurnal)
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
            HideMismatchBox();
            UpdateJournalDisplay();
            return;
        }

        if (isDocumentPair)
        {
            hasDeducedCorporateFraud = true;
            hasDocumentClue = true;
            hasPermitFraud = true;
            HideMismatchBox();
            UpdateJournalDisplay();
            return;
        }

        ShowMismatchBox("Hmm, dua bukti ini belum langsung nyambung. Coba cocokkan Tunggul Eboni + Log Ekskavator, atau Papan Batas + Izin Kedaluwarsa.");
        UpdateDeduksiTabUI();
    }

    private void OnResetDeductionClicked()
    {
        selectedDeduksiCard = -1;
        hasDeducedFakeDisaster = false;
        hasDeducedCorporateFraud = false;
        HideMismatchBox();
        UpdateJournalDisplay();
    }

    private void ShowMismatchBox(string message)
    {
        if (mismatchBoxObj != null && mismatchBoxText != null)
        {
            mismatchBoxText.text = message;
            mismatchBoxObj.SetActive(true);
        }
    }

    private void HideMismatchBox()
    {
        if (mismatchBoxObj != null)
        {
            mismatchBoxObj.SetActive(false);
        }
    }

    public void UpdateJournalDisplay()
    {
        SyncDiscoveredFromRecordedEntries();

        int discoveredCount = CountDiscoveredClues();
        int unlockedDeductions = (hasDeducedFakeDisaster ? 1 : 0) + (hasDeducedCorporateFraud ? 1 : 0);

        if (hudHintText != null)
        {
            hudHintText.text = $"[Tab / J] Jurnal Lapangan ({discoveredCount}/5 Bukti | {unlockedDeductions}/2 Deduksi)";
        }

        if (buktiRoot != null) buktiRoot.SetActive(activeTab == JournalTab.Bukti);
        if (deduksiRoot != null) deduksiRoot.SetActive(activeTab == JournalTab.Deduksi);

        if (tabBuktiBg != null) tabBuktiBg.color = activeTab == JournalTab.Bukti ? ColTabActive : ColTabInactive;
        if (tabDeduksiBg != null) tabDeduksiBg.color = activeTab == JournalTab.Deduksi ? ColTabActive : ColTabInactive;

        UpdateBuktiTabUI();
        UpdateDeduksiTabUI();
    }

    private void UpdateBuktiTabUI()
    {
        if (buktiRoot == null) return;

        for (int i = 0; i < ClueCatalog.Length; i++)
        {
            ClueSpec spec = ClueCatalog[i];
            bool found = discoveredClues[i];
            if (buktiRowTitleTexts[i] != null)
            {
                buktiRowTitleTexts[i].text = spec.listTitle;
                buktiRowTitleTexts[i].color = found ? ColInkDark : ColInkLocked;
            }
            if (buktiRowZoneTexts[i] != null)
            {
                buktiRowZoneTexts[i].text = found ? spec.listZone : $"{spec.listZone}  [belum ditemukan]";
                buktiRowZoneTexts[i].color = found ? ColInkMuted : ColInkLocked;
            }
        }

        ClueSpec active = ClueCatalog[Mathf.Clamp(selectedBuktiIndex, 0, ClueCatalog.Length - 1)];
        bool activeFound = discoveredClues[selectedBuktiIndex];

        if (pencilCircleRect != null)
        {
            PlaceFigmaRect(pencilCircleRect, 126f, active.rowY + 3f, 476f, 93f, 0f);
        }

        if (detailPolaroidImg != null)
        {
            Sprite pol = GetPolaroidSprite(active.id);
            detailPolaroidImg.sprite = pol;
            detailPolaroidImg.enabled = pol != null;
            detailPolaroidImg.color = activeFound ? Color.white : new Color(0.55f, 0.52f, 0.46f, 0.45f);
        }

        if (detailLockedOverlay != null)
        {
            detailLockedOverlay.SetActive(!activeFound);
        }

        if (detailStempelImg != null)
        {
            Sprite st = GetStempelSprite(active.id);
            detailStempelImg.sprite = st;
            detailStempelImg.enabled = st != null && activeFound;
        }

        if (detailTitleText != null)
        {
            detailTitleText.text = active.detailTitle;
            detailTitleText.color = activeFound ? ColInkDark : ColInkMuted;
        }

        if (detailFieldNoteText != null)
        {
            detailFieldNoteText.text = activeFound ? active.fieldNote : active.lockedHint;
            detailFieldNoteText.color = activeFound ? ColInkDark : ColInkMuted;
        }

        if (detailNadiaBox != null && detailNadiaBodyText != null)
        {
            detailNadiaBox.SetActive(activeFound);
            detailNadiaBodyText.text = active.nadiaQuote;
        }
    }

    private void UpdateDeduksiTabUI()
    {
        if (deduksiRoot == null) return;

        bool[] connected = new bool[]
        {
            hasDeducedCorporateFraud, // CLUE-01
            hasDeducedFakeDisaster,   // CLUE-02
            hasDeducedFakeDisaster,   // CLUE-03
            hasDeducedCorporateFraud  // CLUE-04
        };

        for (int i = 0; i < 4; i++)
        {
            int catIdx = DeduksiCardToCatalogIndex(i);
            bool found = discoveredClues[catIdx];
            bool isSelected = selectedDeduksiCard == i;

            if (dedCardImages[i] != null)
            {
                dedCardImages[i].color = found ? Color.white : new Color(0.65f, 0.61f, 0.54f, 0.45f);
            }

            if (dedCardOutlines[i] != null)
            {
                dedCardOutlines[i].enabled = isSelected;
                dedCardOutlines[i].effectColor = ColRedAccent;
            }

            if (dedPinRects[i] != null)
            {
                dedPinRects[i].localScale = isSelected ? Vector3.one * 1.35f : Vector3.one;
            }

            if (dedConnectedBadges[i] != null)
            {
                dedConnectedBadges[i].SetActive(connected[i]);
            }

            if (dedLockedOverlays[i] != null)
            {
                dedLockedOverlays[i].SetActive(!found);
            }
        }

        if (benangFisikObj != null) benangFisikObj.SetActive(hasDeducedFakeDisaster);
        if (benangDokumenObj != null) benangDokumenObj.SetActive(hasDeducedCorporateFraud);

        // Kesimpulan 1 — Bukti Fisik Lapangan
        if (concl1Bg != null)
        {
            concl1Bg.color = hasDeducedFakeDisaster ? ColCardCream : ColCardLocked;
            if (concl1Rect != null) concl1Rect.localEulerAngles = new Vector3(0f, 0f, hasDeducedFakeDisaster ? 0.8f : 0f);
            if (concl1EurekaObj != null) concl1EurekaObj.SetActive(hasDeducedFakeDisaster);

            if (hasDeducedFakeDisaster)
            {
                concl1TopText.text = "✓ hasPhysicalClue = true";
                concl1TopText.color = ColGreenVerify;
                concl1TitleText.text = "Alibi Bencana Alam Palsu (Pembalakan Liar Terencana)";
                concl1TitleText.gameObject.SetActive(true);
                concl1BodyText.text = "Potongan rata 90° gergaji mesin pada tunggul eboni dan operasi ekskavator tanpa pelat pukul 23.00–04.00 membuktikan pembukaan hutan dilakukan secara sistematis.";
                concl1BodyText.color = ColInkMuted;
            }
            else
            {
                concl1TopText.text = "Kesimpulan 1 — Bukti Fisik Lapangan";
                concl1TopText.color = ColInkMuted;
                concl1TitleText.gameObject.SetActive(false);
                concl1BodyText.text = "Hubungkan [CLUE-02 Tunggul Eboni] + [CLUE-03 Log Ekskavator] untuk membantah alibi bencana alam...";
                concl1BodyText.color = ColInkMuted;
            }
        }

        // Kesimpulan 2 — Bukti Batas & Legalitas
        if (concl2Bg != null)
        {
            concl2Bg.color = hasDeducedCorporateFraud ? ColCardCream : ColCardLocked;
            if (concl2Rect != null) concl2Rect.localEulerAngles = new Vector3(0f, 0f, hasDeducedCorporateFraud ? -0.7f : 0f);
            if (concl2EurekaObj != null) concl2EurekaObj.SetActive(hasDeducedCorporateFraud);

            if (hasDeducedCorporateFraud)
            {
                concl2TopText.text = "✓ hasDocumentClue = true";
                concl2TopText.color = ColGreenVerify;
                concl2TitleText.text = "Kejahatan Korporasi & Manipulasi Izin Konsesi";
                concl2TitleText.gameObject.SetActive(true);
                concl2BodyText.text = "Stempel dinas yang mati sejak Oktober 2021 dan penggeseran koordinat menembus papan batas Hutan Lindung Negara membuktikan manipulasi konsesi (71% deforestasi — STADI 2025).";
                concl2BodyText.color = ColInkMuted;
            }
            else
            {
                concl2TopText.text = "Kesimpulan 2 — Bukti Batas & Legalitas";
                concl2TopText.color = ColInkMuted;
                concl2TitleText.gameObject.SetActive(false);
                concl2BodyText.text = "Hubungkan [CLUE-01 Papan Batas] + [CLUE-04 Izin Kedaluwarsa 2021] untuk membongkar manipulasi konsesi...";
                concl2BodyText.color = ColInkMuted;
            }
        }

        // Status Konfrontasi Pak Hendra (Zona 4)
        int dedCount = (hasDeducedFakeDisaster ? 1 : 0) + (hasDeducedCorporateFraud ? 1 : 0);
        if (dedCountText != null) dedCountText.text = $"{dedCount}/2 Deduksi";

        if (confrontHeadlineText != null && confrontBodyText != null)
        {
            if (hasDeducedFakeDisaster && hasDeducedCorporateFraud)
            {
                confrontHeadlineText.text = "2/2 Bukti Lengkap — SIAP KONFRONTASI! (Good Ending)";
                confrontHeadlineText.color = ColGreenVerify;
                confrontBodyText.text = "Pak Hendra tak bisa mengelak. Polisi kehutanan menyegel lokasi, menyita alat berat, dan program restorasi Hutan Lindung Rano-Tawa dimulai.";
            }
            else if (hasDeducedFakeDisaster)
            {
                confrontHeadlineText.text = "1/2 Hanya Bukti Fisik — Neutral Ending (Opsi Gertak)";
                confrontHeadlineText.color = ColAmberStatus;
                confrontBodyText.text = "Kamu bisa menggertak Pak Hendra soal nomor rangka ekskavator & limbah solar, namun tanpa bukti izin aktor utama lolos.";
            }
            else if (hasDeducedCorporateFraud)
            {
                confrontHeadlineText.text = "1/2 Hanya Bukti Dokumen — Neutral Ending";
                confrontHeadlineText.color = ColAmberStatus;
                confrontBodyText.text = "Operasi dihentikan sementara karena izin mati 2021, namun tanpa bukti fisik lapangan tuntutan pidana gagal dilanjutkan.";
            }
            else
            {
                confrontHeadlineText.text = "0/2 Tanpa Bukti — Bad Ending (Bencana Terabaikan)";
                confrontHeadlineText.color = ColRedAccent;
                confrontBodyText.text = "Investigasi gagal total. Pak Hendra akan mengusirmu dan pembalakan liar terus menghancurkan Hutan Lindung Rano-Tawa.";
            }
        }
    }

    private Sprite GetPolaroidSprite(ClueSlotId id)
    {
        if (assetBank == null) return null;
        switch (id)
        {
            case ClueSlotId.Clue01_BoundarySign: return assetBank.polaroidClue01;
            case ClueSlotId.Pembanding_NaturalLog: return assetBank.polaroidPembanding;
            case ClueSlotId.Clue02_EbonyStump: return assetBank.polaroidClue02;
            case ClueSlotId.Clue03_ExcavatorLogbook: return assetBank.polaroidClue03;
            case ClueSlotId.Clue04_PermitDocument: return assetBank.polaroidClue04;
            default: return null;
        }
    }

    private Sprite GetStempelSprite(ClueSlotId id)
    {
        if (assetBank == null) return null;
        switch (id)
        {
            case ClueSlotId.Clue01_BoundarySign: return assetBank.stempelClue01;
            case ClueSlotId.Pembanding_NaturalLog: return assetBank.stempelPembanding;
            case ClueSlotId.Clue02_EbonyStump: return assetBank.stempelClue02;
            case ClueSlotId.Clue03_ExcavatorLogbook: return assetBank.stempelClue03;
            case ClueSlotId.Clue04_PermitDocument: return assetBank.stempelClue04;
            default: return null;
        }
    }

    private Sprite GetDeduksiCardSprite(int index)
    {
        if (assetBank == null) return null;
        switch (index)
        {
            case 0: return assetBank.kartuClue01;
            case 1: return assetBank.kartuClue02;
            case 2: return assetBank.kartuClue03;
            case 3: return assetBank.kartuClue04;
            default: return null;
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

    private void ResolveAssetsAndFonts()
    {
        if (assetBank == null)
        {
            assetBank = JournalUIAssetBank.LoadRuntimeBank();
        }

        if (assetBank != null)
        {
            if (fontTypewriter == null) fontTypewriter = assetBank.typewriterFont;
            if (fontHandwriting == null) fontHandwriting = assetBank.handwritingFont;
        }

        if (fontTypewriter == null && RadioDialogueManager.Instance != null)
        {
            fontTypewriter = RadioDialogueManager.Instance.CustomFont;
        }
        if (fontHandwriting == null && RadioDialogueManager.Instance != null)
        {
            fontHandwriting = RadioDialogueManager.Instance.MonologueFont != null
                ? RadioDialogueManager.Instance.MonologueFont
                : RadioDialogueManager.Instance.CustomFont;
        }
        if (fontTypewriter == null) fontTypewriter = TMP_Settings.defaultFontAsset;
        if (fontHandwriting == null) fontHandwriting = fontTypewriter;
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
        ResolveAssetsAndFonts();

        GameObject canvasObj = new GameObject("JournalCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;

        // Reference 1600x900 Match Height agar buku 1440x900 muat utuh proporsional di 16:9 maupun 16:10
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        canvasObj.AddComponent<GraphicRaycaster>();
        journalCanvas = canvasObj;

        // 1. Minimalist Exploration HUD Hint (Pojok Kanan Atas)
        hudHintRoot = new GameObject("JournalHudHint");
        hudHintRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform hudRect = hudHintRoot.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(1f, 1f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.pivot = new Vector2(1f, 1f);
        hudRect.anchoredPosition = new Vector2(-24f, -20f);
        hudRect.sizeDelta = new Vector2(390f, 30f);

        Image hudBg = hudHintRoot.AddComponent<Image>();
        hudBg.color = new Color(0.13f, 0.12f, 0.09f, 0.72f);
        hudBg.raycastTarget = false;

        hudHintText = CreateTMP("HudText", hudHintRoot.transform, fontTypewriter, 12.5f, FontStyles.Normal, ColBtnTextLight);
        hudHintText.alignment = TextAlignmentOptions.Center;
        hudHintText.raycastTarget = false;
        StretchFill(hudHintText.rectTransform, 8f, 2f);

        // 2. Toast Notifikasi Bukti Tercatat
        toastRoot = new GameObject("EvidenceToast");
        toastRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform toastRect = toastRoot.AddComponent<RectTransform>();
        toastRect.anchorMin = new Vector2(1f, 1f);
        toastRect.anchorMax = new Vector2(1f, 1f);
        toastRect.pivot = new Vector2(1f, 1f);
        toastRect.anchoredPosition = new Vector2(-24f, -56f);
        toastRect.sizeDelta = new Vector2(450f, 34f);

        Image toastBg = toastRoot.AddComponent<Image>();
        toastBg.color = ColCardCream;
        toastBg.raycastTarget = false;

        Outline toastOutline = toastRoot.AddComponent<Outline>();
        toastOutline.effectColor = ColRedAccent;
        toastOutline.effectDistance = new Vector2(1.5f, -1.5f);

        toastCanvasGroup = toastRoot.AddComponent<CanvasGroup>();
        toastCanvasGroup.blocksRaycasts = false;

        toastText = CreateTMP("ToastText", toastRoot.transform, fontTypewriter, 12.5f, FontStyles.Bold, ColInkDark);
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.raycastTarget = false;
        StretchFill(toastText.rectTransform, 10f, 2f);
        toastRoot.SetActive(false);

        // 3. Fullscreen Olive-Forest Desk Backdrop
        journalPanel = new GameObject("JournalPanel");
        journalPanel.transform.SetParent(canvasObj.transform, false);
        StretchFill(journalPanel.AddComponent<RectTransform>(), 0f, 0f);
        Image backdropImg = journalPanel.AddComponent<Image>();
        backdropImg.color = ColBackdrop;

        // 4. Centered 1440x900 Book Stage (exact Figma coordinate frame!)
        GameObject bookStage = new GameObject("BookStage_1440x900");
        bookStage.transform.SetParent(journalPanel.transform, false);
        RectTransform stageRect = bookStage.AddComponent<RectTransform>();
        stageRect.anchorMin = new Vector2(0.5f, 0.5f);
        stageRect.anchorMax = new Vector2(0.5f, 0.5f);
        stageRect.pivot = new Vector2(0.5f, 0.5f);
        stageRect.anchoredPosition = Vector2.zero;
        stageRect.sizeDelta = new Vector2(1440f, 900f);

        // Base Open Book Artwork from Figma
        GameObject bookImgObj = new GameObject("Buku_Jurnal");
        bookImgObj.transform.SetParent(bookStage.transform, false);
        StretchFill(bookImgObj.AddComponent<RectTransform>(), 0f, 0f);
        Image bookImg = bookImgObj.AddComponent<Image>();
        if (assetBank != null && assetBank.bukuJurnal != null)
        {
            bookImg.sprite = assetBank.bukuJurnal;
            bookImg.color = Color.white;
        }
        else
        {
            bookImg.color = ColTabActive;
        }
        bookImg.raycastTarget = false;

        // Bookmark Tabs (Right edge of book: x=1346)
        tabBuktiBg = CreateBookmarkTab(bookStage.transform, "Tab_Bukti", "Bukti", 1346f, 154f, () => SwitchTab(JournalTab.Bukti));
        tabDeduksiBg = CreateBookmarkTab(bookStage.transform, "Tab_Deduksi", "Deduksi", 1346f, 294f, () => SwitchTab(JournalTab.Deduksi));

        // Subtle Close Button above top-right cover edge
        GameObject closeObj = new GameObject("CloseButton");
        closeObj.transform.SetParent(bookStage.transform, false);
        PlaceFigmaRect(closeObj.AddComponent<RectTransform>(), 1208f, 6f, 165f, 28f, 0f);
        Image closeBg = closeObj.AddComponent<Image>();
        closeBg.color = new Color(0.23f, 0.165f, 0.11f, 0.92f);
        Button closeBtn = closeObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(CloseJournal);
        TextMeshProUGUI closeTmp = CreateTMP("Label", closeObj.transform, fontTypewriter, 12f, FontStyles.Bold, ColBtnTextLight);
        closeTmp.text = "[Tab / J] Tutup";
        closeTmp.alignment = TextAlignmentOptions.Center;
        StretchFill(closeTmp.rectTransform, 4f, 0f);

        // Build Tab 1 (Bukti) & Tab 2 (Deduksi)
        BuildBuktiTab(bookStage.transform);
        BuildDeduksiTab(bookStage.transform);

        UpdateJournalDisplay();
    }

    private Image CreateBookmarkTab(Transform parent, string objName, string label, float x, float y, UnityEngine.Events.UnityAction onClick)
    {
        GameObject tabObj = new GameObject(objName);
        tabObj.transform.SetParent(parent, false);
        PlaceFigmaRect(tabObj.AddComponent<RectTransform>(), x, y, 48f, 126f, 0f);
        Image bg = tabObj.AddComponent<Image>();
        bg.color = ColTabActive;

        Button btn = tabObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(tabObj.transform, false);
        RectTransform tr = txtObj.AddComponent<RectTransform>();
        tr.anchorMin = new Vector2(0.5f, 0.5f);
        tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.pivot = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(110f, 36f);
        tr.localEulerAngles = new Vector3(0f, 0f, -90f);

        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.font = fontTypewriter;
        tmp.text = label;
        tmp.fontSize = 15.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = ColInkDark;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return bg;
    }

    private void BuildBuktiTab(Transform bookStage)
    {
        buktiRoot = new GameObject("TabContent_Bukti");
        buktiRoot.transform.SetParent(bookStage, false);
        StretchFill(buktiRoot.AddComponent<RectTransform>(), 0f, 0f);

        // Left Page Header
        TextMeshProUGUI subH = CreateTMP("SubHeader", buktiRoot.transform, fontTypewriter, 16f, FontStyles.Normal, ColInkMuted);
        subH.text = "Catatan lapangan Rangga, Rano-Tawa";
        PlaceFigmaRect(subH.rectTransform, 140f, 92f, 550f, 26f);

        TextMeshProUGUI mainH = CreateTMP("MainHeader", buktiRoot.transform, fontTypewriter, 33f, FontStyles.Bold, ColInkDark);
        mainH.text = "Daftar barang bukti";
        PlaceFigmaRect(mainH.rectTransform, 140f, 128f, 560f, 48f);

        // Hand-drawn Red Pencil Oval behind/around active row
        GameObject ovalObj = new GameObject("Lingkaran_Pensil");
        ovalObj.transform.SetParent(buktiRoot.transform, false);
        pencilCircleRect = ovalObj.AddComponent<RectTransform>();
        PlaceFigmaRect(pencilCircleRect, 126f, 221f, 476f, 93f);
        Image ovalImg = ovalObj.AddComponent<Image>();
        if (assetBank != null && assetBank.lingkaranPensil != null)
        {
            ovalImg.sprite = assetBank.lingkaranPensil;
            ovalImg.preserveAspect = true;
        }
        else
        {
            ovalImg.color = new Color(0.588f, 0.161f, 0.110f, 0.25f);
        }
        ovalImg.raycastTarget = false;

        // 5 Clickable Evidence Rows
        for (int i = 0; i < ClueCatalog.Length; i++)
        {
            ClueSpec spec = ClueCatalog[i];
            int capturedIdx = i;

            GameObject rowObj = new GameObject($"Baris_{spec.id}");
            rowObj.transform.SetParent(buktiRoot.transform, false);
            PlaceFigmaRect(rowObj.AddComponent<RectTransform>(), 131f, spec.rowY, 549f, spec.rowHeight, spec.rowTiltDeg);

            Image rowHit = rowObj.AddComponent<Image>();
            rowHit.color = new Color(1f, 1f, 1f, 0f);
            Button rowBtn = rowObj.AddComponent<Button>();
            rowBtn.onClick.AddListener(() => SelectBuktiRow(capturedIdx));

            TextMeshProUGUI tTitle = CreateTMP("Title", rowObj.transform, fontHandwriting, 20.5f, FontStyles.Bold, ColInkDark);
            tTitle.alignment = TextAlignmentOptions.BottomLeft;
            tTitle.enableWordWrapping = true;
            tTitle.raycastTarget = false;
            RectTransform ttR = tTitle.rectTransform;
            ttR.anchorMin = new Vector2(0.02f, 0.44f);
            ttR.anchorMax = new Vector2(0.98f, 0.92f);
            ttR.offsetMin = Vector2.zero;
            ttR.offsetMax = Vector2.zero;
            buktiRowTitleTexts[i] = tTitle;

            TextMeshProUGUI tZone = CreateTMP("Zone", rowObj.transform, fontHandwriting, 15f, FontStyles.Italic, ColInkMuted);
            tZone.alignment = TextAlignmentOptions.TopLeft;
            tZone.raycastTarget = false;
            RectTransform tzR = tZone.rectTransform;
            tzR.anchorMin = new Vector2(0.055f, 0.08f);
            tzR.anchorMax = new Vector2(0.98f, 0.42f);
            tzR.offsetMin = Vector2.zero;
            tzR.offsetMax = Vector2.zero;
            buktiRowZoneTexts[i] = tZone;
        }

        // Right Page: Polaroid Photo (794, 94, 471, 351)
        GameObject polObj = new GameObject("Polaroid_Detail");
        polObj.transform.SetParent(buktiRoot.transform, false);
        PlaceFigmaRect(polObj.AddComponent<RectTransform>(), 794f, 94f, 471f, 351f);
        detailPolaroidImg = polObj.AddComponent<Image>();
        detailPolaroidImg.preserveAspect = true;
        detailPolaroidImg.raycastTarget = false;

        // Locked overlay inside Polaroid when clue hasn't been discovered in-world yet
        detailLockedOverlay = new GameObject("LockedOverlay");
        detailLockedOverlay.transform.SetParent(polObj.transform, false);
        StretchFill(detailLockedOverlay.AddComponent<RectTransform>(), 28f, 32f);
        Image lockBg = detailLockedOverlay.AddComponent<Image>();
        lockBg.color = new Color(0.16f, 0.14f, 0.11f, 0.72f);
        lockBg.raycastTarget = false;
        TextMeshProUGUI lockTmp = CreateTMP("LockLabel", detailLockedOverlay.transform, fontTypewriter, 16f, FontStyles.Bold, ColBtnTextLight);
        lockTmp.text = "BELUM DITEMUKAN\nDI LAPANGAN";
        lockTmp.alignment = TextAlignmentOptions.Center;
        StretchFill(lockTmp.rectTransform, 12f, 12f);

        // Decorative overlays from Figma: Selotip, Klip Kertas, Panah Merah
        CreateDecorImage(buktiRoot.transform, "Selotip", assetBank != null ? assetBank.selotip : null, 964f, 82f, 132f, 43f);
        CreateDecorImage(buktiRoot.transform, "Klip_Kertas", assetBank != null ? assetBank.klipKertas : null, 812f, 72f, 28f, 85f);
        CreateDecorImage(buktiRoot.transform, "Panah_Merah", assetBank != null ? assetBank.panahMerah : null, 1215f, 124f, 67f, 118f);

        // Stempel (1098, 439, 213, 65)
        GameObject stObj = new GameObject("Stempel_Detail");
        stObj.transform.SetParent(buktiRoot.transform, false);
        PlaceFigmaRect(stObj.AddComponent<RectTransform>(), 1098f, 439f, 213f, 65f);
        detailStempelImg = stObj.AddComponent<Image>();
        detailStempelImg.preserveAspect = true;
        detailStempelImg.raycastTarget = false;

        // Clue Detail Title & Field Notes
        detailTitleText = CreateTMP("DetailTitle", buktiRoot.transform, fontTypewriter, 20f, FontStyles.Bold, ColInkDark);
        detailTitleText.alignment = TextAlignmentOptions.TopLeft;
        detailTitleText.enableWordWrapping = true;
        PlaceFigmaRect(detailTitleText.rectTransform, 780f, 462f, 312f, 58f);

        detailFieldNoteText = CreateTMP("FieldNotes", buktiRoot.transform, fontHandwriting, 17f, FontStyles.Italic, ColInkDark);
        detailFieldNoteText.alignment = TextAlignmentOptions.TopLeft;
        detailFieldNoteText.enableWordWrapping = true;
        PlaceFigmaRect(detailFieldNoteText.rectTransform, 780f, 530f, 520f, 155f);

        // Catatan Nadia Box (779, 700, 533, 137, slight tilt)
        detailNadiaBox = new GameObject("Catatan_Nadia");
        detailNadiaBox.transform.SetParent(buktiRoot.transform, false);
        PlaceFigmaRect(detailNadiaBox.AddComponent<RectTransform>(), 779f, 700f, 533f, 137f, 1.2f);
        Image nadiaBg = detailNadiaBox.AddComponent<Image>();
        nadiaBg.color = ColCardCream;

        TextMeshProUGUI nadiaH = CreateTMP("NadiaHeader", detailNadiaBox.transform, fontTypewriter, 13.5f, FontStyles.Bold, ColRedAccent);
        nadiaH.text = "Kata Nadia di radio (STADI 2025):";
        nadiaH.alignment = TextAlignmentOptions.TopLeft;
        RectTransform nhR = nadiaH.rectTransform;
        nhR.anchorMin = new Vector2(0.035f, 0.72f);
        nhR.anchorMax = new Vector2(0.965f, 0.92f);
        nhR.offsetMin = Vector2.zero;
        nhR.offsetMax = Vector2.zero;

        detailNadiaBodyText = CreateTMP("NadiaBody", detailNadiaBox.transform, fontHandwriting, 15.5f, FontStyles.Italic, ColInkDark);
        detailNadiaBodyText.alignment = TextAlignmentOptions.TopLeft;
        detailNadiaBodyText.enableWordWrapping = true;
        RectTransform nbR = detailNadiaBodyText.rectTransform;
        nbR.anchorMin = new Vector2(0.035f, 0.08f);
        nbR.anchorMax = new Vector2(0.965f, 0.70f);
        nbR.offsetMin = Vector2.zero;
        nbR.offsetMax = Vector2.zero;
    }

    private void BuildDeduksiTab(Transform bookStage)
    {
        deduksiRoot = new GameObject("TabContent_Deduksi");
        deduksiRoot.transform.SetParent(bookStage, false);
        StretchFill(deduksiRoot.AddComponent<RectTransform>(), 0f, 0f);

        // Left Page Header
        TextMeshProUGUI subL = CreateTMP("SubHeaderL", deduksiRoot.transform, fontTypewriter, 15.5f, FontStyles.Normal, ColInkMuted);
        subL.text = "Analisis lapangan Rangga";
        PlaceFigmaRect(subL.rectTransform, 140f, 92f, 520f, 24f);

        TextMeshProUGUI mainL = CreateTMP("MainHeaderL", deduksiRoot.transform, fontTypewriter, 31f, FontStyles.Bold, ColInkDark);
        mainL.text = "Meja Deduksi";
        PlaceFigmaRect(mainL.rectTransform, 140f, 126f, 520f, 44f);

        TextMeshProUGUI introL = CreateTMP("IntroL", deduksiRoot.transform, fontHandwriting, 15f, FontStyles.Italic, ColInkMuted);
        introL.text = "Hubungkan 2 Bukti: klik 2 kartu bukti yang berkaitan untuk menarik benang merah & membongkar alibi bencana alam.";
        introL.enableWordWrapping = true;
        PlaceFigmaRect(introL.rectTransform, 140f, 174f, 524f, 54f);

        // 2x2 Polaroid Deduction Cards (exact Figma positions & tilts)
        Vector4[] cardRects = new Vector4[]
        {
            new Vector4(134f, 239f, 249f, 205f), // CLUE-01
            new Vector4(415f, 232f, 248f, 204f), // CLUE-02
            new Vector4(143f, 469f, 247f, 202f), // CLUE-03
            new Vector4(411f, 462f, 248f, 204f)  // CLUE-04
        };
        float[] cardTilts = new float[] { 2.2f, -1.8f, -1.5f, 1.9f };
        Vector2[] pinPos = new Vector2[]
        {
            new Vector2(252f, 237f),
            new Vector2(532f, 229f),
            new Vector2(260f, 465f),
            new Vector2(528f, 459f)
        };
        Vector2[] badgePos = new Vector2[]
        {
            new Vector2(278f, 260f),
            new Vector2(558f, 252f),
            new Vector2(286f, 488f),
            new Vector2(554f, 482f)
        };

        for (int i = 0; i < 4; i++)
        {
            int capturedCard = i;
            Vector4 cr = cardRects[i];

            GameObject cardObj = new GameObject($"Kartu_CLUE0{i + 1}");
            cardObj.transform.SetParent(deduksiRoot.transform, false);
            PlaceFigmaRect(cardObj.AddComponent<RectTransform>(), cr.x, cr.y, cr.z, cr.w, cardTilts[i]);

            Image cImg = cardObj.AddComponent<Image>();
            Sprite cSprite = GetDeduksiCardSprite(i);
            if (cSprite != null)
            {
                cImg.sprite = cSprite;
                cImg.preserveAspect = true;
            }
            else
            {
                cImg.color = ColCardCream;
            }
            dedCardImages[i] = cImg;

            Outline outl = cardObj.AddComponent<Outline>();
            outl.effectColor = ColRedAccent;
            outl.effectDistance = new Vector2(3.5f, -3.5f);
            outl.enabled = false;
            dedCardOutlines[i] = outl;

            Button cBtn = cardObj.AddComponent<Button>();
            cBtn.onClick.AddListener(() => OnDeduksiCardClicked(capturedCard));

            // Locked overlay if player hasn't found this clue in the world yet
            GameObject lockObj = new GameObject("LockedBanner");
            lockObj.transform.SetParent(cardObj.transform, false);
            RectTransform lR = lockObj.AddComponent<RectTransform>();
            lR.anchorMin = new Vector2(0.08f, 0.36f);
            lR.anchorMax = new Vector2(0.92f, 0.64f);
            lR.offsetMin = Vector2.zero;
            lR.offsetMax = Vector2.zero;
            Image lBg = lockObj.AddComponent<Image>();
            lBg.color = new Color(0.16f, 0.14f, 0.11f, 0.85f);
            lBg.raycastTarget = false;
            TextMeshProUGUI lTxt = CreateTMP("Text", lockObj.transform, fontTypewriter, 11.5f, FontStyles.Bold, ColBtnTextLight);
            lTxt.text = "BELUM DITEMUKAN";
            lTxt.alignment = TextAlignmentOptions.Center;
            lTxt.raycastTarget = false;
            StretchFill(lTxt.rectTransform, 4f, 2f);
            dedLockedOverlays[i] = lockObj;

            // Badge TERHUBUNG (placed on top of card corner in book space)
            GameObject badgeObj = new GameObject($"Terhubung_{i + 1}");
            badgeObj.transform.SetParent(deduksiRoot.transform, false);
            PlaceFigmaRect(badgeObj.AddComponent<RectTransform>(), badgePos[i].x, badgePos[i].y, 90f, 18f);
            Image bImg = badgeObj.AddComponent<Image>();
            if (assetBank != null && assetBank.badgeTerhubung != null)
            {
                bImg.sprite = assetBank.badgeTerhubung;
                bImg.preserveAspect = true;
            }
            else
            {
                bImg.color = ColRedAccent;
            }
            bImg.raycastTarget = false;
            badgeObj.SetActive(false);
            dedConnectedBadges[i] = badgeObj;
        }

        // Red Detective Strings (Benang Merah) rendered above cards and below pins
        benangFisikObj = CreateDecorImage(deduksiRoot.transform, "Benang_Merah_Fisik", assetBank != null ? assetBank.benangMerahFisik : null, 267f, 236f, 272f, 236f);
        benangDokumenObj = CreateDecorImage(deduksiRoot.transform, "Benang_Merah_Dokumen", assetBank != null ? assetBank.benangMerahDokumen : null, 259f, 244f, 276f, 222f);
        if (benangFisikObj != null) benangFisikObj.SetActive(false);
        if (benangDokumenObj != null) benangDokumenObj.SetActive(false);

        // Red Push-Pins (on top of strings)
        for (int i = 0; i < 4; i++)
        {
            GameObject pinObj = CreateDecorImage(deduksiRoot.transform, $"Pin_{i + 1}", assetBank != null ? assetBank.pinMerah : null, pinPos[i].x, pinPos[i].y, 16f, 16f);
            dedPinRects[i] = pinObj.GetComponent<RectTransform>();
        }

        // Pesan Salah Box (139, 695, 531, 99, slight tilt)
        mismatchBoxObj = new GameObject("Pesan_Salah");
        mismatchBoxObj.transform.SetParent(deduksiRoot.transform, false);
        PlaceFigmaRect(mismatchBoxObj.AddComponent<RectTransform>(), 139f, 695f, 531f, 96f, 1.0f);
        Image mmBg = mismatchBoxObj.AddComponent<Image>();
        mmBg.color = ColCardCream;
        Outline mmOut = mismatchBoxObj.AddComponent<Outline>();
        mmOut.effectColor = ColRedAccent;
        mmOut.effectDistance = new Vector2(1.5f, -1.5f);

        mismatchBoxText = CreateTMP("MismatchText", mismatchBoxObj.transform, fontHandwriting, 15.5f, FontStyles.Italic, ColRedAccent);
        mismatchBoxText.alignment = TextAlignmentOptions.MidlineLeft;
        mismatchBoxText.enableWordWrapping = true;
        StretchFill(mismatchBoxText.rectTransform, 16f, 10f);
        mismatchBoxObj.SetActive(false);

        // Right Page Header
        TextMeshProUGUI subR = CreateTMP("SubHeaderR", deduksiRoot.transform, fontTypewriter, 15.5f, FontStyles.Normal, ColInkMuted);
        subR.text = "Eureka Moment — Sintesis Bukti";
        PlaceFigmaRect(subR.rectTransform, 776f, 92f, 520f, 24f);

        TextMeshProUGUI mainR = CreateTMP("MainHeaderR", deduksiRoot.transform, fontTypewriter, 28f, FontStyles.Bold, ColInkDark);
        mainR.text = "Kesimpulan Investigasi";
        PlaceFigmaRect(mainR.rectTransform, 776f, 126f, 540f, 40f);

        // Kesimpulan 1 & 2 Cards
        CreateConclusionBox(deduksiRoot.transform, "Kesimpulan_1", 775f, 184f, 532f, 184f,
            out concl1Bg, out concl1Rect, out concl1TopText, out concl1TitleText, out concl1BodyText, out concl1EurekaObj);
        CreateConclusionBox(deduksiRoot.transform, "Kesimpulan_2", 775f, 376f, 532f, 184f,
            out concl2Bg, out concl2Rect, out concl2TopText, out concl2TitleText, out concl2BodyText, out concl2EurekaObj);

        // Status Konfrontasi Pak Hendra (Zona 4)
        TextMeshProUGUI stHeader = CreateTMP("ConfrontHeader", deduksiRoot.transform, fontTypewriter, 13.5f, FontStyles.Bold, ColInkDark);
        stHeader.text = "Status Konfrontasi Pak Hendra (Zona 4)";
        PlaceFigmaRect(stHeader.rectTransform, 776f, 582f, 410f, 22f);

        dedCountText = CreateTMP("DedCount", deduksiRoot.transform, fontTypewriter, 13f, FontStyles.Bold, ColRedAccent);
        dedCountText.alignment = TextAlignmentOptions.TopRight;
        PlaceFigmaRect(dedCountText.rectTransform, 1185f, 582f, 122f, 22f);

        confrontHeadlineText = CreateTMP("ConfrontHeadline", deduksiRoot.transform, fontTypewriter, 14f, FontStyles.Bold, ColRedAccent);
        confrontHeadlineText.enableWordWrapping = true;
        PlaceFigmaRect(confrontHeadlineText.rectTransform, 776f, 610f, 532f, 34f);

        confrontBodyText = CreateTMP("ConfrontBody", deduksiRoot.transform, fontHandwriting, 15.5f, FontStyles.Italic, ColInkDark);
        confrontBodyText.enableWordWrapping = true;
        PlaceFigmaRect(confrontBodyText.rectTransform, 776f, 654f, 515f, 88f);

        // Reset Deduksi Button (776, 760, 180, 40)
        GameObject resetObj = new GameObject("Reset_Deduksi");
        resetObj.transform.SetParent(deduksiRoot.transform, false);
        PlaceFigmaRect(resetObj.AddComponent<RectTransform>(), 776f, 760f, 180f, 40f);
        Image rImg = resetObj.AddComponent<Image>();
        rImg.color = ColInkDark;
        Button rBtn = resetObj.AddComponent<Button>();
        rBtn.onClick.AddListener(OnResetDeductionClicked);

        TextMeshProUGUI rTxt = CreateTMP("Label", resetObj.transform, fontTypewriter, 13.5f, FontStyles.Bold, ColBtnTextLight);
        rTxt.text = "Reset Deduksi";
        rTxt.alignment = TextAlignmentOptions.Center;
        StretchFill(rTxt.rectTransform, 6f, 2f);
    }

    private void CreateConclusionBox(
        Transform parent,
        string name,
        float x, float y, float w, float h,
        out Image bgImg,
        out RectTransform rect,
        out TextMeshProUGUI topTmp,
        out TextMeshProUGUI titleTmp,
        out TextMeshProUGUI bodyTmp,
        out GameObject eurekaObj)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent, false);
        rect = box.AddComponent<RectTransform>();
        PlaceFigmaRect(rect, x, y, w, h);
        bgImg = box.AddComponent<Image>();
        bgImg.color = ColCardLocked;

        topTmp = CreateTMP("TopTag", box.transform, fontTypewriter, 12f, FontStyles.Bold, ColInkMuted);
        topTmp.alignment = TextAlignmentOptions.TopLeft;
        RectTransform topR = topTmp.rectTransform;
        topR.anchorMin = new Vector2(0.03f, 0.80f);
        topR.anchorMax = new Vector2(0.74f, 0.94f);
        topR.offsetMin = Vector2.zero;
        topR.offsetMax = Vector2.zero;

        TextMeshProUGUI eurekaTmp = CreateTMP("EurekaStamp", box.transform, fontTypewriter, 18f, FontStyles.Bold, ColRedAccent);
        eurekaTmp.text = "EUREKA!";
        eurekaTmp.alignment = TextAlignmentOptions.TopRight;
        RectTransform euR = eurekaTmp.rectTransform;
        euR.anchorMin = new Vector2(0.75f, 0.78f);
        euR.anchorMax = new Vector2(0.97f, 0.95f);
        euR.offsetMin = Vector2.zero;
        euR.offsetMax = Vector2.zero;
        eurekaObj = eurekaTmp.gameObject;
        eurekaObj.SetActive(false);

        titleTmp = CreateTMP("Title", box.transform, fontTypewriter, 15f, FontStyles.Bold, ColInkDark);
        titleTmp.alignment = TextAlignmentOptions.TopLeft;
        titleTmp.enableWordWrapping = true;
        RectTransform titR = titleTmp.rectTransform;
        titR.anchorMin = new Vector2(0.03f, 0.52f);
        titR.anchorMax = new Vector2(0.78f, 0.80f);
        titR.offsetMin = Vector2.zero;
        titR.offsetMax = Vector2.zero;

        bodyTmp = CreateTMP("Body", box.transform, fontHandwriting, 14.5f, FontStyles.Italic, ColInkMuted);
        bodyTmp.alignment = TextAlignmentOptions.TopLeft;
        bodyTmp.enableWordWrapping = true;
        RectTransform bodR = bodyTmp.rectTransform;
        bodR.anchorMin = new Vector2(0.03f, 0.06f);
        bodR.anchorMax = new Vector2(0.97f, 0.52f);
        bodR.offsetMin = Vector2.zero;
        bodR.offsetMax = Vector2.zero;
    }

    private GameObject CreateDecorImage(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        PlaceFigmaRect(obj.AddComponent<RectTransform>(), x, y, w, h);
        Image img = obj.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        else
        {
            img.color = Color.clear;
        }
        img.raycastTarget = false;
        return obj;
    }

    private static void PlaceFigmaRect(RectTransform rt, float x, float y, float w, float h, float rotDeg = 0f)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
        rt.localEulerAngles = new Vector3(0f, 0f, rotDeg);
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
