using System.Collections;
using System.Collections.Generic;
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

    bool _carryLost;

    IEnumerator BotRoutine()
    {
        var launcher = NetworkLauncher.Instance;
        while (launcher == null || !launcher.IsConnected || NetworkedPart.All.Count == 0) yield return new WaitForSeconds(0.5f);
        yield return new WaitForSeconds(4f); // щоб інша копія встигла підключитись і побачити нас
        Lab6Log.Write("Бот: починаю збирати стенд");

        bool idleLogged = false;
        while (true)
        {
            if (!PickJob(out var part, out var slot))
            {
                if (!idleLogged) Lab6Log.Write("Бот: ставити нічого (усе вже на місці або паз ще недоступний)");
                idleLogged = true;
                yield return new WaitForSeconds(2f);
                continue;
            }
            idleLogged = false;
            yield return CarryToSlot(part, slot);
            yield return new WaitForSeconds(2.5f);
        }
    }

    // Деталь, яка ще не стоїть у своєму пазі, і паз, куди її вже можна ставити (плата має бути встановлена раніше за CPU, RAM, GPU)
    static bool PickJob(out NetworkedPart part, out MountSlot slot)
    {
        var jobs = new List<KeyValuePair<NetworkedPart, MountSlot>>();
        foreach (var s in FindObjectsByType<MountSlot>(FindObjectsSortMode.None))
        {
            if (s.IsFilled || !s.Available) continue;
            foreach (var p in NetworkedPart.All)
            {
                var info = p.GetComponent<PCPart>();
                if (info == null || info.partName != s.requiredPart) continue;
                if (Vector3.Distance(p.transform.position, s.transform.position) < 0.12f) continue; // вже стоїть (хтось поставив)
                if (p.HeldLocally) continue;
                jobs.Add(new KeyValuePair<NetworkedPart, MountSlot>(p, s));
            }
        }
        part = null; slot = null;
        if (jobs.Count == 0) return false;
        // спершу основа (плата), від якої залежать інші пази
        var all = FindObjectsByType<MountSlot>(FindObjectsSortMode.None);
        var firstJobs = jobs.FindAll(j => System.Array.Exists(all, m => m.requires == j.Value));
        if (firstJobs.Count > 0) jobs = firstJobs;
        var job = jobs[Random.Range(0, jobs.Count)];
        part = job.Key; slot = job.Value;
        return true;
    }

    IEnumerator CarryToSlot(NetworkedPart part, MountSlot slot)
    {
        _carryLost = false;
        Vector3 home = part.transform.position;
        Vector3 seat = slot.transform.position;
        Lab6Log.Write($"Бот: іду по {part.name}, паз «{slot.shortName}»");

        yield return MoveHandTo(home + Vector3.up * 0.03f, 1.0f, null);
        if (Vector3.Distance(part.transform.position, seat) < 0.12f || slot.IsFilled)
        {
            Lab6Log.Write($"Бот: {part.name} уже на місці, пропускаю");
            yield break;
        }

        part.BeginHold(Right);
        yield return new WaitForSeconds(0.6f);
        if (!part.HeldLocally || !part.HasStateAuthority)
        {
            Lab6Log.Write($"Бот: не вдалося взяти {part.name} (її забрав інший гравець)");
            part.EndHold();
            yield break;
        }

        // піднімаємо, несемо над паз, опускаємо до порога фіксації й відпускаємо: далі деталь втягує SnapInteractor
        // зсув деталі відносно руки: далі рахуємо рух за положенням самої деталі, щоб її колайдер входив у тригер паза
        Vector3 off = part.transform.position - Right.position;
        yield return MoveHandTo(home + Vector3.up * 0.2f - off, 1.0f, part);
        if (_carryLost) { Lab6Log.Write($"Бот: {part.name} забрали, зупиняюсь"); yield break; }
        yield return MoveHandTo(seat + Vector3.up * 0.2f - off, 2.0f, part);
        if (_carryLost) { Lab6Log.Write($"Бот: {part.name} забрали, зупиняюсь"); yield break; }
        yield return MoveHandTo(seat + Vector3.up * 0.005f - off, 1.2f, part);
        if (_carryLost) { Lab6Log.Write($"Бот: {part.name} забрали, зупиняюсь"); yield break; }

        var snapper = part.GetComponent<Oculus.Interaction.SnapInteractor>();
        if (snapper != null)
            Lab6Log.Write($"Бот: перед відпусканням {part.name}: snap-стан {snapper.State}, кандидат {(snapper.Interactable != null ? snapper.Interactable.name : "нема")}, відстань до паза {Vector3.Distance(part.transform.position, seat):F3} м, вибрано вказівників {(part.GetComponentInChildren<Oculus.Interaction.Grabbable>(true)?.SelectingPointsCount)}");
        part.EndHold();
        Lab6Log.Write($"Бот: відпустив {part.name} над пазом «{slot.shortName}»");
        if (snapper != null)
        {
            yield return new WaitForSeconds(0.3f);
            Lab6Log.Write($"Бот: після відпускання {part.name}: snap-стан {snapper.State}, кандидат {(snapper.Interactable != null ? snapper.Interactable.name : "нема")}, позиція {part.transform.position}");
        }
        yield return new WaitForSeconds(2f);
        Lab6Log.Write(slot.IsFilled ? $"Бот: {part.name} зафіксовано в пазі «{slot.shortName}»" : $"Бот: {part.name} не зафіксувалась у пазі «{slot.shortName}»");
    }

    IEnumerator MoveHandTo(Vector3 target, float seconds, NetworkedPart watch)
    {
        Vector3 from = Right.position;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (watch != null && !watch.HeldLocally) { _carryLost = true; yield break; }
            Vector3 p = Vector3.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
            _desktopRoot.position += p - Right.position;
            yield return null;
        }
        _desktopRoot.position += target - Right.position;
    }
}
