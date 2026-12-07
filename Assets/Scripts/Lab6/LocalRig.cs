using System.Collections;
using UnityEngine;

/// <summary>
/// Джерело поз для аватара: у VR це якорі OVRCameraRig (голова й руки), а без шолома (друга копія
/// на ПК) створюється простий десктопний риг: WASD + миша, ЛКМ піднімає й кладе деталь.
/// Ключ -bot додає автоматичний режим: «гравець» сам ходить і переносить деталі,
/// щоб синхронізацію можна було перевірити без людини за другою копією.
/// </summary>
public class LocalRig : MonoBehaviour
{
    public static LocalRig Instance { get; private set; }

    [Header("VR-риг (OVRCameraRig)")]
    public GameObject vrRig;
    [Tooltip("Десктопний режим примусово (за замовчуванням вмикається, якщо шолома немає).")]
    public bool forceDesktop;

    Transform _head, _left, _right;
    OVRCameraRig _ovr;

    public Transform Head => _head != null ? _head : (_head = Anchor(r => r.centerEyeAnchor));
    public Transform Left => _left != null ? _left : (_left = Anchor(r => r.leftHandAnchor));
    public Transform Right => _right != null ? _right : (_right = Anchor(r => r.rightHandAnchor));
    public bool IsDesktop { get; private set; }

    // Якорі OVRCameraRig створюються самим ригом, тому беремо їх із запасом у часі
    Transform Anchor(System.Func<OVRCameraRig, Transform> pick)
    {
        if (IsDesktop) return null;
        if (_ovr == null && vrRig != null) _ovr = vrRig.GetComponentInChildren<OVRCameraRig>(true);
        return _ovr != null ? pick(_ovr) : null;
    }

    Transform _desktopRoot;
    Transform _camTransform;
    float _yaw;
    float _pitch;
    NetworkedPart _held;
    bool _bot;

    void Awake()
    {
        Instance = this;
        _bot = Lab6Args.Has("-bot");
        bool noHmd = !Application.isEditor && !OVRManager.isHmdPresent;
        IsDesktop = forceDesktop || _bot || Lab6Args.Has("-desktop") || noHmd;

        if (IsDesktop) BuildDesktopRig();
        Lab6Log.Write(IsDesktop ? "Режим без шолома (десктопний риг)" + (_bot ? ", авторух (-bot)" : "") : "VR-режим (OVRCameraRig)");
    }

    void Start()
    {
        if (_bot) StartCoroutine(BotRoutine());
        if (float.TryParse(Lab6Args.Value("-quit-after"), out float seconds)) Invoke(nameof(Quit), seconds);
    }

    void Quit()
    {
        Lab6Log.Write("Завершення за ключем -quit-after");
        Application.Quit();
    }

    // ---------- десктопний риг ----------

    void BuildDesktopRig()
    {
        Vector3 start = new Vector3(0f, 0f, -0.5f);
        if (vrRig != null) { start = vrRig.transform.position; start.y = 0f; vrRig.SetActive(false); }
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (vrRig != null && cam.transform.IsChildOf(vrRig.transform)) cam.gameObject.SetActive(false);

        _desktopRoot = new GameObject("DesktopRig").transform;
        _desktopRoot.position = start;

        var camGo = new GameObject("DesktopCamera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(_desktopRoot, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        camGo.AddComponent<Camera>().nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        _camTransform = camGo.transform;
        _head = _camTransform;

        _left = MakeHand("DesktopHandL", new Vector3(-0.25f, -0.3f, 0.45f));
        _right = MakeHand("DesktopHandR", new Vector3(0.25f, -0.3f, 0.45f));
    }

    Transform MakeHand(string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_camTransform, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    void Update()
    {
        if (!IsDesktop || _bot) return;

        if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(1)) Cursor.lockState = CursorLockMode.Locked;
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            _yaw += Input.GetAxis("Mouse X") * 2f;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 2f, -80f, 80f);
            _desktopRoot.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _camTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        var move = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        if (move.sqrMagnitude > 0f) _desktopRoot.Translate(move.normalized * 2f * Time.deltaTime, Space.Self);

        if (Input.GetMouseButtonDown(0))
        {
            if (_held != null) { _held.EndHold(); _held = null; }
            else if (Physics.Raycast(_camTransform.position, _camTransform.forward, out var hit, 3.5f))
            {
                var part = hit.collider.GetComponentInParent<NetworkedPart>();
                if (part != null) { _held = part; part.BeginHold(Right); }
            }
        }
    }

    // ---------- автоматичний режим ----------

    IEnumerator BotRoutine()
    {
        var launcher = NetworkLauncher.Instance;
        while (launcher == null || !launcher.IsConnected || NetworkedPart.All.Count == 0) yield return new WaitForSeconds(0.5f);
        yield return new WaitForSeconds(4f); // щоб інша копія встигла підключитись і побачити нас
        Lab6Log.Write("Бот: починаю переносити деталі");

        int index = Random.Range(0, NetworkedPart.All.Count);
        while (true)
        {
            var parts = NetworkedPart.All;
            if (parts.Count == 0) { yield return null; continue; }
            var part = parts[index % parts.Count];
            index++;

            Vector3 home = part.transform.position;
            Lab6Log.Write($"Бот: беру {part.name}");
            // ставимо руку під деталь, беремо
            yield return MoveHandTo(home + Vector3.up * 0.02f, 1.0f);
            part.BeginHold(Right);
            yield return new WaitForSeconds(0.6f);

            // піднімаємо, переносимо вбік і назад
            Vector3 up = home + Vector3.up * 0.35f;
            Vector3 side = up + Vector3.right * 0.5f;
            yield return MoveHandTo(up, 1.0f);
            yield return MoveHandTo(side, 2.0f);
            yield return MoveHandTo(up, 2.0f);
            yield return MoveHandTo(home + Vector3.up * 0.05f, 1.0f);
            part.EndHold();
            Lab6Log.Write($"Бот: поклав {part.name}");
            yield return new WaitForSeconds(3f);
        }
    }

    IEnumerator MoveHandTo(Vector3 target, float seconds)
    {
        Vector3 from = Right.position;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            Vector3 p = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
            _desktopRoot.position += p - Right.position;
            yield return null;
        }
        _desktopRoot.position += target - Right.position;
    }
}
