using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Простий екранний HUD (IMGUI): підказки з керування, лічильник деталей у зоні, журнал подій
/// та кнопки для перевірки фізики мишею (кинути деталь, скинути деталь у зону збірки).
/// </summary>
public class Lab1Hud : MonoBehaviour
{
    public static Lab1Hud Instance { get; private set; }

    public AssemblyZone zone;

    readonly Queue<string> _log = new Queue<string>();
    GUIStyle _style;
    PlayerController _player;
    const int MaxLines = 7;

    void Awake() { Instance = this; }
    void Start() { _player = FindFirstObjectByType<PlayerController>(); }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Log(string message)
    {
        if (Instance == null) return;
        Instance._log.Enqueue(message);
        while (Instance._log.Count > MaxLines) Instance._log.Dequeue();
    }

    void OnGUI()
    {
        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            _style.normal.textColor = Color.white;
        }

        GUI.Box(new Rect(10, 10, 760, 150), GUIContent.none);
        GUI.Label(new Rect(20, 14, 740, 24), "<b>Лабораторна 1: тренажер складання ПК</b>", _style);
        GUI.Label(new Rect(20, 38, 740, 24), "WASD/стрілки - рух, Shift - біг, Space - стрибок, Q/E - поворот", _style);
        GUI.Label(new Rect(20, 60, 740, 24), "ПКМ - захопити мишу (Esc - відпустити), F - кинути деталь, R - рестарт", _style);
        int inZone = zone != null ? zone.Count : 0;
        string mouse = _player != null && _player.CursorLocked ? "захоплена (огляд мишею)" : "вільна (ПКМ - захопити)";
        GUI.Label(new Rect(20, 88, 740, 24), $"Деталей у зоні збірки: <b>{inZone}</b>    |    Миша: {mouse}", _style);

        if (GUI.Button(new Rect(20, 118, 240, 28), "Кинути деталь (F)") && _player != null)
            _player.ThrowPart();
        if (GUI.Button(new Rect(270, 118, 300, 28), "Скинути деталь у зону збірки") && zone != null && _player != null)
            _player.DropPartAt(zone.transform.position + Vector3.up * 0.8f);

        float h = 8 + _log.Count * 22;
        GUI.Box(new Rect(10, Screen.height - h - 10, 760, h), GUIContent.none);
        int i = 0;
        foreach (string line in _log)
            GUI.Label(new Rect(20, Screen.height - h - 6 + i++ * 22, 740, 24), line, _style);
    }
}
