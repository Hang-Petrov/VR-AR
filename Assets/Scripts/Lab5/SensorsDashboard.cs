using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Дашборд датчиків стенду: виводить дані, які модуль NetworkClient отримав із сервера (GET).
/// Використовується і на планшеті, і на панелі над верстаком.
/// </summary>
public class SensorsDashboard : MonoBehaviour
{
    public Text standText;
    public Text cpuText;
    public Text fanText;
    public Text voltText;
    public Text ramText;
    public Text updatedText;
    public Text queueText;

    static readonly Color Normal = Color.white;
    static readonly Color Warn = new Color(1f, 0.75f, 0.25f);
    static readonly Color Stale = new Color(0.6f, 0.65f, 0.7f);

    NetworkClient _client;
    bool _bound;

    void OnEnable() { Bind(); }
    void Start() { Bind(); }

    void OnDisable()
    {
        if (_client != null && _bound) _client.Changed -= Refresh;
        _bound = false;
    }

    void Bind()
    {
        if (_client == null) _client = FindFirstObjectByType<NetworkClient>();
        if (_client == null || _bound) return;
        _client.Changed += Refresh;
        _bound = true;
        Refresh();
    }

    void Refresh()
    {
        if (_client == null) return;
        var d = _client.LastSensors;
        bool stale = _client.SensorStatus == NetStatus.Error;

        bool running = d != null && d.state == "running";

        if (d == null)
        {
            standText.text = "Стенд: немає даних";
            cpuText.text = fanText.text = voltText.text = ramText.text = "—";
            updatedText.text = "Очікуємо відповідь сервера";
        }
        else
        {
            standText.text = running || string.IsNullOrEmpty(d.message) ? d.stand : d.stand + ": " + d.message;
            if (running)
            {
                cpuText.text = $"{d.cpuTemp:0.0} °C";
                fanText.text = $"{d.fanRpm} об/хв";
                voltText.text = $"{d.psuVoltage:0.00} В";
                ramText.text = $"{d.ramUsage} %";
            }
            else cpuText.text = fanText.text = voltText.text = ramText.text = "—";
            updatedText.text = (stale ? "Дані застаріли. Оновлено: " : "Оновлено: ") + d.timestamp;

            Color baseColor = stale || !running ? Stale : Normal;
            cpuText.color = stale || !running ? Stale : (d.status == "WARN" ? Warn : Normal);
            fanText.color = voltText.color = ramText.color = baseColor;
        }

        queueText.text = "У черзі: " + _client.QueueCount;
    }
}
