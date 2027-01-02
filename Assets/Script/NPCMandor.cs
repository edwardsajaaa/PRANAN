using UnityEngine;

public class NPCMandor : InteractableObject
{
    [Header("Konfrontasi Otomatis (Scene 5)")]
    [Tooltip("Jika dicentang, konfrontasi langsung dimulai otomatis saat Rangga mendekati Pak Hendra")]
    public bool triggerConfrontationOnApproach = true;
    [Tooltip("Jarak deteksi pendekatan pemain ke Pak Hendra (dalam meter)")]
    public float confrontationDistance = 5.5f;
    [Tooltip("Titik fokus kamera ke wajah Pak Hendra (opsional; jika kosong otomatis +1.45m di atas posisi)")]
    public Transform cameraLookTarget;
    [Tooltip("Tinggi offset kamera jika Camera Look Target kosong")]
    public float defaultLookHeightOffset = 1.45f;

    private bool hasTriggeredConfrontation = false;
    private HendraAnimationController animationController;

    public HendraAnimationController AnimationController
    {
        get
        {
            if (animationController == null)
            {
                animationController = GetComponent<HendraAnimationController>()
                    ?? GetComponentInChildren<HendraAnimationController>();
                if (animationController == null && (GetComponent<Animator>() != null || GetComponentInChildren<Animator>() != null))
                {
                    animationController = gameObject.AddComponent<HendraAnimationController>();
                }
            }
            return animationController;
        }
    }

    private void Start()
    {
        // Pastikan HendraAnimationController & Animator UnscaledTime langsung siap sebelum konfrontasi dimulai
        var _ = AnimationController;
    }

    private void Reset()
    {
        clueName = "Pak Hendra (Mandor Lapangan)";
        clueDescription = "Mandor lapangan penanggung jawab aktivitas penebangan di area konsesi.";
        category = ClueCategory.Artificial;
        isCollectable = false;
        surfaceProximityTolerance = 3.0f;
        triggerOnApproach = false;
        trigger3DInspection = false;
    }

    private void Update()
    {
        if (!triggerConfrontationOnApproach || hasTriggeredConfrontation) return;
        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Exploration) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 targetPos = GetFocusPoint();
        Vector3 delta = cam.transform.position - targetPos;
        delta.y = 0f;

        if (delta.sqrMagnitude <= confrontationDistance * confrontationDistance)
        {
            BeginConfrontation();
        }
    }

    public Vector3 GetFocusPoint()
    {
        if (cameraLookTarget != null) return cameraLookTarget.position;
        return transform.position + Vector3.up * defaultLookHeightOffset;
    }

    public override void Interact(Transform playerTransform)
    {
        if (hasTriggeredConfrontation) return;
        BeginConfrontation();
    }

    private void BeginConfrontation()
    {
        hasTriggeredConfrontation = true;
        MarkInspectionCompleted();

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.StartConfrontation(this);
        }
        else
        {
            Debug.LogWarning("[NPCMandor] DialogueManager tidak ditemukan di scene!");
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (triggerConfrontationOnApproach)
        {
            Gizmos.color = new Color(1f, 0.45f, 0.2f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, confrontationDistance);
        }
    }
}
