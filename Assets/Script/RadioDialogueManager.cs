using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum RadioSpeakerState
{
    None,
    Rangga,
    Nadia
}

[System.Serializable]
public class RadioDialogueLine
{
    public string speaker;
    [TextArea(2, 4)]
    public string text;
    public float duration = 4.5f;
    public float postDelay = 0.2f;
    public AudioClip audioClip;
    public bool isMonologue = false;
}

public class RadioDialogueManager : MonoBehaviour
{
    public static RadioDialogueManager Instance { get; private set; }
    public static event Action<RadioSpeakerState> OnRadioStateChanged;
    public RadioSpeakerState CurrentRadioState { get; private set; } = RadioSpeakerState.None;

    [Header("UI References (Manual Setup)")]
    [SerializeField] private Canvas dialogueCanvas;
    [SerializeField] private CanvasGroup subtitleCanvasGroup;
    [SerializeField] private TextMeshProUGUI speakerText;
    [SerializeField] private TextMeshProUGUI bodyText;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip radioStaticSound;

    [Header("Colors & Styling")]
    [SerializeField] private bool useMinimalistStyle = true;
    [SerializeField] private TMP_FontAsset customFont;
    [SerializeField] private TMP_FontAsset monologueFont;
    public TMP_FontAsset CustomFont => customFont;
    public TMP_FontAsset MonologueFont => monologueFont;
    [SerializeField] private Color nadiaColor = new Color(0.35f, 0.85f, 1f, 1f);
    [SerializeField] private Color ranggaColor = new Color(1f, 0.85f, 0.35f, 1f);
    [SerializeField] private Color monologueColor = new Color(0.85f, 0.90f, 0.95f, 0.95f);
    [SerializeField] private float fadeDuration = 0.25f;

    [Header("Scene 1 Auto-Play")]
    [Tooltip("Jika dicentang, dialog Scene 1 langsung dimulai saat game/prolog selesai. Jika ingin lewat trigger portal, matikan opsi ini.")]
    [SerializeField] private bool autoPlayScene1OnExploration = false;
    [SerializeField] private float scene1StartDelay = 1.5f;

    private class QueuedDialogueRequest
    {
        public List<RadioDialogueLine> lines;
        public bool playIntroStatic;
    }

    private Coroutine activeDialogueRoutine;
    private Coroutine activeFadeRoutine;
    private readonly Queue<QueuedDialogueRequest> dialogueQueue = new Queue<QueuedDialogueRequest>();
    private bool hasPlayedScene1 = false;
    private bool hasPlayedClue02Radio = false;
    private bool hasPlayedFogZoneDialogue = false;
    private bool hasPlayedLogbookRadio = false;
    private bool hasPlayedClipboardRadio = false;

