using System;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public enum NetStatus { Idle, Loading, Success, Error }

/// <summary>Показання датчиків стенду, які повертає сервер (GET /api/sensors).</summary>
[Serializable]
public class SensorSnapshot
{
    public string stand;
    public float cpuTemp;
    public int fanRpm;
    public float psuVoltage;
    public int ramUsage;
    public string status;
    public string timestamp;
    public string state;    // running / powered_off / not_assembled
    public string message;  // короткий опис стану ПК
}

/// <summary>Подія телеметрії (POST /api/telemetry).</summary>
[Serializable]
public class TelemetryEvent
{
    public string sessionId;
    public string type;
    public string part;
    public string details;
    public string time;
}

/// <summary>
/// Мережевий модуль на UnityWebRequest.
/// GET /api/sensors — періодично оновлює показання датчиків.
/// POST /api/report — звіт про проходження візарда. POST /api/telemetry — події зі сцени.
/// Усі POST-запити йдуть через чергу: якщо сервер недоступний, пакети лишаються в черзі
/// й надсилаються повторно із затримкою, що зростає, або одразу за кнопкою «Повторити».
/// </summary>
public class NetworkClient : MonoBehaviour
{
    class Outgoing
    {
        public string path;
        public string json;
        public bool isReport;
        public int attempts;
    }

    [SerializeField] string baseUrl = "http://127.0.0.1:8765";
    [SerializeField] string standId = "1";
    [SerializeField] float pollInterval = 2f;
    [SerializeField] AssemblyStation station;  // стан ПК передається серверу як параметри GET
    [SerializeField] int timeoutSeconds = 4;
    [SerializeField] float maxBackoff = 15f;

    public string SessionId { get; private set; }
    public SensorSnapshot LastSensors { get; private set; }
    public NetStatus SensorStatus { get; private set; } = NetStatus.Idle;
    public string SensorMessage { get; private set; } = "Очікування";
    public NetStatus ReportStatus { get; private set; } = NetStatus.Idle;
    public string ReportMessage { get; private set; } = "Звіт ще не надсилався";
    public int QueueCount => _queue.Count;
    public string BaseUrl => baseUrl;

    /// <summary>Спрацьовує при будь-якій зміні статусів, даних або черги.</summary>
    public event Action Changed;

    readonly Queue<Outgoing> _queue = new Queue<Outgoing>();
    int _retryToken;

    void Awake()
    {
        SessionId = Guid.NewGuid().ToString("N").Substring(0, 8);
    }

    void OnEnable()
    {
        StartCoroutine(PollSensors());
        StartCoroutine(Pump());
    }

    // ================= Публічний API =================

    public void PostReport(WizardReport report)
    {
        report.sessionId = SessionId;
        _queue.Enqueue(new Outgoing { path = "/api/report", json = JsonUtility.ToJson(report), isReport = true });
        ReportStatus = NetStatus.Loading;
        ReportMessage = "Звіт формується до відправки…";
        Changed?.Invoke();
    }

    public void PostEvent(string type, string part, string details)
    {
        var e = new TelemetryEvent
        {
            sessionId = SessionId,
            type = type,
            part = part ?? "",
            details = details ?? "",
            time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
        _queue.Enqueue(new Outgoing { path = "/api/telemetry", json = JsonUtility.ToJson(e) });
        Changed?.Invoke();
    }

    /// <summary>Кнопка «Повторити»: негайно оновити датчики й повторити відправку черги.</summary>
    public void RetryNow()
    {
        _retryToken++;
    }

    // ================= GET: датчики =================

    IEnumerator PollSensors()
    {
        while (true)
        {
            int token = _retryToken;
            yield return FetchSensors();
            yield return WaitOrRetry(pollInterval, token);
        }
    }

    string SensorsUrl()
    {
        string url = $"{baseUrl}/api/sensors?stand={standId}";
        if (station != null)
        {
            string fan = station.FanSpeed.ToString("0.00", CultureInfo.InvariantCulture);
            url += $"&installed={station.FilledCount}&total={station.SlotCount}&power={(station.PowerOn ? 1 : 0)}&fan={fan}";
        }
        return url;
    }

    IEnumerator FetchSensors()
    {
        // «Завантаження» показуємо лише поки даних ще немає або після помилки, щоб індикатор не мигав
        if (SensorStatus != NetStatus.Success)
        {
            SensorStatus = NetStatus.Loading;
            SensorMessage = "Завантаження…";
            Changed?.Invoke();
        }

        using (var req = UnityWebRequest.Get(SensorsUrl()))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                SensorSnapshot data = null;
                try { data = JsonUtility.FromJson<SensorSnapshot>(req.downloadHandler.text); }
                catch (Exception) { /* нижче оброблено як помилка */ }

                if (data != null && !string.IsNullOrEmpty(data.stand))
                {
                    LastSensors = data;
                    SensorStatus = NetStatus.Success;
                    SensorMessage = "Онлайн";
                }
                else
                {
                    SensorStatus = NetStatus.Error;
                    SensorMessage = "Некоректна відповідь сервера";
                }
            }
            else
            {
                SensorStatus = NetStatus.Error;
                SensorMessage = req.result == UnityWebRequest.Result.ProtocolError
                    ? $"Помилка сервера ({req.responseCode})"
                    : "Помилка з'єднання";
            }
        }
        Changed?.Invoke();
    }

    // ================= POST: черга з повторами =================

    IEnumerator Pump()
    {
        while (true)
        {
            if (_queue.Count == 0) { yield return null; continue; }

            var item = _queue.Peek();
            if (item.isReport)
            {
                ReportStatus = NetStatus.Loading;
                ReportMessage = item.attempts == 0 ? "Відправлення звіту…" : $"Повторна відправка звіту (спроба {item.attempts + 1})…";
                Changed?.Invoke();
            }

            bool ok = false;
            string reportInfo = "";
            using (var req = new UnityWebRequest(baseUrl + item.path, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(item.json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = timeoutSeconds;
                yield return req.SendWebRequest();
                ok = req.result == UnityWebRequest.Result.Success;
                if (ok && item.isReport) reportInfo = req.downloadHandler.text;
            }

            if (ok)
            {
                _queue.Dequeue();
                if (item.isReport)
                {
                    ReportStatus = NetStatus.Success;
                    ReportMessage = "Звіт відправлено на сервер";
                    int idx = reportInfo.IndexOf("reportId", StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        string digits = "";
                        for (int i = idx + 8; i < reportInfo.Length; i++)
                        {
                            if (char.IsDigit(reportInfo[i])) digits += reportInfo[i];
                            else if (digits.Length > 0) break;
                        }
                        if (digits.Length > 0) ReportMessage = $"Звіт відправлено на сервер (№{digits})";
                    }
                }
                Changed?.Invoke();
            }
            else
            {
                item.attempts++;
                float wait = Mathf.Min(Mathf.Pow(2f, item.attempts), maxBackoff);
                ReportStatus = QueueHasReport() ? NetStatus.Error : ReportStatus;
                if (QueueHasReport())
                    ReportMessage = $"Помилка з'єднання. Повтор через {Mathf.CeilToInt(wait)} с (у черзі: {_queue.Count})";
                Changed?.Invoke();
                yield return WaitOrRetry(wait, _retryToken);
            }
        }
    }

    bool QueueHasReport()
    {
        foreach (var o in _queue) if (o.isReport) return true;
        return false;
    }

    // Чекаємо вказаний час або доки не натиснуто «Повторити»
    IEnumerator WaitOrRetry(float seconds, int token)
    {
        float t = 0f;
        while (t < seconds && token == _retryToken)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }
}
