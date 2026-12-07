using System;
using System.IO;
using Fusion.Photon.Realtime;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Підставляє Photon App ID з локального файлу Photon_AppId.txt (він у .gitignore, щоб ключ не потрапив у репозиторій).
/// Виконується автоматично при завантаженні редактора, також доступний через меню Labs > Lab 6.
/// </summary>
[InitializeOnLoad]
public static class Lab6PhotonSetup
{
    const string FileName = "Photon_AppId.txt";

    static Lab6PhotonSetup()
    {
        EditorApplication.delayCall += () => Apply(false);
    }

    [MenuItem("Labs/Lab 6/Apply Photon App ID")]
    static void ApplyFromMenu() => Apply(true);

    static void Apply(bool verbose)
    {
        try
        {
            string path = Path.GetFullPath(FileName);
            if (!File.Exists(path))
            {
                if (verbose) Debug.LogWarning($"[Lab6] Немає файлу {FileName}. Створіть його в корені проєкту з App ID або вставте ID у Tools > Fusion > Fusion Hub.");
                return;
            }
            string id = File.ReadAllText(path).Trim();
            if (!Guid.TryParse(id, out _)) { Debug.LogWarning("[Lab6] Некоректний Photon App ID у " + FileName); return; }

            var settings = PhotonAppSettings.Global;
            if (settings == null) return;
            if (settings.AppSettings.AppIdFusion == id) { if (verbose) Debug.Log("[Lab6] Photon App ID вже встановлено"); return; }

            settings.AppSettings.AppIdFusion = id;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Lab6] Photon App ID встановлено з " + FileName);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Lab6] Не вдалося застосувати Photon App ID: " + e.Message);
        }
    }
}
