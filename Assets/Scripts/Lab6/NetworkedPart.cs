using System.Collections.Generic;
using Fusion;
using Oculus.Interaction;
using UnityEngine;

/// <summary>
/// Мережева синхронізація деталі стенда (об'єкт сцени). Той, хто бере деталь, перехоплює авторитет над нею
/// (RequestStateAuthority) і публікує її позицію; в усіх інших деталь стає кінематичною й повторює
/// отримані позу й обертання. Піднімати деталь можна рукою через Interaction SDK (VR)
/// або кліком у десктопному режимі (BeginHold / EndHold).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class NetworkedPart : NetworkBehaviour, IStateAuthorityChanged
{
    static readonly List<NetworkedPart> _all = new List<NetworkedPart>();
    public static IReadOnlyList<NetworkedPart> All => _all;
    public static void ClearAll() { _all.Clear(); }

    [Networked] public Vector3 NetPos { get; set; }
    [Networked] public Quaternion NetRot { get; set; }
    /// <summary>Деталь тримають рукою (справжньою або віртуальною) у власника авторитету.</summary>
    [Networked] public NetworkBool Held { get; set; }
    /// <summary>Деталь зафіксована в пазі (SnapInteractor у власника в стані Select).</summary>
    [Networked] public NetworkBool Installed { get; set; }

    Rigidbody _rb;
    Grabbable _grabbable;
    SnapInteractor _snapper;
    readonly HashSet<int> _handIds = new HashSet<int>(); // вказівники рук (без SnapInteractor і без наших «віддзеркалених»)
    bool _internalEvent;   // подія згенерована нами для проксі-копії, її не враховуємо
    bool _proxyFake;       // на цьому клієнті деталь «тримає» віртуальний вказівник, що повторює руку власника
    int _proxyId;
    float _proxyFakeStart;
    float _lastCatchUp = -10f;
    bool _proxyLocked;
    bool _holdLocked;
    bool _fakeSelected;
    int _fakeId;
    Transform _holdAnchor;
    float _logTimer;
    Vector3 _lastLogPos;
    PlayerRef _lastOwner;

    public bool HeldLocally => _holdAnchor != null || _handIds.Count > 0;
    bool SnappedLocally => _snapper != null && _snapper.State == InteractorState.Select;

    /// <summary>Чи слід цьому клієнту слати телеметрію про деталь: лише власник авторитету (інакше події дублюються).</summary>
    public static bool ShouldReport(string partName)
    {
        foreach (var p in _all)
        {
            var info = p.GetComponent<PCPart>();
            if (info != null && info.partName == partName) return p.HasStateAuthority;
        }
        return true;
    }
    public bool IsHeldByMe => HasStateAuthority && HeldLocally;

    public override void Spawned()
    {
        _rb = GetComponent<Rigidbody>();
        _grabbable = GetComponentInChildren<Grabbable>(true);
        _snapper = GetComponent<SnapInteractor>();
        if (_grabbable != null) _grabbable.WhenPointerEventRaised += OnPointerEvent;
        if (!_all.Contains(this)) _all.Add(this);

        if (HasStateAuthority)
        {
            NetPos = transform.position;
            NetRot = transform.rotation;
        }
        _lastLogPos = transform.position;
        _lastOwner = Object.StateAuthority;
        Lab6Log.Write($"Деталь {name} у мережі, авторитет: {Object.StateAuthority}{(HasStateAuthority ? " (наш)" : "")}");
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (_grabbable != null) _grabbable.WhenPointerEventRaised -= OnPointerEvent;
        _all.Remove(this);
    }

    void OnPointerEvent(PointerEvent evt)
    {
        if (_internalEvent) return;
        if (_snapper != null && evt.Identifier == _snapper.Identifier) return;
        if (evt.Type == PointerEventType.Select) { _handIds.Add(evt.Identifier); ClaimAuthority(); }
        else if (evt.Type == PointerEventType.Unselect || evt.Type == PointerEventType.Cancel) _handIds.Remove(evt.Identifier);
    }

    // ---- віддзеркалення руки власника на інших клієнтах: той самий Select / Unselect, тому SnapInteractor фіксує деталь так само ----

    void ProxyBegin(Pose pose)
    {
        _proxyId = 9000 + (GetInstanceID() & 0xfff);
        _internalEvent = true;
        _grabbable.ProcessPointerEvent(new PointerEvent(_proxyId, PointerEventType.Hover, pose));
        _grabbable.ProcessPointerEvent(new PointerEvent(_proxyId, PointerEventType.Select, pose));
        _internalEvent = false;
        _proxyFake = true;
        _proxyFakeStart = Time.time;
    }

    void ProxyMove(Pose pose)
    {
        _internalEvent = true;
        _grabbable.ProcessPointerEvent(new PointerEvent(_proxyId, PointerEventType.Move, pose));
        _internalEvent = false;
    }

    void ProxyEnd(Pose pose)
    {
        _internalEvent = true;
        _grabbable.ProcessPointerEvent(new PointerEvent(_proxyId, PointerEventType.Unselect, pose));
        _grabbable.ProcessPointerEvent(new PointerEvent(_proxyId, PointerEventType.Unhover, pose));
        _internalEvent = false;
        _proxyFake = false;
    }

    void ClaimAuthority()
    {
        if (Object != null && Object.IsValid && !Object.HasStateAuthority) Object.RequestStateAuthority();
    }

    /// <summary>
    /// Підняти деталь «віртуальною рукою» (десктопний режим, бот): Grabbable отримує ті самі події вказівника,
    /// що й від справжньої руки, тому деталь рухається за якорем, а SnapInteractor фіксує її в пазі при відпусканні.
    /// </summary>
    public void BeginHold(Transform anchor)
    {
        if (_holdAnchor != null || _rb == null) return;
        _holdAnchor = anchor;
        ClaimAuthority();
        if (_grabbable != null)
        {
            _fakeId = 7000 + (GetInstanceID() & 0xfff);
            var pose = new Pose(anchor.position, anchor.rotation);
            _grabbable.ProcessPointerEvent(new PointerEvent(_fakeId, PointerEventType.Hover, pose));
            _grabbable.ProcessPointerEvent(new PointerEvent(_fakeId, PointerEventType.Select, pose));
            _fakeSelected = true;
        }
        else
        {
            _rb.LockKinematic();
            _holdLocked = true;
        }
        Lab6Log.Write($"Беремо деталь {name}");
    }

    public void EndHold()
    {
        if (_holdAnchor == null) return;
        var pose = new Pose(_holdAnchor.position, _holdAnchor.rotation);
        _holdAnchor = null;
        if (_fakeSelected)
        {
            _fakeSelected = false;
            _grabbable.ProcessPointerEvent(new PointerEvent(_fakeId, PointerEventType.Unselect, pose));
            _grabbable.ProcessPointerEvent(new PointerEvent(_fakeId, PointerEventType.Unhover, pose));
        }
        if (_holdLocked) { _rb.UnlockKinematic(); _holdLocked = false; }
        Lab6Log.Write($"Відпустили деталь {name}");
    }

    public void StateAuthorityChanged()
    {
        if (!HasStateAuthority && _holdAnchor != null) EndHold();
        if (Object.StateAuthority != _lastOwner)
        {
            Lab6Log.Write($"Деталь {name}: авторитет {_lastOwner} → {Object.StateAuthority}{(HasStateAuthority ? " (наш)" : "")}");
            _lastOwner = Object.StateAuthority;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;
        NetPos = transform.position;
        NetRot = transform.rotation;
        Held = HeldLocally;
        Installed = SnappedLocally;
    }

    void LateUpdate()
    {
        if (_holdAnchor == null) return;
        var pose = new Pose(_holdAnchor.position, _holdAnchor.rotation);
        if (_fakeSelected) _grabbable.ProcessPointerEvent(new PointerEvent(_fakeId, PointerEventType.Move, pose));
        else transform.SetPositionAndRotation(pose.position, pose.rotation);
    }

    bool _lastSnapped;

    public override void Render()
    {
        if (_rb == null) return;
        if (SnappedLocally != _lastSnapped)
        {
            _lastSnapped = SnappedLocally;
            Lab6Log.Write($"Деталь {name}: {(_lastSnapped ? "зафіксована в пазі" : "знята з паза")} (авторитет {Object.StateAuthority}{(HasStateAuthority ? ", наш" : "")})");
        }
        if (HasStateAuthority)
        {
            if (_proxyLocked) { _rb.UnlockKinematic(); _proxyLocked = false; }
            if (_proxyFake) ProxyEnd(new Pose(transform.position, transform.rotation)); // нам дісталась деталь: віддзеркалення більше не потрібне
            return;
        }

        if (!_proxyLocked) { _rb.LockKinematic(); _proxyLocked = true; }
        if (HeldLocally) return;

        var netPose = new Pose(NetPos, NetRot);
        if (_grabbable != null)
        {
            if (Held)
            {
                if (!_proxyFake) ProxyBegin(new Pose(transform.position, transform.rotation));
            }
            else if (_proxyFake)
            {
                // власник відпустив: відпускаємо й ми, SnapInteractor тут сам зафіксує деталь у пазі (мінімум 0.25 с після взяття)
                if (Time.time - _proxyFakeStart >= 0.25f) ProxyEnd(netPose);
            }
            else if (Installed && !SnappedLocally && Time.time - _lastCatchUp > 2f)
            {
                // деталь уже стоїть у пазі (прийшли пізніше або пропустили момент): коротко «беремо» і відпускаємо
                _lastCatchUp = Time.time;
                transform.SetPositionAndRotation(netPose.position, netPose.rotation);
                ProxyBegin(netPose);
            }
        }

        if (_proxyFake) ProxyMove(netPose);
        else if (!SnappedLocally) transform.SetPositionAndRotation(netPose.position, netPose.rotation);

        var pos = NetPos;
        _logTimer += Time.deltaTime;
        if (_logTimer >= 1f)
        {
            _logTimer = 0f;
            if ((pos - _lastLogPos).magnitude > 0.03f)
                Lab6Log.Write($"Деталь {name} рухається у гравця {Object.StateAuthority}: ({pos.x:F2}; {pos.y:F2}; {pos.z:F2})");
            _lastLogPos = pos;
        }
    }
}
