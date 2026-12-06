using UnityEngine;

/// <summary>Дані картки комплектуючої: назва, призначення й характеристики.</summary>
public class PartInfo : MonoBehaviour
{
    public string title;
    [TextArea] public string description;
    [TextArea] public string specs;
}
