using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Лаб. 6: підключення до Photon Fusion (режим Shared). Спочатку заходимо в лобі й бачимо список кімнат,
/// потім входимо в кімнату "PCBuilder" (якщо її ще немає, вона створюється). Для кожного гравця спавниться
/// його мережевий аватар.
/// </summary>
public class NetworkLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    public static NetworkLauncher Instance { get; private set; }

    public string roomName = "PCBuilder";
    public int maxPlayers = 8;
    public NetworkObject avatarPrefab;
    [Tooltip("Підключатися одразу після старту сцени (також вмикається ключем -autoconnect).")]
    public bool autoConnect = true;

    [Header("UI")]
    public Text statusText;
    public Text playersText;
    public Text roomsText;
    public Text nameText;
    public Image dot;
    public Button connectButton;
    public Button disconnectButton;

    static readonly Color Grey = new Color(0.55f, 0.6f, 0.65f);
    static readonly Color Yellow = new Color(0.95f, 0.8f, 0.2f);
    static readonly Color Green = new Color(0.25f, 0.8f, 0.4f);
    static readonly Color Red = new Color(0.9f, 0.3f, 0.3f);

    NetworkRunner _runner;
    NetworkObject _myAvatar;
    List<SessionInfo> _rooms = new List<SessionInfo>();
    bool _busy;
    static bool s_manual; // після ручного відключення сцена перезавантажується без автопідключення
    string _status = "Не підключено";
    Color _statusColor = Grey;

    public string PlayerName { get; private set; }
    public NetworkRunner Runner => _runner;
    public bool IsConnected => _runner != null && _runner.IsRunning && _runner.SessionInfo != null && _runner.SessionInfo.IsValid;

    void Awake()
    {
        Instance = this;
        PlayerName = Lab6Args.Value("-name");
        if (string.IsNullOrEmpty(PlayerName))
            PlayerName = (Lab6Args.Has("-bot") ? "Бот-" : "Гравець-") + UnityEngine.Random.Range(10, 100);
        if (PlayerName.Length > 15) PlayerName = PlayerName.Substring(0, 15);
    }

    void Start()
    {
        if (connectButton != null) connectButton.onClick.AddListener(Connect);
        if (disconnectButton != null) disconnectButton.onClick.AddListener(Disconnect);
        SetStatus("Не підключено", Grey);
        if ((autoConnect || Lab6Args.Has("-autoconnect")) && !s_manual) Connect();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F5)) Connect();
        if (Input.GetKeyDown(KeyCode.F6)) Disconnect();
        RefreshUi();
    }

    public async void Connect()
    {
        if (_busy || (_runner != null && _runner.IsRunning)) return;
        _busy = true;
        try
        {
            SetStatus("Підключення до Photon…", Yellow);
            Lab6Log.Write($"Старт підключення, ім'я «{PlayerName}», кімната «{roomName}»");

            CreateRunner();
            var lobby = await _runner.JoinSessionLobby(SessionLobby.Shared);
            if (!lobby.Ok)
            {
                Fail("Лобі недоступне: " + lobby.ShutdownReason);
                return;
            }
            Lab6Log.Write("Лобі: підключено, чекаємо список кімнат");
            SetStatus("У лобі, вхід у кімнату…", Yellow);

            var info = new NetworkSceneInfo();
            info.AddSceneRef(SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex), LoadSceneMode.Additive);
            var result = await _runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = roomName,
                PlayerCount = maxPlayers,
                Scene = info,
                SceneManager = _runner.GetComponent<NetworkSceneManagerDefault>(),
            });
            if (!result.Ok)
            {
                Fail("Не вдалося увійти в кімнату: " + result.ShutdownReason);
                return;
            }
            Lab6Log.Write($"У кімнаті «{_runner.SessionInfo.Name}», регіон {_runner.SessionInfo.Region}, локальний гравець {_runner.LocalPlayer}");
            SetStatus("У кімнаті «" + roomName + "»", Green);
        }
        catch (Exception e)
        {
            Fail("Помилка: " + e.Message);
            Debug.LogException(e);
        }
        finally { _busy = false; }
    }

    public async void Disconnect()
    {
        if (_runner == null || _busy) return;
        _busy = true;
        try
        {
            Lab6Log.Write("Відключення");
            await _runner.Shutdown();
        }
        finally
        {
            _busy = false;
            s_manual = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void CreateRunner()
    {
        CleanupRunner();
        var go = new GameObject("NetworkRunner");
        go.transform.SetParent(transform, false);
        _runner = go.AddComponent<NetworkRunner>();
        _runner.ProvideInput = false;
        go.AddComponent<NetworkSceneManagerDefault>();
        go.AddComponent<NetworkObjectProviderDefault>();
        _runner.AddCallbacks(this);
    }

    void CleanupRunner()
    {
        if (_runner != null) Destroy(_runner.gameObject);
        _runner = null;
        _myAvatar = null;
        NetworkedPart.ClearAll();
    }

    void Fail(string message)
    {
        Lab6Log.Write(message);
        SetStatus(message, Red);
        if (_runner != null) _runner.Shutdown();
    }

    void SetStatus(string text, Color color)
    {
        _status = text;
        _statusColor = color;
        RefreshUi();
    }

    void RefreshUi()
    {
        bool running = _runner != null && _runner.IsRunning;
        if (statusText != null) statusText.text = _status;
        if (dot != null) dot.color = _statusColor;
        if (nameText != null) nameText.text = "Ви: " + PlayerName;
        if (playersText != null)
        {
            int n = 0;
            if (running) foreach (var _ in _runner.ActivePlayers) n++;
            playersText.text = running ? "Гравців у кімнаті: " + n : "Гравців у кімнаті: —";
        }
        if (roomsText != null)
        {
            if (_rooms.Count == 0) roomsText.text = "Кімнати в лобі: порожньо";
            else
            {
                var sb = new System.Text.StringBuilder("Кімнати в лобі:");
                foreach (var r in _rooms) sb.Append("\n  ").Append(r.Name).Append("  (").Append(r.PlayerCount).Append('/').Append(r.MaxPlayers).Append(')');
                roomsText.text = sb.ToString();
            }
        }
        if (connectButton != null) connectButton.interactable = !_busy && !running;
        if (disconnectButton != null) disconnectButton.interactable = running;
    }

    // ---------- INetworkRunnerCallbacks ----------

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Lab6Log.Write("Гравець приєднався: " + player + (player == runner.LocalPlayer ? " (це ми)" : ""));
        if (player == runner.LocalPlayer && avatarPrefab != null)
        {
            string myName = PlayerName;
            _myAvatar = runner.Spawn(avatarPrefab, Vector3.zero, Quaternion.identity, player,
                (r, obj) => obj.GetComponent<NetworkAvatar>().PlayerName = myName);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Lab6Log.Write("Гравець вийшов: " + player);
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        _rooms = new List<SessionInfo>(sessionList);
        string names = "";
        foreach (var s in sessionList) names += s.Name + "(" + s.PlayerCount + ") ";
        Lab6Log.Write("Список кімнат оновлено: " + (sessionList.Count == 0 ? "порожньо" : names));
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason reason)
    {
        Lab6Log.Write("Runner зупинено: " + reason);
        if (runner == _runner && !_busy) SetStatus("Відключено (" + reason + ")", reason == ShutdownReason.Ok ? Grey : Red);
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Lab6Log.Write("Втрачено з'єднання: " + reason);
        SetStatus("З'єднання втрачено", Red);
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Lab6Log.Write("Не вдалось підключитись: " + reason);
        SetStatus("Помилка підключення: " + reason, Red);
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
}
