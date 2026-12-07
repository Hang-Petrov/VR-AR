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

    Rigidbody _rb;
    Grabbable _grabbable;
    bool _proxyLocked;
    bool _holdLocked;
    Transform _holdAnchor;
    float _logTimer;
    Vector3 _lastLogPos;
    PlayerRef _lastOwner;

    public bool HeldLocally => _holdAnchor != null || (_grabbable != null && _grabbable.SelectingPointsCount > 0);
    public bool IsHeldByMe => HasStateAuthority && HeldLocally;

    public override void Spawned()
    {
        _rb = GetComponent<Rigidbody>();
        _grabbable = GetComponent<Grabbable>();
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
        if (evt.Type == PointerEventType.Select) ClaimAuthority();
    }

    void ClaimAuthority()
    {
        if (Object != null && Object.IsValid && !Object.HasStateAuthority) Object.RequestStateAuthority();
    }

    /// <summary>Підняти деталь без Interaction SDK: вона слідує за якорем (десктопний режим, бот).</summary>
    public void BeginHold(Transform anchor)
    {
        if (_holdAnchor != null || _rb == null) return;
        _holdAnchor = anchor;
        _rb.LockKinematic();
        _holdLocked = true;
        ClaimAuthority();
        Lab6Log.Write($"Беремо деталь {name}");
    }

    public void EndHold()
    {
        if (_holdAnchor == null) return;
        _holdAnchor = null;
        if (_holdLocked) { _rb.UnlockKinematic(); _holdLocked = false; }
        if (!_rb.isKinematic) { _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; }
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
    }

    void LateUpdate()
    {
        if (_holdAnchor != null) transform.SetPositionAndRotation(_holdAnchor.position, _holdAnchor.rotation);
    }

    public override void Render()
    {
        if (_rb == null) return;
        if (HasStateAuthority)
        {
            if (_proxyLocked) { _rb.UnlockKinematic(); _proxyLocked = false; }
            return;
        }

        if (!_proxyLocked) { _rb.LockKinematic(); _proxyLocked = true; }
        if (HeldLocally) return;

        var pos = NetPos;
        var rot = NetRot;
        transform.SetPositionAndRotation(pos, rot);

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
