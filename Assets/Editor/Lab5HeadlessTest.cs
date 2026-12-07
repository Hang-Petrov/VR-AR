using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Тест мережі без шолома: у Play-режимі Labs > Lab 5 надсилає тестовий звіт/подію на сервер
/// напряму з редактора. Результат видно в панелі стенда (статус мережі) і в Server/data/*.jsonl.
/// </summary>
public static class Lab5HeadlessTest
{
    [MenuItem("Labs/Lab 5/Send test report (Play mode)")]
    static void SendTestReport()
    {
        var client = UnityEngine.Object.FindFirstObjectByType<NetworkClient>();
        if (client == null) { Debug.LogWarning("[Lab5] Запустіть Play у сцені Lab5_VR."); return; }
        client.PostReport(new WizardReport
        {
            sessionId = client.SessionId,
            durationSeconds = 42.5f,
            score = 3,
            total = 4,
            errors = 1,
            passed = true,
            finishedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        });
        client.PostEvent("editor_test", "", "тестова подія з редактора");
        Debug.Log("[Lab5] Тестовий звіт додано в чергу відправки");
    }

    [MenuItem("Labs/Lab 5/Send test report (Play mode)", true)]
    static bool Validate() => Application.isPlaying;
}
