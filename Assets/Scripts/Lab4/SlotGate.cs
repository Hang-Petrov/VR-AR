using Oculus.Interaction;
using UnityEngine;

/// <summary>Фільтр для SnapInteractable: паз приймає деталі лише тоді, коли заповнено паз-основу.</summary>
public class SlotGate : MonoBehaviour, IGameObjectFilter
{
    public MountSlot requires;

    public bool Filter(GameObject gameObject)
    {
        return requires == null || requires.IsFilled;
    }
}
