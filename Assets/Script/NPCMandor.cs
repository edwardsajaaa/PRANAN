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

    [Header("Patroli Jalan (Anim_Hendra_Walk)")]
    [Tooltip("Aktifkan agar Pak Hendra berjalan patroli bolak-balik di sekitar area tebing sebelum konfrontasi")]
    public bool enablePatrol = true;
    [Tooltip("Opsional: masukkan 2 atau lebih Transform titik patroli. Jika kosong, otomatis bolak-balik dari posisi awal")]
    public Transform[] patrolWaypoints;
    [Tooltip("Jarak jalan otomatis (meter) ke sisi kanan-kiri dari posisi awal jika Patrol Waypoints kosong")]
    public float autoPatrolDistance = 3.0f;
    [Tooltip("Kecepatan jalan Pak Hendra (diselaraskan dengan klip Anim_Hendra_Walk)")]
    public float walkSpeed = 1.35f;
    [Tooltip("Kecepatan berputar tubuh saat belok atau menghadap pemain")]
    public float turnSpeed = 5.5f;
    [Tooltip("Lama berhenti sejenak (pose Idle_Cliff) di setiap ujung patroli sebelum berjalan lagi")]
    public float waypointPauseDuration = 3.2f;
    [Tooltip("Otomatis menempelkan ketinggian Y Pak Hendra ke kontur tanah/Terrain saat berjalan")]
    public bool keepGroundedOnTerrain = true;

    private bool hasTriggeredConfrontation = false;
    private HendraAnimationController animationController;

    private Vector3[] resolvedWaypoints;
    private int currentWaypointIndex = 0;
    private float pauseTimer = 0f;
    private bool isWalkingNow = false;
    private float baseGroundOffsetY = 0f;
    private bool isTurningToPlayer = false;
    private Quaternion confrontationTargetRot;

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

    private void Start()
    {
        // Pastikan HendraAnimationController & Animator UnscaledTime langsung siap sebelum konfrontasi dimulai
        var _ = AnimationController;

        CacheGroundOffset();
        BuildPatrolPath();

        // Mulai dengan jeda singkat di Idle_Cliff lalu mulai berjalan patroli
        pauseTimer = 1.0f;
        SetWalkingState(false);
    }

    private void CacheGroundOffset()
    {
        if (TrySampleGroundHeight(transform.position, out float groundY))
        {
            baseGroundOffsetY = transform.position.y - groundY;
        }
    }

    private void BuildPatrolPath()
    {
        if (patrolWaypoints != null && patrolWaypoints.Length >= 2)
        {
            int validCount = 0;
            for (int i = 0; i < patrolWaypoints.Length; i++)
            {
                if (patrolWaypoints[i] != null) validCount++;
            }

            if (validCount >= 2)
            {
                resolvedWaypoints = new Vector3[validCount];
                int idx = 0;
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    if (patrolWaypoints[i] != null)
                    {
                        resolvedWaypoints[idx++] = patrolWaypoints[i].position;
                    }
                }
                currentWaypointIndex = 1;
                return;
            }
        }

        // Default otomatis: patroli bolak-balik di sekitar posisi awal sepanjang sumbu samping (kanan-kiri)
        Vector3 origin = transform.position;
        Vector3 sideAxis = transform.right;
        sideAxis.y = 0f;
        if (sideAxis.sqrMagnitude < 0.001f) sideAxis = Vector3.right;
        sideAxis.Normalize();

        float dist = Mathf.Max(0.5f, autoPatrolDistance);
        resolvedWaypoints = new Vector3[]
        {
            origin - sideAxis * (dist * 0.5f),
            origin + sideAxis * (dist * 0.5f)
        };
        currentWaypointIndex = 1;
    }

    private void Update()
    {
        if (isTurningToPlayer)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, confrontationTargetRot, Time.unscaledDeltaTime * turnSpeed);
            if (Quaternion.Angle(transform.rotation, confrontationTargetRot) < 0.75f)
            {
                transform.rotation = confrontationTargetRot;
                isTurningToPlayer = false;
            }
        }

        if (hasTriggeredConfrontation) return;

        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Exploration)
        {
            if (isWalkingNow) SetWalkingState(false);
            return;
        }

        if (enablePatrol && resolvedWaypoints != null && resolvedWaypoints.Length >= 2)
        {
            UpdatePatrolMovement();
        }

        if (!triggerConfrontationOnApproach) return;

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

    private void UpdatePatrolMovement()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            if (isWalkingNow) SetWalkingState(false);
            return;
        }

        Vector3 target = resolvedWaypoints[currentWaypointIndex];
        Vector3 toTarget = target - transform.position;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;

        if (dist <= 0.15f)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % resolvedWaypoints.Length;
            pauseTimer = Mathf.Max(0.5f, waypointPauseDuration);
            SetWalkingState(false);
            return;
        }

        SetWalkingState(true);

        Vector3 dir = toTarget / dist;
        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * turnSpeed);

        float step = Mathf.Min(dist, walkSpeed * Time.deltaTime);
        Vector3 nextPos = transform.position + dir * step;

        if (keepGroundedOnTerrain && TrySampleGroundHeight(nextPos, out float groundY))
        {
            nextPos.y = groundY + baseGroundOffsetY;
        }

        transform.position = nextPos;
    }

    private bool TrySampleGroundHeight(Vector3 worldPos, out float groundY)
    {
        foreach (Terrain t in Terrain.activeTerrains)
        {
            if (t == null || t.terrainData == null) continue;
            Vector3 tPos = t.transform.position;
            Vector3 tSize = t.terrainData.size;
            if (worldPos.x >= tPos.x && worldPos.x <= tPos.x + tSize.x &&
                worldPos.z >= tPos.z && worldPos.z <= tPos.z + tSize.z)
            {
                groundY = t.SampleHeight(worldPos) + tPos.y;
                return true;
            }
        }

        groundY = worldPos.y;
        return false;
    }

    private void SetWalkingState(bool walking)
    {
        isWalkingNow = walking;
        HendraAnimationController animCtrl = AnimationController;
        if (animCtrl != null)
        {
            animCtrl.SetWalking(walking);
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
        SetWalkingState(false);
        MarkInspectionCompleted();

        // Putar badan Pak Hendra secara halus menghadap Rangga saat konfrontasi dimulai
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 dirToPlayer = cam.transform.position - transform.position;
            dirToPlayer.y = 0f;
            if (dirToPlayer.sqrMagnitude > 0.001f)
            {
                confrontationTargetRot = Quaternion.LookRotation(dirToPlayer.normalized, Vector3.up);
                isTurningToPlayer = true;
            }
        }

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

        if (enablePatrol)
        {
            Gizmos.color = new Color(0.25f, 0.88f, 1f, 0.85f);
            if (patrolWaypoints != null && patrolWaypoints.Length >= 2)
            {
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    if (patrolWaypoints[i] == null) continue;
                    Gizmos.DrawWireSphere(patrolWaypoints[i].position, 0.22f);
                    Transform next = patrolWaypoints[(i + 1) % patrolWaypoints.Length];
                    if (next != null)
                    {
                        Gizmos.DrawLine(patrolWaypoints[i].position, next.position);
                    }
                }
            }
            else
            {
                Vector3 sideAxis = transform.right;
                sideAxis.y = 0f;
                if (sideAxis.sqrMagnitude < 0.001f) sideAxis = Vector3.right;
                sideAxis.Normalize();
                float half = Mathf.Max(0.5f, autoPatrolDistance) * 0.5f;
                Vector3 pA = transform.position - sideAxis * half;
                Vector3 pB = transform.position + sideAxis * half;
                Gizmos.DrawLine(pA, pB);
                Gizmos.DrawWireSphere(pA, 0.22f);
                Gizmos.DrawWireSphere(pB, 0.22f);
            }
        }
    }
}