    public bool IsDialoguePlaying => activeDialogueRoutine != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (subtitleCanvasGroup != null)
        {
            subtitleCanvasGroup.alpha = 0f;
        }
    }

    private void Start()
    {
        GameStateManager.OnStateChanged += HandleStateChanged;
        PrologueController.OnPrologueFinished += HandlePrologueFinished;

        if (PrologueController.IsPrologueRunning)
        {
            Debug.Log("[RadioDialogue] Prolog sedang aktif. Dialog Radio Scene 1 menunggu prolog selesai...");
            return;
        }

        if (autoPlayScene1OnExploration && !hasPlayedScene1)
        {
            TryTriggerScene1();
        }
    }

    private void OnDestroy()
    {
        GameStateManager.OnStateChanged -= HandleStateChanged;
        PrologueController.OnPrologueFinished -= HandlePrologueFinished;

        if (Instance == this)
        {
            SetRadioState(RadioSpeakerState.None);
        }
    }

    private void HandlePrologueFinished()
    {
        Debug.Log("[RadioDialogue] Prolog selesai! Memulai radio dialogue Scene 1...");
        if (autoPlayScene1OnExploration && !hasPlayedScene1)
        {
            TryTriggerScene1();
        }
    }

    private void HandleStateChanged(GameState newState)
    {
        if (newState == GameState.Dialogue || newState == GameState.Ending || newState == GameState.Journal || newState == GameState.Menu)
        {
            DismissDialogueImmediate();
            return;
        }

        if (autoPlayScene1OnExploration && newState == GameState.Exploration && !hasPlayedScene1 && !PrologueController.IsPrologueRunning)
        {
            TryTriggerScene1();
        }
    }

    private bool IsBlockedByHigherPriorityUI()
    {
        if (PrologueController.IsPrologueRunning) return true;
        if (GameStateManager.Instance == null) return false;
        GameState s = GameStateManager.Instance.CurrentState;
        return s == GameState.Dialogue || s == GameState.Ending || s == GameState.Journal || s == GameState.Menu;
    }

    public void TryTriggerScene1()
    {
        if (IsBlockedByHigherPriorityUI()) return;
        if (!hasPlayedScene1)
        {
            hasPlayedScene1 = true;
            Debug.Log("[RadioDialogue] Memulai timer Scene 1 Gerbang Pos...");
            StartCoroutine(DelayedScene1Start(scene1StartDelay));
        }
    }

    private IEnumerator DelayedScene1Start(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (IsBlockedByHigherPriorityUI()) yield break;
        PlayScene1GerbangPos();
    }

    public void PlayScene1GerbangPos()
    {
        if (IsBlockedByHigherPriorityUI()) return;
        Debug.Log("[RadioDialogue] Memulai sekuens dialog Radio Scene 1...");

        List<RadioDialogueLine> lines = new List<RadioDialogueLine>
        {
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Rangga, masuk. Gimana, udah sampai di pos perbatasan Rano-Tawa?",
                duration = 4.0f,
                audioClip = radioStaticSound
            },
            new RadioDialogueLine
            {
                speaker = "Rangga",
                text = "Udah, Nad. Baru aja lewatin palang pos luar. Sepi banget di sini, pos jaganya kosong. Mana udaranya gerah banget lagi, kabut asap tipis udah mulai turun ke lembah.",
                duration = 6.0f
            },
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Hati-hati, Ga. Dari pantauan satelit STADI 2025 di layar aku, titik hutan yang gundul itu posisinya cuma sekitar 300 meter di atas jalur kamu. Ingat alasan pihak pengelola kemarin: mereka ngotot hutan rusak gara-gara kemarau dan angin puting beliung. Coba kamu cek ke dalam, beneran faktor alam atau ada yang nggak beres.",
                duration = 8.5f,
                audioClip = radioStaticSound
            },
            new RadioDialogueLine
            {
                speaker = "Rangga",
                text = "Siap. Angin ribut nggak mungkin ngebotakin hutan seluas itu dalam dua minggu. Aku jalan masuk sekarang.",
                duration = 4.5f
            }
        };

        EnqueueDialogueSequence(lines, false);
    }

    public void PlayClue02EbonyStumpRadio(bool waitForCurrentMonologue = true)
    {
        if (hasPlayedClue02Radio || IsBlockedByHigherPriorityUI()) return;
        hasPlayedClue02Radio = true;

        Debug.Log("[RadioDialogue] Menjadwalkan dialog radio CLUE-02 Tunggul Eboni...");

        List<RadioDialogueLine> lines = new List<RadioDialogueLine>
        {
            new RadioDialogueLine
            {
                speaker = "Rangga",
                text = "Nad, alasan bencana alam mereka bohong besar. Di depan mata aku sekarang ada puluhan tunggul kayu eboni bekas ditebang pakai gergaji mesin. Gara-gara pohon besarnya ditebang habis, tudung hutannya kebuka dan tanah di bawahnya jadi kering kerontang kepanggang matahari.",
                duration = 9.0f
            },
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Tuh kan, bener dugaan kita! Di laporan STADI 2025 juga dijelasin, hutan tropis kita itu aslinya lembap dan tahan api. Tapi kalau kanopi pohonnya ditebang paksa kayak gitu pas kemarau panjang, lantai hutannya jadi kering dan gampang banget meledak jadi kebakaran hutan! Simpan fotonya ke jurnal, Ga. Cari tahu ke mana kayu-kayu itu diangkut!",
                duration = 10.5f,
                audioClip = radioStaticSound
            }
        };

        EnqueueDialogueSequence(lines, true);
    }

    public void PlayFogZoneDialogue()
    {
        if (hasPlayedFogZoneDialogue || IsBlockedByHigherPriorityUI()) return;
        hasPlayedFogZoneDialogue = true;

        Debug.Log("[RadioDialogue] Menjadwalkan monolog & dialog radio Zona Kabut Tebal...");

        List<RadioDialogueLine> lines = new List<RadioDialogueLine>
        {
            new RadioDialogueLine
            {
                speaker = "Rangga (Batin)",
                text = "Uhuk... Gila, kabut asapnya makin tebal di depan. Mata mulai perih, jarak pandang juga makin pendek. Burung-burung langsung nggak ada suaranya... Hutan di sini beneran mati. Air sungainya udah surut gara-gara kemarau, eh sisanya malah kecampur tumpahan solar dari drum besi bocor itu. Mana mereka buka jalur pakai cara bakar semak kering segala. Kena angin dikit aja, satu bukit ini bisa ludes kebakar!",
                duration = 13.0f,
                postDelay = 0.2f,
                isMonologue = true
            },
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Rangga! Sensor kualitas udara di pos pantau menunjukkan indeks bahaya di area kamu! Asap tebal itu makin meluas karena angin kemarau. Kamu masih bisa napas, kan? Hati-hati, jarak pandang buruk banget itu!",
                duration = 9.5f,
                postDelay = 0.2f,
                audioClip = radioStaticSound
            },
            new RadioDialogueLine
            {
                speaker = "Rangga",
                text = "Uhuk masih, Nad... tapi abu sama baunya menyengat banget. Jelas ini bukan asap biasa, mereka sengaja ngebakar semak buat membuka jalur alat berat secara instan tanpa peduli dampaknya! Ini aku lagi ngikutin bekas jejak ban rantai ekskavator di lumpur sungai kering.",
                duration = 10.5f,
                postDelay = 0.2f
            }
        };

        EnqueueDialogueSequence(lines, false);
    }

    public void PlayExcavatorLogbookRadio(bool waitForCurrentMonologue = true)
    {
        if (hasPlayedLogbookRadio || IsBlockedByHigherPriorityUI()) return;
        hasPlayedLogbookRadio = true;

        Debug.Log("[RadioDialogue] Menjadwalkan dialog radio Buku Log Ekskavator...");

        List<RadioDialogueLine> lines = new List<RadioDialogueLine>
        {
            new RadioDialogueLine
            {
                speaker = "Rangga",
                text = "Nad, ketemu! Ada ekskavator kuning disembunyiin di balik terpal robek di ceruk tebing. Pelat nomornya dicopot, dan dari buku lognya ketahuan mereka ngangkut kayu ratusan kubik tiap tengah malam.",
                duration = 9.0f,
                postDelay = 0.25f
            },
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Gila, terorganisir banget! Di depan kamu sekitar seratus meter ada area kemah pekerja. Bau solar sama asap pembakarannya mengarah ke sana pasti tenda mandornya udah dekat!",
                duration = 8.5f,
                postDelay = 0.2f,
                audioClip = radioStaticSound
            }
        };

        EnqueueDialogueSequence(lines, true);
    }

    public void PlayClipboardDocumentRadio(bool waitForCurrentMonologue = true)
    {
        if (hasPlayedClipboardRadio || IsBlockedByHigherPriorityUI()) return;
        hasPlayedClipboardRadio = true;

        Debug.Log("[RadioDialogue] Menjadwalkan dialog radio Nadia pasca-inspeksi Dokumen Konsesi...");

        List<RadioDialogueLine> lines = new List<RadioDialogueLine>
        {
            new RadioDialogueLine
            {
                speaker = "Nadia (Radio)",
                text = "Rangga! Angin kemarau makin kencang nih, dan aku lihat ada pergerakan mandor lapangan mereka di dekat tebing tempat numpuk kayu di depan kamu. Kalau bukti fisik sama dokumen palsunya udah di tangan, samperin dia sekarang!",
                duration = 9.5f,
                postDelay = 0.2f,
                audioClip = radioStaticSound
            }
        };

        EnqueueDialogueSequence(lines, true);
    }

    public void ShowMonologue(string monologueText, float duration = 5.0f, bool interruptImmediate = true)
    {
        RadioDialogueLine line = new RadioDialogueLine
        {
            speaker = "Rangga (Batin)",
            text = monologueText,
            duration = duration,
            isMonologue = true
        };

        StartDialogueSequence(new List<RadioDialogueLine> { line }, interruptImmediate);
    }

    /// <summary>
    /// Menghentikan dan langsung menghilangkan teks dialog/monolog serta seluruh antrean radio yang sedang aktif di layar.
    /// </summary>
    public void DismissDialogueImmediate()
    {
        dialogueQueue.Clear();
        StopAllCoroutines();
        activeDialogueRoutine = null;
        activeFadeRoutine = null;

        if (subtitleCanvasGroup != null)
        {
            subtitleCanvasGroup.alpha = 0f;
        }

        if (speakerText != null) speakerText.text = "";
        if (bodyText != null) bodyText.text = "";

        SetRadioState(RadioSpeakerState.None);
    }

    public void EnqueueDialogueSequence(List<RadioDialogueLine> lines, bool playIntroStatic = false)
    {
        if (lines == null || lines.Count == 0 || IsBlockedByHigherPriorityUI()) return;

        if (subtitleCanvasGroup == null || speakerText == null || bodyText == null)
        {
            Debug.LogWarning("[RadioDialogueManager] UI References belum di-assign lengkap di Inspector! Pastikan Subtitle Canvas Group, Speaker Text, dan Body Text sudah ditarik.");
            return;
        }

        dialogueQueue.Enqueue(new QueuedDialogueRequest
        {
            lines = lines,
            playIntroStatic = playIntroStatic
        });

        if (activeDialogueRoutine == null)
        {
            activeDialogueRoutine = StartCoroutine(ProcessDialogueQueueRoutine());
        }
    }

    public void StartDialogueSequence(List<RadioDialogueLine> lines, bool interruptImmediate = true)
    {
        if (lines == null || lines.Count == 0 || IsBlockedByHigherPriorityUI()) return;

        if (subtitleCanvasGroup == null || speakerText == null || bodyText == null)
        {
            Debug.LogWarning("[RadioDialogueManager] UI References belum di-assign lengkap di Inspector! Pastikan Subtitle Canvas Group, Speaker Text, dan Body Text sudah ditarik.");
            return;
        }

        if (!interruptImmediate)
        {
            EnqueueDialogueSequence(lines, false);
            return;
        }

        dialogueQueue.Clear();
        if (activeFadeRoutine != null)
        {
            StopCoroutine(activeFadeRoutine);
            activeFadeRoutine = null;
        }
        if (activeDialogueRoutine != null)
        {
            StopCoroutine(activeDialogueRoutine);
            activeDialogueRoutine = null;
        }

        dialogueQueue.Enqueue(new QueuedDialogueRequest
        {
            lines = lines,
            playIntroStatic = false
        });
        activeDialogueRoutine = StartCoroutine(ProcessDialogueQueueRoutine());
    }

    private IEnumerator ProcessDialogueQueueRoutine()
    {
        while (dialogueQueue.Count > 0)
        {
            if (IsBlockedByHigherPriorityUI())
            {
                DismissDialogueImmediate();
                yield break;
            }

            QueuedDialogueRequest request = dialogueQueue.Dequeue();
            if (request == null || request.lines == null || request.lines.Count == 0) continue;

            if (request.playIntroStatic && radioStaticSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(radioStaticSound, 0.7f);
                yield return new WaitForSecondsRealtime(0.35f);
            }

            foreach (var line in request.lines)
            {
                if (line == null) continue;
                if (IsBlockedByHigherPriorityUI())
                {
                    DismissDialogueImmediate();
                    yield break;
                }

                SetRadioState(ResolveSpeakerState(line));

                if (line.audioClip != null && audioSource != null)
                {
                    audioSource.PlayOneShot(line.audioClip, 0.7f);
                }

                UpdateUIContent(line);
                yield return RunFade(0f, 1f);

                yield return new WaitForSecondsRealtime(line.duration);

                yield return RunFade(1f, 0f);

                if (line.postDelay > 0.5f)
                {
                    SetRadioState(RadioSpeakerState.None);
                }

                if (line.postDelay > 0f)
                {
                    yield return new WaitForSecondsRealtime(line.postDelay);
                }
            }

            SetRadioState(RadioSpeakerState.None);

            if (dialogueQueue.Count > 0)
            {
                yield return new WaitForSecondsRealtime(0.45f);
            }
        }

        SetRadioState(RadioSpeakerState.None);
        activeDialogueRoutine = null;
    }

    private IEnumerator RunFade(float fromAlpha, float toAlpha)
    {
        if (activeFadeRoutine != null)
        {
            StopCoroutine(activeFadeRoutine);
            activeFadeRoutine = null;
        }
        activeFadeRoutine = StartCoroutine(FadeSubtitle(fromAlpha, toAlpha));
        yield return activeFadeRoutine;
        activeFadeRoutine = null;
    }

    private RadioSpeakerState ResolveSpeakerState(RadioDialogueLine line)
    {
        if (line == null || line.isMonologue)
            return RadioSpeakerState.None;

        if (!string.IsNullOrEmpty(line.speaker))
        {
            string lower = line.speaker.ToLowerInvariant();
            if (lower.Contains("rangga"))
                return RadioSpeakerState.Rangga;
            if (lower.Contains("nadia"))
                return RadioSpeakerState.Nadia;
        }

        return RadioSpeakerState.Nadia;
    }

    private void SetRadioState(RadioSpeakerState newState)
    {
        if (CurrentRadioState == newState) return;
        CurrentRadioState = newState;
        OnRadioStateChanged?.Invoke(newState);
    }

    private void UpdateUIContent(RadioDialogueLine line)
    {
        if (speakerText != null)
        {
            if (customFont != null) speakerText.font = customFont;

            string speakerName = line.speaker;
            if (!string.IsNullOrEmpty(speakerName))
            {
                // Format ala Pamali: "Salsa:" / "Rangga:"
                if (!speakerName.EndsWith(":"))
                {
                    speakerName += ":";
                }
                speakerText.text = speakerName;
                speakerText.gameObject.SetActive(true);
            }
            else
            {
                speakerText.gameObject.SetActive(false);
            }

            if (useMinimalistStyle)
            {
                speakerText.color = Color.white;
            }
            else
            {
                if (line.isMonologue)
                    speakerText.color = monologueColor;
                else if (line.speaker.ToLower().Contains("nadia"))
                    speakerText.color = nadiaColor;
                else
                    speakerText.color = ranggaColor;
            }
        }

        if (bodyText != null)
        {
            if (line.isMonologue && monologueFont != null)
            {
                bodyText.font = monologueFont;
                bodyText.text = line.text;
            }
            else
            {
                if (customFont != null) bodyText.font = customFont;
                bodyText.text = line.isMonologue ? $"<i>{line.text}</i>" : line.text;
            }

            bodyText.color = (useMinimalistStyle || !line.isMonologue) ? Color.white : monologueColor;
        }

        Debug.Log($"[RadioDialogue] {line.speaker}: {line.text}");
    }

    private IEnumerator FadeSubtitle(float fromAlpha, float toAlpha)
    {
        if (subtitleCanvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            subtitleCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, elapsed / fadeDuration);
            yield return null;
        }
        subtitleCanvasGroup.alpha = toAlpha;
    }
}
