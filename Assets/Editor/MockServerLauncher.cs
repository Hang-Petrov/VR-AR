using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using Debug = UnityEngine.Debug;

/// <summary>
/// Меню Labs > Lab 5: запуск і зупинка локального мок-сервера (Server/mock_server.py) прямо з редактора.
/// Журнал сервера пишеться у Server/data/server.log.
/// </summary>
[InitializeOnLoad]
public static class MockServerLauncher
{
    const string PidKey = "Lab5.MockServerPid";
    const int Port = 8765;

    static MockServerLauncher()
    {
        EditorApplication.quitting += Stop;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    // Сцени з мережевим модулем (Lab5, Lab6) без сервера показують «помилка з'єднання», тож перед Play запускаємо його самі
    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;
        if (UnityEngine.Object.FindFirstObjectByType<NetworkClient>() == null) return;
        if (PortOpen(Port)) return;
        StartServer();
    }

    static bool PortOpen(int port)
    {
        try
        {
            using var c = new System.Net.Sockets.TcpClient();
            var r = c.BeginConnect("127.0.0.1", port, null, null);
            return r.AsyncWaitHandle.WaitOne(300) && c.Connected;
        }
        catch (Exception) { return false; }
    }

    [MenuItem("Labs/Lab 5/Start mock server")]
    public static void StartServer()
    {
        Stop();
        KillByPort(Port);
        string script = Path.GetFullPath("Server/mock_server.py");
        if (!File.Exists(script)) { Debug.LogError("[Lab5] Не знайдено " + script); return; }

        var candidates = new[] { ("python", ""), ("py", "-3 "), ("python3", "") };
        foreach (var (exe, prefix) in candidates)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, $"{prefix}\"{script}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                var p = Process.Start(psi);
                if (p == null) continue;
                SessionState.SetInt(PidKey, p.Id);
                Debug.Log($"[Lab5] Мок-сервер запущено ({exe}, pid {p.Id})");
                return;
            }
            catch (Exception) { /* пробуємо наступну команду */ }
        }
        Debug.LogError("[Lab5] Python не знайдено. Запустіть Server/mock_server.py вручну.");
    }

    [MenuItem("Labs/Lab 5/Stop mock server")]
    public static void Stop()
    {
        int pid = SessionState.GetInt(PidKey, 0);
        if (pid == 0) { KillByPort(Port); return; }
        SessionState.SetInt(PidKey, 0);
        try
        {
            var p = Process.GetProcessById(pid);
            if (!p.HasExited) { p.Kill(); Debug.Log("[Lab5] Мок-сервер зупинено"); }
        }
        catch (Exception) { /* процес уже завершився */ }
    }

    // Якщо Unity перезапускався, PID втрачено, а старий сервер ще тримає порт — знаходимо його через netstat.
    static void KillByPort(int port)
    {
        try
        {
            var psi = new ProcessStartInfo("netstat", "-ano -p tcp")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            using var ns = Process.Start(psi);
            string output = ns.StandardOutput.ReadToEnd();
            ns.WaitForExit();
            foreach (var line in output.Split('\n'))
            {
                var parts = line.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 5 || !parts[3].Equals("LISTENING", StringComparison.OrdinalIgnoreCase)) continue;
                if (!parts[1].EndsWith(":" + port)) continue;
                if (!int.TryParse(parts[4], out int pid) || pid <= 4) continue;
                try
                {
                    var p = Process.GetProcessById(pid);
                    p.Kill();
                    Debug.Log($"[Lab5] Зупинено старий процес на порту {port} (pid {pid})");
                }
                catch (Exception) { }
            }
        }
        catch (Exception) { /* netstat недоступний — ігноруємо */ }
    }
}
