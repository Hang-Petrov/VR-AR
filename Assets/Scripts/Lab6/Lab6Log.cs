using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Журнал мережевих подій: пише в консоль і в файл поруч з проєктом (або з білдом),
/// щоб було видно, що відбувається на другій копії застосунку.
/// </summary>
public static class Lab6Log
{
    static string _path;

    public static void Write(string message)
    {
        Debug.Log("[Lab6] " + message);
        try
        {
            if (_path == null)
            {
                string root = Directory.GetParent(Application.dataPath).FullName;
                _path = Path.Combine(root, "lab6_" + (Application.isEditor ? "editor" : "standalone") + ".log");
            }
            File.AppendAllText(_path, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message + "\n");
        }
        catch (Exception) { }
    }
}

/// <summary>Аргументи командного рядка: -autoconnect, -bot, -desktop, -name Ім'я.</summary>
public static class Lab6Args
{
    static string[] _args;
    static string[] Args => _args ?? (_args = Environment.GetCommandLineArgs());

    public static bool Has(string key)
    {
        foreach (var a in Args) if (string.Equals(a, key, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static string Value(string key)
    {
        for (int i = 0; i < Args.Length - 1; i++)
            if (string.Equals(Args[i], key, StringComparison.OrdinalIgnoreCase)) return Args[i + 1];
        return null;
    }
}
