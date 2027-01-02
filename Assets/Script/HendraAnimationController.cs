using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
#endif

[RequireComponent(typeof(Animator))]
public class HendraAnimationController : MonoBehaviour
{
    private Animator anim;
    private readonly HashSet<int> availableParams = new HashSet<int>();

    private static readonly int HashIsWalking = Animator.StringToHash("IsWalking");
    private static readonly int HashTurnGreet = Animator.StringToHash("TurnGreet");
    private static readonly int HashListen = Animator.StringToHash("Listen");
    private static readonly int HashLaughPointTimber = Animator.StringToHash("LaughPointTimber");
    private static readonly int HashLaughShake = Animator.StringToHash("LaughShake");
    private static readonly int HashPointTimber = Animator.StringToHash("PointTimber");
    private static readonly int HashTalk = Animator.StringToHash("Talk");
    private static readonly int HashIdle = Animator.StringToHash("Idle");

    private void Awake()
    {
        EnsureAnimatorReady();
    }

    private void EnsureAnimatorReady()
    {
        if (anim == null)
        {
            anim = GetComponent<Animator>();
            if (anim == null)
            {
                anim = GetComponentInChildren<Animator>();
            }
        }

        if (anim == null) return;

        // Pastikan animasi tetap berjalan mulus saat dialog konfrontasi membekukan Time.timeScale = 0
        anim.applyRootMotion = false;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        CacheParameters();
    }

    private void CacheParameters()
    {
        availableParams.Clear();
        if (anim == null || anim.runtimeAnimatorController == null) return;

        AnimatorControllerParameter[] parameters = anim.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            availableParams.Add(parameters[i].nameHash);
        }
    }

    private bool HasParam(int hash)
    {
        EnsureAnimatorReady();
        if (anim == null || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null) return false;
        if (availableParams.Count == 0) CacheParameters();
        return availableParams.Contains(hash);
    }

    private void ClearAllTriggers()
    {
        if (anim == null || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null) return;
        ResetTriggerSafe(HashTurnGreet);
        ResetTriggerSafe(HashListen);
        ResetTriggerSafe(HashLaughPointTimber);
        ResetTriggerSafe(HashLaughShake);
        ResetTriggerSafe(HashPointTimber);
        ResetTriggerSafe(HashTalk);
        ResetTriggerSafe(HashIdle);
    }

    private void ResetTriggerSafe(int hash)
    {
        if (HasParam(hash)) anim.ResetTrigger(hash);
    }

    private void SetTriggerSafe(int hash)
    {
        if (HasParam(hash)) anim.SetTrigger(hash);
    }

    // Jalan / Berhenti (cocok dipakai dengan NavMeshAgent atau perpindahan posisi)
    public void SetWalking(bool walking)
    {
        if (HasParam(HashIsWalking))
        {
            anim.SetBool(HashIsWalking, walking);
        }
    }

    // Dialog 1: "(Nengok sambil masang muka kaget tapi sok ramah) Eh, halo Dek!..."
    public void PlayTurnGreet()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashTurnGreet);
    }

    // Dialog 2 / saat Rangga atau Nadia berbicara
    public void PlayListen()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashListen);
    }

    // Dialog 3: "(Ketawa kecil sambil geleng-geleng kepala, menunjuk tumpukan kayu...)"
    public void PlayLaughAndPointTimber()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashLaughPointTimber);
    }

    // Alternatif terpisah: ketawa + geleng kepala
    public void PlayLaughShakeOnly()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashLaughShake);
    }

    // Alternatif terpisah: menunjuk tumpukan kayu lalu lanjut berbicara
    public void PlayPointTimberOnly()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashPointTimber);
    }

    // Loop berbicara persuasif / panik saat teks dialog panjang
    public void PlayTalk()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashTalk);
    }

    // Kembali ke pose berdiri santai di tebing setelah dialog selesai
    public void PlayIdle()
    {
        ClearAllTriggers();
        SetWalking(false);
        SetTriggerSafe(HashIdle);
    }
}

#if UNITY_EDITOR
[InitializeOnLoad]
public static class HendraAnimationAutoSetup
{
    private const string FbxPath = "Assets/3D Object/Exported_Unity_FBX/CHR_NPC_Foreman_Hendra.fbx";
    private const string ControllerPath = "Assets/Animation/AC_Hendra.controller";

