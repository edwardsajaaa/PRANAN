using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public enum EndingType
{
    None,
    EndingA_Good,
    EndingB_Neutral,
    EndingC_Bad
}

public class DialogueManager : MonoBehaviour
{
    private static DialogueManager instance;
    public static DialogueManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<DialogueManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("DialogueManager");
                    instance = go.AddComponent<DialogueManager>();
                }
            }
            return instance;
        }
    }

    [Header("UI Containers")]
    public GameObject dialogueCanvas;
    public GameObject dialoguePanel;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueBodyText;
    public Transform optionsContainer;

    [Header("Ending Screen")]
    public GameObject endingPanel;
    public TextMeshProUGUI endingBadgeText;
    public TextMeshProUGUI endingTitleText;
    public TextMeshProUGUI endingSynopsisText;
    public Button restartButton;
    public Button mainMenuButton;

    [Header("Typography & Minimalist Style")]
    [Tooltip("Jika kosong, otomatis mengambil font FragmentMono dari RadioDialogueManager")]
    public TMP_FontAsset customFont;

    private List<GameObject> activeOptionButtons = new List<GameObject>();
    private Coroutine cameraFocusRoutine;
    private NPCMandor activeMandor;
    private bool isConfrontationActive = false;
    private static Sprite cachedBottomGradientSprite;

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
        EnsureDialogueUI();
        if (!isConfrontationActive && dialoguePanel != null) dialoguePanel.SetActive(false);
        if (endingPanel != null && (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState != GameState.Ending))
        {
            endingPanel.SetActive(false);
        }
    }

    public void StartConfrontation(NPCMandor mandor)
    {
        if (RadioDialogueManager.Instance != null)
        {
            RadioDialogueManager.Instance.DismissDialogueImmediate();
        }

        isConfrontationActive = true;
        activeMandor = mandor;
        EnsureDialogueUI();

        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(GameState.Dialogue);
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        if (endingPanel != null) endingPanel.SetActive(false);

        if (mandor != null)
        {
            if (cameraFocusRoutine != null) StopCoroutine(cameraFocusRoutine);
            cameraFocusRoutine = StartCoroutine(LockCameraOnMandorRoutine(mandor));
        }

        ShowOpeningLine(0);
    }

    private HendraAnimationController GetMandorAnim()
    {
        return activeMandor != null ? activeMandor.AnimationController : null;
    }

    private IEnumerator LockCameraOnMandorRoutine(NPCMandor mandor)
    {
        Camera cam = Camera.main;
        if (cam == null || mandor == null) yield break;

        Transform playerBody = cam.transform.parent;
        Vector3 targetPoint = mandor.GetFocusPoint();

        Vector3 dirToMandor = targetPoint - cam.transform.position;
        if (dirToMandor.sqrMagnitude < 0.001f) yield break;

        Quaternion targetWorldLook = Quaternion.LookRotation(dirToMandor.normalized, Vector3.up);
        Vector3 targetEuler = targetWorldLook.eulerAngles;
        float targetYaw = targetEuler.y;
        float targetPitch = targetEuler.x > 180f ? targetEuler.x - 360f : targetEuler.x;
        targetPitch = Mathf.Clamp(targetPitch, -40f, 40f);

        Quaternion startCamLocal = cam.transform.localRotation;
        Quaternion endCamLocal = Quaternion.Euler(targetPitch, 0f, 0f);

        Quaternion startBodyRot = playerBody != null ? playerBody.rotation : cam.transform.rotation;
        Quaternion endBodyRot = Quaternion.Euler(0f, targetYaw, 0f);

        float elapsed = 0f;
        float duration = 0.65f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (playerBody != null)
            {
                playerBody.rotation = Quaternion.Slerp(startBodyRot, endBodyRot, ease);
                cam.transform.localRotation = Quaternion.Slerp(startCamLocal, endCamLocal, ease);
            }
            else
            {
                cam.transform.rotation = Quaternion.Slerp(startBodyRot, targetWorldLook, ease);
            }

            yield return null;
        }

        if (playerBody != null)
        {
            playerBody.rotation = endBodyRot;
            cam.transform.localRotation = endCamLocal;
        }
        else
        {
            cam.transform.rotation = targetWorldLook;
        }

        cameraFocusRoutine = null;
    }

    private void ShowOpeningLine(int step)
    {
        HendraAnimationController mandorAnim = GetMandorAnim();

        switch (step)
        {
            case 0:
                if (mandorAnim != null) mandorAnim.PlayTurnGreet();
                ShowDialogueStep(
                    "Pak Hendra (Mandor Lapangan)",
                    "<i>(Nengok sambil masang muka kaget tapi sok ramah)</i> \"Eh, halo Dek! Siapa yang ngizinin masuk ke area kerja proyek? Adik ini dari tim pemantau lingkungan itu ya?\"",
                    ("Lanjutkan...", () => ShowOpeningLine(1))
                );
                break;

            case 1:
                if (mandorAnim != null) mandorAnim.PlayListen();
                ShowDialogueStep(
                    "Rangga",
                    "\"Saya Rangga, Pak. Saya ditugasin ngecek langsung laporan ratusan hektare hutan lindung yang hilang di bukit ini.\"",
                    ("Lanjutkan...", () => ShowOpeningLine(2))
                );
                break;

            case 2:
                EvaluateConvergingDecisionTree();
                break;
        }
    }

    public void EvaluateConvergingDecisionTree()
    {
        HendraAnimationController mandorAnim = GetMandorAnim();
        if (mandorAnim != null) mandorAnim.PlayLaughAndPointTimber();

        bool hasDoc = JournalManager.Instance != null && (JournalManager.Instance.hasDocumentClue || JournalManager.Instance.hasPermitFraud);
        bool hasPhys = JournalManager.Instance != null && (JournalManager.Instance.hasPhysicalClue || JournalManager.Instance.hasManMadeClue);

        const string mandorOpeningFinale =
            "<i>(Ketawa kecil sambil geleng-geleng kepala, menunjuk ke arah tumpukan kayu gelondongan)</i> \"Aduh, Dek Rangga... Coba lihat sendiri keliling kita. Kemarau tahun ini ganas banget, pohon-pohon tua pada mati kering, kesambar petir, terus roboh kena angin ribut! Kami bawa alat ke sini itu niatnya bantu pemerintah bersihin <b>kayu-kayu mati yang ditumpuk itu</b>, biar nggak busuk atau malah memicu kebakaran hutan. Jadi ini murni bencana alam, Dek, bukan penebangan liar!\"";

        if (hasDoc && hasPhys)
        {
            // RUTE 1: BUKTI LENGKAP
            ShowDialogueStep(
                "Pak Hendra (Mandor Lapangan)",
                mandorOpeningFinale,
                ("[Bongkar Semua Kebohongan: Tunjukkan Bukti Tunggul Gergaji, Log Ekskavator & Izin Kedaluwarsa]", PlayRoute1Sequence)
            );
        }
        else if (hasDoc && !hasPhys)
        {
            // RUTE 2: HANYA BUKTI DOKUMEN
            ShowDialogueStep(
                "Pak Hendra (Mandor Lapangan)",
                mandorOpeningFinale,
                ("[Gugat Surat Izin: Tunjukkan Dokumen Konsesi yang Kedaluwarsa]", PlayRoute2Sequence)
            );
        }
        else if (!hasDoc && hasPhys)
        {
            // RUTE 3: HANYA BUKTI FISIK
            ShowDialogueStep(
                "Pak Hendra (Mandor Lapangan)",
                mandorOpeningFinale,
                ("[Tunjukkan Bukti Fisik: Tunggul Gergaji Mesin & Ekskavator Tengah Malam]", PlayRoute3IntroSequence)
            );
        }
        else
        {
            // RUTE 4: TANPA BUKTI
            ShowDialogueStep(
                "Pak Hendra (Mandor Lapangan)",
                mandorOpeningFinale,
                ("[Tanya Biasa: Memangnya Beneran Gara-gara Angin Kemarau, Pak?]", PlayRoute4Sequence)
            );
        }
    }

    private void PlayRoute1Sequence()
    {
        PlayDialogueSequence(new (string speaker, string body, Action onShow)[]
        {
            (
                "Rangga",
                "\"Udahlah Pak Hendra, nggak usah nyalahin kemarau sama bencana alam! Pohon yang roboh kena angin atau petir itu seratnya patah berantakan, bukan kepotong rata 90 derajat pakai <b>gergaji mesin</b>! Saya udah foto semuanya mulai dari <b>tunggul kayu eboni</b> di lembah, catatan <b>ekskavator</b> Bapak yang kerja ngumpet-ngumpet jam dua subuh tanpa pelat nomor, sampai <b>surat izin</b> di meja tenda Bapak yang stempelnya udah mati dari tahun 2021 dan melanggar batas Hutan Lindung!\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Pak Hendra (Mandor Lapangan)",
                "<i>(Senyumnya langsung hilang, mukanya pucat dan mundur selangkah menyentuh pagar kayu tebing)</i> \"K-kamu... berani-beraninya bongkar tenda saya?! Dengar dulu, Dek, jangan gegabah! Kita bisa atur ini baik-baik. Saya di lapangan cuma jalanin perintah bos besar di pusat!\"",
                () => GetMandorAnim()?.PlayTalk()
            ),
            (
                "Rangga",
                "\"Simpan aja alasan Bapak buat polisi kehutanan nanti. Nadia, kirim semua foto bukti dan titik koordinat ini ke penegak hukum sekarang!\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Nadia (Via Radio)",
                "\"Semua berkas udah terkirim! Tim patroli gabungan lagi meluncur ke lokasi kamu sekarang!\"",
                () => GetMandorAnim()?.PlayListen()
            )
        }, "Lihat Epilog...", () => TriggerEnding(EndingType.EndingA_Good));
    }

    private void PlayRoute2Sequence()
    {
        PlayDialogueSequence(new (string speaker, string body, Action onShow)[]
        {
            (
                "Rangga",
                "\"Alasan pembersihan lahan Bapak itu ilegal! Saya udah lihat <b>papan dokumen surat tugas</b> di meja tenda logistik Bapak. Stempel izinnya udah mati sejak 2021, dan koordinat petanya jelas-jelas nabrak batas Hutan Lindung Negara!\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Pak Hendra (Mandor Lapangan)",
                "<i>(Mendengus kesal, tapi masih bisa ngeles)</i> \"Ck, itu cuma urusan perpanjangan kertas yang telat diurus sama orang kantor pusat! Lagian kamu nggak punya bukti fisik di lapangan kalau kami yang nebang pohon-pohon hidup itu. Ya udah, kami matiin mesin hari ini sampai surat barunya turun. Puas?!\"",
                () => GetMandorAnim()?.PlayTalk()
            )
        }, "Lihat Epilog...", () => TriggerEnding(EndingType.EndingB_Neutral));
    }

    private void PlayRoute3IntroSequence()
    {
        GetMandorAnim()?.PlayListen();
        ShowDialogueStep(
            "Rangga",
            "\"Bencana alam darimana, Pak?! Saya nemu puluhan <b>tunggul kayu</b> yang dipotong rapi pakai <b>gergaji mesin</b>, ditambah ada <b>ekskavator</b> yang disembunyiin di balik terpal lengkap sama <b>buku jadwal kerja tengah malam</b>!\"",
            ("Lanjutkan...", ShowRoute3PlayerAgencyChoice)
        );
    }

    private void ShowRoute3PlayerAgencyChoice()
    {
        GetMandorAnim()?.PlayPointTimberOnly();
        ShowDialogueStep(
            "Pak Hendra (Mandor Lapangan)",
            "<i>(Maju selangkah, nada suaranya menantang)</i> \"Terus kenapa kalau kami pakai gergaji mesin sama ekskavator?! Memangnya ngangkat <b>tumpukan kayu roboh segede gaban</b> itu harus pakai tangan kosong?! Kami ini kerja pegang surat izin konsesi resmi dari pemerintah, Dek! Memangnya kamu punya bukti kalau surat izin kami ilegal?!\"",
            ("[Gertak Balik: Ancam Sebar Nomor Mesin Ekskavator & Pencemaran Solar ke Media]", PlayRoute3ASequence),
            ("[Ragu-ragu / Mundur: Ngaku Belum Ngecek Surat Izin di Tenda]", PlayRoute3BSequence)
        );
    }

    private void PlayRoute3ASequence()
    {
        PlayDialogueSequence(new (string speaker, string body, Action onShow)[]
        {
            (
                "Rangga",
                "\"Kalau emang izinnya resmi, nggak mungkin kerja ngumpet-ngumpet jam dua pagi sambil buang limbah solar dari <b>drum bocor</b> ke hulu sungai warga! Nomor rangka ekskavator Bapak udah difoto dan teman saya di pos pusat siap nyebarin ke media nasional sama kementerian. Mau distop sekarang atau kantor pusat Bapak diaudit hari ini juga?!\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Pak Hendra (Mandor Lapangan)",
                "<i>(Mulai panik dan keringat dingin)</i> \"Sialan... Oke, oke! Stop semua mesin! Kami tarik mundur pekerja sore ini juga!\"",
                () => GetMandorAnim()?.PlayTalk()
            )
        }, "Lihat Epilog...", () => TriggerEnding(EndingType.EndingB_Neutral));
    }

    private void PlayRoute3BSequence()
    {
        PlayDialogueSequence(new (string speaker, string body, Action onShow)[]
        {
            (
                "Rangga",
                "\"S-saya emang belum ngecek surat izinnya sih, Pak... tapi tebangan pohon di bawah itu beneran mencurigakan...\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Pak Hendra (Mandor Lapangan)",
                "<i>(Ketawa ngakak meremehkan)</i> \"Hahaha! Masuk ke proyek orang modal curiga doang tapi buta aturan hukum! Udah sana pulang, sebelum saya panggil satpam buat nyeret kamu keluar dari bukit ini!\"",
                () => GetMandorAnim()?.PlayLaughShakeOnly()
            )
        }, "Lihat Epilog...", () => TriggerEnding(EndingType.EndingC_Bad));
    }

    private void PlayRoute4Sequence()
    {
        PlayDialogueSequence(new (string speaker, string body, Action onShow)[]
        {
            (
                "Rangga",
                "\"Tapi... bukit yang gundul ini luas banget, Pak. Apa iya kemarau sama angin ribut bisa bikin pohon tumbang sebanyak ini?\"",
                () => GetMandorAnim()?.PlayListen()
            ),
            (
                "Pak Hendra (Mandor Lapangan)",
                "\"Ya iyalah, Dek! Makanya kalau belum pernah turun ke hutan jangan gampang kemakan isu. Udah ya, kalau nggak ada bukti apa-apa yang kamu cari, mending balik kanan sekarang. Jangan ganggu orang lagi kerja!\"",
                () => GetMandorAnim()?.PlayLaughShakeOnly()
            )
        }, "Lihat Epilog...", () => TriggerEnding(EndingType.EndingC_Bad));
    }

    private void PlayDialogueSequence((string speaker, string body, Action onShow)[] lines, string finalButtonLabel, UnityEngine.Events.UnityAction onComplete)
    {
        if (lines == null || lines.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        ShowSequenceIndex(lines, 0, finalButtonLabel, onComplete);
    }

    private void ShowSequenceIndex((string speaker, string body, Action onShow)[] lines, int index, string finalButtonLabel, UnityEngine.Events.UnityAction onComplete)
    {
        bool isLast = index >= lines.Length - 1;
        string btnText = isLast ? finalButtonLabel : "Lanjutkan...";
        UnityEngine.Events.UnityAction nextAction = isLast
            ? onComplete
            : () => ShowSequenceIndex(lines, index + 1, finalButtonLabel, onComplete);

        lines[index].onShow?.Invoke();
        ShowDialogueStep(lines[index].speaker, lines[index].body, (btnText, nextAction));
    }

    private void ShowDialogueStep(string speaker, string body, params (string label, UnityEngine.Events.UnityAction action)[] choices)
    {
        ClearOptions();

        if (speakerNameText != null)
        {
            string formattedSpeaker = string.IsNullOrEmpty(speaker) ? string.Empty : (speaker.EndsWith(":") ? speaker : speaker + ":");
            speakerNameText.text = formattedSpeaker;
            speakerNameText.color = Color.white;
        }

        if (dialogueBodyText != null)
        {
            dialogueBodyText.text = body;
        }

        if (choices != null)
        {
            for (int i = 0; i < choices.Length; i++)
            {
                CreateDialogueOption(choices[i].label, choices[i].action);
            }
        }
    }

    private void CreateDialogueOption(string optionText, UnityEngine.Events.UnityAction onClickAction)
    {
        if (optionsContainer == null) return;

        TMP_FontAsset uiFont = ResolveFont();

        GameObject btnObj = new GameObject("OptionBtn");
        btnObj.transform.SetParent(optionsContainer, false);
        var bRect = btnObj.AddComponent<RectTransform>();
        bRect.sizeDelta = new Vector2(1200, 44);

        var bImg = btnObj.AddComponent<Image>();
        bImg.color = new Color(0f, 0f, 0f, 0.18f);

        var btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClickAction);

        var colors = btn.colors;
        colors.normalColor = new Color(0f, 0f, 0f, 0.18f);
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.16f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.25f);
        colors.selectedColor = new Color(1f, 1f, 1f, 0.14f);
        btn.colors = colors;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        var tRect = textObj.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0.015f, 0f);
        tRect.anchorMax = new Vector2(0.985f, 1f);
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        var tmp = textObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = $"> {optionText}";
        tmp.fontSize = 22;
        tmp.enableWordWrapping = true;
        tmp.color = new Color(0.95f, 0.95f, 0.95f, 0.95f);
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        AddSubtleShadow(textObj);

        activeOptionButtons.Add(btnObj);
    }

    private TMP_FontAsset ResolveFont()
    {
        if (customFont != null) return customFont;
        if (RadioDialogueManager.Instance != null && RadioDialogueManager.Instance.CustomFont != null)
        {
            return RadioDialogueManager.Instance.CustomFont;
        }
        return null;
    }

    private void AddSubtleShadow(GameObject target)
    {
        if (target == null) return;
        var shadow = target.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static Sprite GetBottomGradientSprite()
    {
        if (cachedBottomGradientSprite != null) return cachedBottomGradientSprite;

        const int height = 64;
        Texture2D tex = new Texture2D(1, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; y++)
        {
            float t = (float)y / (height - 1);
            // Lembut gelap di bawah, memudar bening penuh ke atas
            float alpha = Mathf.Pow(1f - t, 1.6f) * 0.68f;
            tex.SetPixel(0, y, new Color(0.02f, 0.03f, 0.04f, alpha));
        }

        tex.Apply();
        cachedBottomGradientSprite = Sprite.Create(tex, new Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f), 100f);
        return cachedBottomGradientSprite;
    }

    private void ClearOptions()
    {
        foreach (var obj in activeOptionButtons)
        {
            if (obj != null) Destroy(obj);
        }
        activeOptionButtons.Clear();
    }

    public void TriggerEnding(EndingType ending)
    {
        GetMandorAnim()?.PlayIdle();

        if (RadioDialogueManager.Instance != null)
        {
            RadioDialogueManager.Instance.DismissDialogueImmediate();
        }

        isConfrontationActive = false;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (endingPanel != null) endingPanel.SetActive(true);

        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.SetState(GameState.Ending);
        }

        switch (ending)
        {
            case EndingType.EndingA_Good:
                if (endingBadgeText != null)
                {
                    endingBadgeText.text = "<color=#4CAF50>ENDING A — GOOD ENDING</color>";
                }
                if (endingTitleText != null)
                {
                    endingTitleText.text = "\"Keadilan Terungkap\"";
                }
                if (endingSynopsisText != null)
                {
                    endingSynopsisText.text =
                        "Polisi kehutanan dan aparat hukum menyegel lokasi, menyita ekskavator dan tumpukan kayu gelondongan, " +
                        "menangkap Pak Hendra beserta jajaran direksi perusahaan, dan memulai program restorasi hutan Rano-Tawa.";
                }
                break;

            case EndingType.EndingB_Neutral:
                if (endingBadgeText != null)
                {
                    endingBadgeText.text = "<color=#FFC107>ENDING B — NEUTRAL ENDING</color>";
                }
                if (endingTitleText != null)
                {
                    endingTitleText.text = "\"Sanksi Setengah Hati\"";
                }
                if (endingSynopsisText != null)
                {
                    endingSynopsisText.text =
                        "Operasi dihentikan sementara dan perusahaan kena denda administrasi, namun dalang utama " +
                        "lolos dari jerat pidana karena kurangnya bukti forensik fisik.";
                }
                break;

            case EndingType.EndingC_Bad:
                if (endingBadgeText != null)
                {
                    endingBadgeText.text = "<color=#F44336>ENDING C — BAD ENDING</color>";
                }
                if (endingTitleText != null)
                {
                    endingTitleText.text = "\"Bencana Terabaikan\"";
                }
                if (endingSynopsisText != null)
                {
                    endingSynopsisText.text =
                        "Investigasi ditutup, penebangan berlanjut menghabiskan hutan, memicu kebakaran hebat di musim kemarau " +
                        "serta banjir bandang dan longsor saat musim hujan tiba (mengangkat fakta nyata bencana ekologis dari laporan STADI 2025).";
                }
                break;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            RestartGame();
        }
    }

    private void EnsureDialogueUI()
    {
        if (dialoguePanel != null && endingPanel != null) return;

        GameObject canvasObj = new GameObject("DialogueCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        dialogueCanvas = canvasObj;

        TMP_FontAsset uiFont = ResolveFont();

        dialoguePanel = new GameObject("DialoguePanel");
        dialoguePanel.transform.SetParent(canvasObj.transform, false);
        var pRect = dialoguePanel.AddComponent<RectTransform>();
        pRect.anchorMin = new Vector2(0f, 0f);
        pRect.anchorMax = new Vector2(1f, 0.44f);
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        var pImg = dialoguePanel.AddComponent<Image>();
        pImg.sprite = GetBottomGradientSprite();
        pImg.color = Color.white;
        pImg.raycastTarget = false;

        GameObject speakerObj = new GameObject("SpeakerName");
        speakerObj.transform.SetParent(dialoguePanel.transform, false);
        var sRect = speakerObj.AddComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0.08f, 0.74f);
        sRect.anchorMax = new Vector2(0.90f, 0.87f);
        sRect.offsetMin = Vector2.zero;
        sRect.offsetMax = Vector2.zero;
        speakerNameText = speakerObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) speakerNameText.font = uiFont;
        speakerNameText.text = "Pak Hendra (Mandor Lapangan):";
        speakerNameText.fontSize = 27;
        speakerNameText.fontStyle = FontStyles.Normal;
        speakerNameText.color = Color.white;
        speakerNameText.alignment = TextAlignmentOptions.BottomLeft;
        AddSubtleShadow(speakerObj);

        GameObject bodyObj = new GameObject("DialogueBody");
        bodyObj.transform.SetParent(dialoguePanel.transform, false);
        var bRect = bodyObj.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0.08f, 0.34f);
        bRect.anchorMax = new Vector2(0.90f, 0.71f);
        bRect.offsetMin = Vector2.zero;
        bRect.offsetMax = Vector2.zero;
        dialogueBodyText = bodyObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) dialogueBodyText.font = uiFont;
        dialogueBodyText.fontSize = 25;
        dialogueBodyText.enableWordWrapping = true;
        dialogueBodyText.color = Color.white;
        dialogueBodyText.alignment = TextAlignmentOptions.TopLeft;
        AddSubtleShadow(bodyObj);

        GameObject optObj = new GameObject("OptionsContainer");
        optObj.transform.SetParent(dialoguePanel.transform, false);
        var oRect = optObj.AddComponent<RectTransform>();
        oRect.anchorMin = new Vector2(0.08f, 0.06f);
        oRect.anchorMax = new Vector2(0.90f, 0.31f);
        oRect.offsetMin = Vector2.zero;
        oRect.offsetMax = Vector2.zero;

        var vlg = optObj.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;
        optionsContainer = optObj.transform;

        endingPanel = new GameObject("EndingPanel");
        endingPanel.transform.SetParent(canvasObj.transform, false);
        var epRect = endingPanel.AddComponent<RectTransform>();
        epRect.anchorMin = new Vector2(0.12f, 0.12f);
        epRect.anchorMax = new Vector2(0.88f, 0.88f);
        epRect.offsetMin = Vector2.zero;
        epRect.offsetMax = Vector2.zero;

        var epImg = endingPanel.AddComponent<Image>();
        epImg.color = new Color(0.06f, 0.07f, 0.09f, 0.98f);

        GameObject badgeObj = new GameObject("EndingBadge");
        badgeObj.transform.SetParent(endingPanel.transform, false);
        var badgeRect = badgeObj.AddComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0.05f, 0.86f);
        badgeRect.anchorMax = new Vector2(0.95f, 0.96f);
        badgeRect.offsetMin = Vector2.zero;
        badgeRect.offsetMax = Vector2.zero;
        endingBadgeText = badgeObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) endingBadgeText.font = uiFont;
        endingBadgeText.fontSize = 26;
        endingBadgeText.fontStyle = FontStyles.Bold;
        endingBadgeText.alignment = TextAlignmentOptions.Center;

        GameObject titleObj = new GameObject("EndingTitle");
        titleObj.transform.SetParent(endingPanel.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.74f);
        titleRect.anchorMax = new Vector2(0.95f, 0.84f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        endingTitleText = titleObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) endingTitleText.font = uiFont;
        endingTitleText.fontSize = 36;
        endingTitleText.fontStyle = FontStyles.Bold;
        endingTitleText.alignment = TextAlignmentOptions.Center;
        endingTitleText.color = Color.white;

        GameObject synObj = new GameObject("EndingSynopsis");
        synObj.transform.SetParent(endingPanel.transform, false);
        var synRect = synObj.AddComponent<RectTransform>();
        synRect.anchorMin = new Vector2(0.08f, 0.22f);
        synRect.anchorMax = new Vector2(0.92f, 0.70f);
        synRect.offsetMin = Vector2.zero;
        synRect.offsetMax = Vector2.zero;
        endingSynopsisText = synObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) endingSynopsisText.font = uiFont;
        endingSynopsisText.fontSize = 24;
        endingSynopsisText.enableWordWrapping = true;
        endingSynopsisText.alignment = TextAlignmentOptions.Center;
        endingSynopsisText.color = new Color(0.9f, 0.9f, 0.9f);

        GameObject restartBtnObj = new GameObject("RestartButton");
        restartBtnObj.transform.SetParent(endingPanel.transform, false);
        var rRect = restartBtnObj.AddComponent<RectTransform>();
        rRect.anchorMin = new Vector2(0.28f, 0.06f);
        rRect.anchorMax = new Vector2(0.48f, 0.14f);
        rRect.offsetMin = Vector2.zero;
        rRect.offsetMax = Vector2.zero;
        var rImg = restartBtnObj.AddComponent<Image>();
        rImg.color = new Color(0.2f, 0.35f, 0.22f, 0.95f);
        restartButton = restartBtnObj.AddComponent<Button>();
        restartButton.onClick.AddListener(RestartGame);

        GameObject rTextObj = new GameObject("Text");
        rTextObj.transform.SetParent(restartBtnObj.transform, false);
        var rtRect = rTextObj.AddComponent<RectTransform>();
        rtRect.anchorMin = Vector2.zero;
        rtRect.anchorMax = Vector2.one;
        rtRect.offsetMin = Vector2.zero;
        rtRect.offsetMax = Vector2.zero;
        var rtTmp = rTextObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) rtTmp.font = uiFont;
        rtTmp.text = "Ulangi Investigasi";
        rtTmp.fontSize = 22;
        rtTmp.alignment = TextAlignmentOptions.Center;
        rtTmp.color = Color.white;

        GameObject menuBtnObj = new GameObject("MainMenuButton");
        menuBtnObj.transform.SetParent(endingPanel.transform, false);
        var mRect = menuBtnObj.AddComponent<RectTransform>();
        mRect.anchorMin = new Vector2(0.52f, 0.06f);
        mRect.anchorMax = new Vector2(0.72f, 0.14f);
        mRect.offsetMin = Vector2.zero;
        mRect.offsetMax = Vector2.zero;
        var mImg = menuBtnObj.AddComponent<Image>();
        mImg.color = new Color(0.22f, 0.26f, 0.32f, 0.95f);
        mainMenuButton = menuBtnObj.AddComponent<Button>();
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);

        GameObject mTextObj = new GameObject("Text");
        mTextObj.transform.SetParent(menuBtnObj.transform, false);
        var mtRect = mTextObj.AddComponent<RectTransform>();
        mtRect.anchorMin = Vector2.zero;
        mtRect.anchorMax = Vector2.one;
        mtRect.offsetMin = Vector2.zero;
        mtRect.offsetMax = Vector2.zero;
        var mtTmp = mTextObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) mtTmp.font = uiFont;
        mtTmp.text = "Menu Utama";
        mtTmp.fontSize = 22;
        mtTmp.alignment = TextAlignmentOptions.Center;
        mtTmp.color = Color.white;
    }
}
