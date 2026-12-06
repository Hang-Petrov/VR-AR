using UnityEngine;

/// <summary>
/// Деталь ПК (префаб PCPart): має Rigidbody (гравітація) та колайдер,
/// реагує на зіткнення через OnCollisionEnter.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PCPart : MonoBehaviour
{
    public string partName = "Деталь";
    [Tooltip("Мінімальна швидкість зіткнення (м/с), при якій подія логується.")]
    public float hitSpeedThreshold = 1.5f;
    public Color flashColor = new Color(1f, 0.25f, 0.2f);

    Renderer _renderer;
    Material _material;
    Color _baseColor;
    float _flashTimer;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
        {
            _material = _renderer.material; // власний екземпляр матеріалу
            if (_material.HasProperty(BaseColorId)) _baseColor = _material.GetColor(BaseColorId);
        }
    }

    void Update()
    {
        if (_material == null || _flashTimer <= 0f) return;
        _flashTimer -= Time.deltaTime;
        _material.SetColor(BaseColorId, _flashTimer > 0f ? flashColor : _baseColor);
    }

    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < hitSpeedThreshold) return;

        string msg = $"{partName} зіткнулась з \"{collision.gameObject.name}\" ({speed:F1} м/с)";
        Debug.Log(msg, this);
        Lab1Hud.Log(msg);
        _flashTimer = 0.25f;
    }
}
