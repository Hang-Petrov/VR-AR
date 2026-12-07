using UnityEngine;

/// <summary>
/// Показує кнопку «Повторити» лише тоді, коли є що повторювати: помилка з'єднання або непорожня черга.
/// reportOnly = true: враховується тільки відправка звіту (екран результату візарда).
/// </summary>
public class RetryButtonToggle : MonoBehaviour
{
    public GameObject button;
    public bool reportOnly;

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
        if (button == null || _client == null) return;
        bool show = _client.ReportStatus == NetStatus.Error
                    || (!reportOnly && (_client.SensorStatus == NetStatus.Error || _client.QueueCount > 0));
        if (button.activeSelf != show) button.SetActive(show);
    }
}
