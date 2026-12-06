using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Спливаюча картка деталі. Показується над деталлю, коли на неї наведено промінь або контролер,
/// і завжди повернута до голови гравця.
/// </summary>
public class PartCardController : MonoBehaviour
{
    [SerializeField] GameObject root;
    [SerializeField] Text titleText;
    [SerializeField] Text descriptionText;
    [SerializeField] Text specsText;
    [SerializeField] float heightAbovePart = 0.28f;

    readonly Dictionary<PartInfo, int> _hovered = new Dictionary<PartInfo, int>();
    PartInfo _current;
    Transform _head;

    void Awake()
    {
        if (root != null) root.SetActive(false);
    }

    public void Hover(PartInfo part)
    {
        _hovered.TryGetValue(part, out int n);
        _hovered[part] = n + 1;
        Show(part);
    }

    public void Unhover(PartInfo part)
    {
        if (!_hovered.TryGetValue(part, out int n)) return;
        if (n <= 1) _hovered.Remove(part); else _hovered[part] = n - 1;
        if (_current != part || _hovered.ContainsKey(part)) return;
        PartInfo next = null;
        foreach (var kv in _hovered) next = kv.Key;
        if (next != null) Show(next); else Hide();
    }

    void Show(PartInfo part)
    {
        _current = part;
        titleText.text = part.title;
        descriptionText.text = part.description;
        specsText.text = part.specs;
        root.SetActive(true);
        Place();
    }

    void Hide()
    {
        _current = null;
        root.SetActive(false);
    }

    void LateUpdate()
    {
        if (_current != null) Place();
    }

    void Place()
    {
        if (_head == null)
        {
            var rig = FindFirstObjectByType<OVRCameraRig>();
            _head = rig != null ? rig.centerEyeAnchor : (Camera.main != null ? Camera.main.transform : null);
        }
        root.transform.position = _current.transform.position + Vector3.up * heightAbovePart;
        if (_head != null)
        {
            Vector3 away = root.transform.position - _head.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) root.transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
