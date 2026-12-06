using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Зона-тригер збірки: колайдер з isTrigger. OnTriggerEnter/Exit рахують деталі в зоні
/// та підсвічують маркер зеленим, коли в зоні є хоча б одна деталь.
/// </summary>
[RequireComponent(typeof(Collider))]
public class AssemblyZone : MonoBehaviour
{
    public Renderer markerRenderer;
    public Color idleColor = new Color(0.2f, 0.45f, 0.95f);
    public Color activeColor = new Color(0.2f, 0.85f, 0.35f);

    readonly HashSet<PCPart> _inside = new HashSet<PCPart>();
    Material _markerMaterial;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public int Count => _inside.Count;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (markerRenderer != null) _markerMaterial = markerRenderer.material;
        UpdateMarker();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Lab1Hud.Log("Гравець увійшов у зону збірки (OnTriggerEnter)");
            return;
        }

        var part = other.GetComponentInParent<PCPart>();
        if (part == null || !_inside.Add(part)) return;
        string msg = $"{part.partName} увійшла в зону збірки (OnTriggerEnter), у зоні: {_inside.Count}";
        Debug.Log(msg, this);
        Lab1Hud.Log(msg);
        UpdateMarker();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Lab1Hud.Log("Гравець вийшов із зони збірки (OnTriggerExit)");
            return;
        }

        var part = other.GetComponentInParent<PCPart>();
        if (part == null || !_inside.Remove(part)) return;
        string msg = $"{part.partName} залишила зону збірки (OnTriggerExit), у зоні: {_inside.Count}";
        Debug.Log(msg, this);
        Lab1Hud.Log(msg);
        UpdateMarker();
    }

    void UpdateMarker()
    {
        if (_markerMaterial != null)
            _markerMaterial.SetColor(BaseColorId, _inside.Count > 0 ? activeColor : idleColor);
    }
}
