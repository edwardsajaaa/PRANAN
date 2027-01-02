using System;
using System.IO;
using UnityEngine;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "JournalUIAssetBank", menuName = "PRANAN/Journal UI Asset Bank")]
public class JournalUIAssetBank : ScriptableObject
{
    [Header("Base Book & Decor (Assets/UI Jurnal)")]
    public Sprite bukuJurnal;
    public Sprite lingkaranPensil;
    public Sprite selotip;
    public Sprite klipKertas;
    public Sprite panahMerah;
    public Sprite pinMerah;
    public Sprite badgeTerhubung;
    public Sprite benangMerahFisik;
    public Sprite benangMerahDokumen;

    [Header("Tab Bukti — Foto Polaroid")]
    public Sprite polaroidClue01;
    public Sprite polaroidPembanding;
    public Sprite polaroidClue02;
    public Sprite polaroidClue03;
    public Sprite polaroidClue04;

    [Header("Tab Bukti — Stempel")]
    public Sprite stempelClue01;
    public Sprite stempelPembanding;
    public Sprite stempelClue02;
    public Sprite stempelClue03;
    public Sprite stempelClue04;

    [Header("Tab Deduksi — Kartu Polaroid 2x2")]
    public Sprite kartuClue01;
    public Sprite kartuClue02;
    public Sprite kartuClue03;
    public Sprite kartuClue04;

    [Header("Tipografi Jurnal")]
    public TMP_FontAsset typewriterFont;
    public TMP_FontAsset handwritingFont;

    public static JournalUIAssetBank LoadRuntimeBank()
    {
        JournalUIAssetBank bank = Resources.Load<JournalUIAssetBank>("JournalUIAssetBank");
#if UNITY_EDITOR
        if (bank == null)
        {
            bank = AssetDatabase.LoadAssetAtPath<JournalUIAssetBank>("Assets/UI Jurnal/Resources/JournalUIAssetBank.asset");
        }
#endif
        return bank;
    }
}

#if UNITY_EDITOR
[InitializeOnLoad]
public static class JournalUIAssetAutoSetup
{
    private const string UiFolder = "Assets/UI Jurnal";
    private const string ResourcesFolder = "Assets/UI Jurnal/Resources";
    private const string BankAssetPath = "Assets/UI Jurnal/Resources/JournalUIAssetBank.asset";

    static JournalUIAssetAutoSetup()
    {
        EditorApplication.delayCall += AutoSetupIfNeeded;
    }

    private static void AutoSetupIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!AssetDatabase.IsValidFolder(UiFolder)) return;

        JournalUIAssetBank existing = AssetDatabase.LoadAssetAtPath<JournalUIAssetBank>(BankAssetPath);
        if (existing == null || existing.bukuJurnal == null || existing.kartuClue01 == null || existing.benangMerahFisik == null)
        {
            SetupJournalUIAssets(false);
        }
    }

    [MenuItem("Tools/PRANAN/Setup Aset UI Jurnal (Figma)")]
    public static void SetupJournalUIAssetsFromMenu()
    {
        SetupJournalUIAssets(true);
    }

    public static void SetupJournalUIAssets(bool showDialog)
    {
        if (!AssetDatabase.IsValidFolder(UiFolder))
        {
            string err = $"[JournalUISetup] Folder '{UiFolder}' tidak ditemukan.";
            Debug.LogError(err);
            if (showDialog) EditorUtility.DisplayDialog("Setup Aset UI Jurnal", err, "OK");
            return;
        }

        // 1. Konfigurasi seluruh PNG di Assets/UI Jurnal sebagai Sprite tajam tanpa kompresi buram
        string fullDir = Path.Combine(Directory.GetCurrentDirectory(), UiFolder);
        string[] pngFiles = Directory.GetFiles(fullDir, "*.png", SearchOption.TopDirectoryOnly);
        int configuredCount = 0;

        for (int i = 0; i < pngFiles.Length; i++)
        {
            string fileName = Path.GetFileName(pngFiles[i]);
            string assetPath = $"{UiFolder}/{fileName}";
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.maxTextureSize < 4096)
            {
                importer.maxTextureSize = 4096;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
                configuredCount++;
            }
        }

        // 2. Pastikan folder Resources di dalam Assets/UI Jurnal ada agar Sprite terbawa otomatis saat Build .exe
        if (!AssetDatabase.IsValidFolder(ResourcesFolder))
        {
            AssetDatabase.CreateFolder(UiFolder, "Resources");
        }

        JournalUIAssetBank bank = AssetDatabase.LoadAssetAtPath<JournalUIAssetBank>(BankAssetPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<JournalUIAssetBank>();
            AssetDatabase.CreateAsset(bank, BankAssetPath);
        }

        bank.bukuJurnal = LoadSprite("Buku_Jurnal.png");
        bank.lingkaranPensil = LoadSprite("Lingkaran_Pensil.png");
        bank.selotip = LoadSprite("Selotip.png");
        bank.klipKertas = LoadSprite("Klip_Kertas.png");
        bank.panahMerah = LoadSprite("Panah_Merah.png");
        bank.pinMerah = LoadSprite("Pin_Merah.png");
        bank.badgeTerhubung = LoadSprite("Badge_Terhubung.png");
        bank.benangMerahFisik = LoadSprite("Benang_Merah_Fisik.png");
        bank.benangMerahDokumen = LoadSprite("Benang_Merah_Dokumen.png");

        bank.polaroidClue01 = LoadSprite("Polaroid_CLUE01.png");
        bank.polaroidPembanding = LoadSprite("Polaroid_Pembanding.png");
        bank.polaroidClue02 = LoadSprite("Polaroid_CLUE02.png");
        bank.polaroidClue03 = LoadSprite("Polaroid_CLUE03.png");
        bank.polaroidClue04 = LoadSprite("Polaroid_CLUE04.png");

        bank.stempelClue01 = LoadSprite("Stempel_CLUE01.png");
        bank.stempelPembanding = LoadSprite("Stempel_Pembanding.png");
        bank.stempelClue02 = LoadSprite("Stempel_CLUE02.png");
        bank.stempelClue03 = LoadSprite("Stempel_CLUE03.png");
        bank.stempelClue04 = LoadSprite("Stempel_CLUE04.png");

        bank.kartuClue01 = LoadSprite("Kartu_CLUE01.png");
        bank.kartuClue02 = LoadSprite("Kartu_CLUE02.png");
        bank.kartuClue03 = LoadSprite("Kartu_CLUE03.png");
        bank.kartuClue04 = LoadSprite("Kartu_CLUE04.png");

        bank.typewriterFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/FragmentMono-Regular SDF.asset");
        bank.handwritingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/FragmentMono-Italic SDF.asset");

        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();

        string msg = $"Setup Aset UI Jurnal selesai! ({pngFiles.Length} PNG di '{UiFolder}', {configuredCount} di-reimport sebagai Sprite, AssetBank siap di '{BankAssetPath}')";
        Debug.Log("[JournalUISetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Setup Aset UI Jurnal", msg, "OK");
        }
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{UiFolder}/{fileName}");
    }
}
#endif