    private static readonly HashSet<string> LoopClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Anim_Hendra_Idle_Cliff",
        "Anim_Hendra_Walk",
        "Anim_Hendra_Listen_Skeptical",
        "Anim_Hendra_Laugh_ShakeHead",
        "Anim_Hendra_Talk_Explain"
    };

    private static readonly HashSet<string> NonLoopClips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Anim_Hendra_Turn_SurprisedFriendly",
        "Anim_Hendra_Point_Timber",
        "Anim_Hendra_Laugh_PointTimber"
    };

    static HendraAnimationAutoSetup()
    {
        EditorApplication.delayCall += AutoConfigureIfIncomplete;
    }

    private static void AutoConfigureIfIncomplete()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        bool needsSetup = existing == null || existing.parameters == null || existing.parameters.Length < 8;

        if (!needsSetup)
        {
            var sm = existing.layers.Length > 0 ? existing.layers[0].stateMachine : null;
            if (sm == null || sm.states.Length < 8)
            {
                needsSetup = true;
            }
        }

        if (needsSetup && AssetDatabase.LoadMainAssetAtPath(FbxPath) != null)
        {
            RunFullSetup(false);
        }
    }

    [MenuItem("Tools/PRANAN/Setup Full Animasi Pak Hendra")]
    public static void RunFullSetupFromMenu()
    {
        RunFullSetup(true);
    }

    public static void RunFullSetup(bool showDialog)
    {
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null)
        {
            string msg = $"[HendraSetup] File FBX tidak ditemukan di: {FbxPath}";
            Debug.LogError(msg);
            if (showDialog) EditorUtility.DisplayDialog("Setup Animasi Pak Hendra", msg, "OK");
            return;
        }

        // 1. Konfigurasi Tab Rig & Animation pada FBX
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;

        ModelImporterClipAnimation[] defaultClips = importer.defaultClipAnimations;
        if (defaultClips != null && defaultClips.Length > 0)
        {
            ModelImporterClipAnimation[] configured = new ModelImporterClipAnimation[defaultClips.Length];
            for (int i = 0; i < defaultClips.Length; i++)
            {
                ModelImporterClipAnimation c = defaultClips[i];
                if (LoopClips.Contains(c.name))
                {
                    c.loopTime = true;
                }
                else if (NonLoopClips.Contains(c.name))
                {
                    c.loopTime = false;
                }
                configured[i] = c;
            }
            importer.clipAnimations = configured;
        }

        importer.SaveAndReimport();

        // 2. Ambil semua AnimationClip & Avatar dari FBX yang sudah direimport
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
        Dictionary<string, AnimationClip> clipsByName = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        Avatar hendraAvatar = null;

        for (int i = 0; i < subAssets.Length; i++)
        {
            UnityEngine.Object obj = subAssets[i];
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
            {
                clipsByName[clip.name] = clip;
            }
            else if (obj is Avatar av)
            {
                hendraAvatar = av;
            }
        }

        // 3. Buat / perbarui AC_Hendra.controller (mempertahankan GUID lama agar referensi scene tetap terhubung)
        if (!AssetDatabase.IsValidFolder("Assets/Animation"))
        {
            AssetDatabase.CreateFolder("Assets", "Animation");
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        // Reset parameter lama
        for (int i = controller.parameters.Length - 1; i >= 0; i--)
        {
            controller.RemoveParameter(i);
        }

        controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("TurnGreet", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Listen", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("LaughPointTimber", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("LaughShake", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("PointTimber", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Talk", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Idle", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        // Bersihkan state & transisi lama di Base Layer
        AnimatorStateTransition[] oldAny = sm.anyStateTransitions;
        for (int i = oldAny.Length - 1; i >= 0; i--)
        {
            sm.RemoveAnyStateTransition(oldAny[i]);
        }

        ChildAnimatorState[] oldStates = sm.states;
        for (int i = oldStates.Length - 1; i >= 0; i--)
        {
            sm.RemoveState(oldStates[i].state);
        }

        // Tambahkan 8 State dengan layout rapi
        AnimatorState stIdle = AddState(sm, "Anim_Hendra_Idle_Cliff", clipsByName, new Vector3(300, 120, 0));
        AnimatorState stWalk = AddState(sm, "Anim_Hendra_Walk", clipsByName, new Vector3(580, 120, 0));
        AnimatorState stTurnGreet = AddState(sm, "Anim_Hendra_Turn_SurprisedFriendly", clipsByName, new Vector3(300, -140, 0));
        AnimatorState stListen = AddState(sm, "Anim_Hendra_Listen_Skeptical", clipsByName, new Vector3(600, -140, 0));
        AnimatorState stLaughPoint = AddState(sm, "Anim_Hendra_Laugh_PointTimber", clipsByName, new Vector3(300, -40, 0));
        AnimatorState stLaughShake = AddState(sm, "Anim_Hendra_Laugh_ShakeHead", clipsByName, new Vector3(300, 220, 0));
        AnimatorState stPointTimber = AddState(sm, "Anim_Hendra_Point_Timber", clipsByName, new Vector3(300, 30, 0));
        AnimatorState stTalk = AddState(sm, "Anim_Hendra_Talk_Explain", clipsByName, new Vector3(600, -10, 0));

        sm.defaultState = stIdle;

        // Transisi Locomotion: Idle <-> Walk
        AnimatorStateTransition idleToWalk = stIdle.AddTransition(stWalk);
        idleToWalk.hasExitTime = false;
        idleToWalk.duration = 0.15f;
        idleToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsWalking");

        AnimatorStateTransition walkToIdle = stWalk.AddTransition(stIdle);
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.15f;
        walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWalking");

        // Transisi Gestur Dialog dari Any State (CanTransitionToSelf = false, Duration = 0.2)
        AddAnyStateTrigger(sm, stTurnGreet, "TurnGreet");
        AddAnyStateTrigger(sm, stListen, "Listen");
        AddAnyStateTrigger(sm, stLaughPoint, "LaughPointTimber");
        AddAnyStateTrigger(sm, stLaughShake, "LaughShake");
        AddAnyStateTrigger(sm, stPointTimber, "PointTimber");
        AddAnyStateTrigger(sm, stTalk, "Talk");
        AddAnyStateTrigger(sm, stIdle, "Idle");

        // Lanjut otomatis setelah klip one-shot selesai (Exit Time = 0.95)
        AddExitFollowThrough(stTurnGreet, stListen);
        AddExitFollowThrough(stLaughPoint, stTalk);
        AddExitFollowThrough(stPointTimber, stTalk);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        // 4. Konfigurasi komponen Animator & HendraAnimationController pada NPC di scene yang sedang terbuka
        int updatedSceneNpcs = ConfigureSceneMandorObjects(controller, hendraAvatar);

        string summary =
            $"Setup Full Animasi Pak Hendra selesai!\n" +
            $"- Klip FBX terdeteksi: {clipsByName.Count}/8\n" +
            $"- Controller: {ControllerPath} (8 Parameter, 8 State, Any State + Follow-through)\n" +
            $"- Objek Pak Hendra di scene dikonfigurasi: {updatedSceneNpcs}";

        Debug.Log("[HendraSetup] " + summary.Replace("\n", " | "));
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Setup Full Animasi Pak Hendra", summary, "OK");
        }
    }

    private static AnimatorState AddState(AnimatorStateMachine sm, string clipName, Dictionary<string, AnimationClip> clips, Vector3 pos)
    {
        AnimatorState state = sm.AddState(clipName, pos);
        if (clips.TryGetValue(clipName, out AnimationClip clip))
        {
            state.motion = clip;
        }
        else
        {
            Debug.LogWarning($"[HendraSetup] Klip animasi '{clipName}' belum ditemukan di {FbxPath}.");
        }
        return state;
    }

    private static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState target, string triggerParam)
    {
        AnimatorStateTransition t = sm.AddAnyStateTransition(target);
        t.canTransitionToSelf = false;
        t.hasExitTime = false;
        t.duration = 0.2f;
        t.AddCondition(AnimatorConditionMode.If, 0f, triggerParam);
    }

    private static void AddExitFollowThrough(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = 0.95f;
        t.duration = 0.2f;
    }

    private static int ConfigureSceneMandorObjects(AnimatorController controller, Avatar avatar)
    {
        int count = 0;
        HashSet<GameObject> processed = new HashSet<GameObject>();

        NPCMandor[] mandors = UnityEngine.Object.FindObjectsOfType<NPCMandor>(true);
        for (int i = 0; i < mandors.Length; i++)
        {
            if (mandors[i] == null) continue;
            ConfigureSingleNpc(mandors[i].gameObject, controller, avatar);
            processed.Add(mandors[i].gameObject);
            count++;
        }

        // Juga periksa jika ada GameObject CHR_NPC_Foreman_Hendra tanpa komponen NPCMandor
        Animator[] allAnimators = UnityEngine.Object.FindObjectsOfType<Animator>(true);
        for (int i = 0; i < allAnimators.Length; i++)
        {
            GameObject go = allAnimators[i].gameObject;
            if (processed.Contains(go)) continue;
            if (go.name.IndexOf("Hendra", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ConfigureSingleNpc(go, controller, avatar);
                processed.Add(go);
                count++;
            }
        }

        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        return count;
    }

    private static void ConfigureSingleNpc(GameObject go, AnimatorController controller, Avatar avatar)
    {
        Animator anim = go.GetComponent<Animator>();
        if (anim == null) anim = go.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = go.AddComponent<Animator>();

        anim.runtimeAnimatorController = controller;
        if (avatar != null) anim.avatar = avatar;
        anim.applyRootMotion = false;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (go.GetComponent<HendraAnimationController>() == null)
        {
            go.AddComponent<HendraAnimationController>();
        }

        EditorUtility.SetDirty(go);
        EditorUtility.SetDirty(anim);
    }
}
#endif
