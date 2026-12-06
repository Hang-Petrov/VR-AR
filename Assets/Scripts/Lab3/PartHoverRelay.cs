using UnityEngine;

/// <summary>Передає події наведення з Interaction SDK у картку деталі.</summary>
[RequireComponent(typeof(PartInfo))]
public class PartHoverRelay : MonoBehaviour
{
    PartInfo _info;
    PartCardController _card;

    void Awake()
    {
        _info = GetComponent<PartInfo>();
        _card = FindFirstObjectByType<PartCardController>(FindObjectsInactive.Include);
    }

    public void OnHover() { if (_card != null) _card.Hover(_info); }
    public void OnUnhover() { if (_card != null) _card.Unhover(_info); }
}
