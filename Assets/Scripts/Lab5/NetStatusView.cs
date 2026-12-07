using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Індикатор мережевого статусу в просторовому UI: кольорова крапка й текст
/// (завантаження — жовтий, успіх — зелений, помилка з'єднання — червоний).
/// Показує або стан датчиків (GET), або стан відправки звіту (POST).
/// </summary>
public class NetStatusView : MonoBehaviour
{
    public enum Channel { Sensors, Report }

    public Channel channel;
    public Image dot;
    public Text label;

    static readonly Color Grey = new Color(0.55f, 0.6f, 0.65f);
    static readonly Color Yellow = new Color(0.95f, 0.8f, 0.2f);
    static readonly Color Green = new Color(0.25f, 0.8f, 0.4f);
    static readonly Color Red = new Color(0.9f, 0.3f, 0.3f);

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
        NetStatus s = channel == Channel.Sensors ? _client.SensorStatus : _client.ReportStatus;
        string msg = channel == Channel.Sensors ? "Датчики: " + _client.SensorMessage : _client.ReportMessage;

        Color c = Grey;
        switch (s)
        {
            case NetStatus.Loading: c = Yellow; break;
            case NetStatus.Success: c = Green; break;
            case NetStatus.Error: c = Red; break;
        }
        if (dot != null) dot.color = c;
        if (label != null)
        {
            label.text = msg;
            label.color = s == NetStatus.Error ? new Color(1f, 0.7f, 0.7f) : Color.white;
        }
    }
}
