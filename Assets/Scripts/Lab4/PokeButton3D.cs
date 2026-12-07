using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Об'ємна кнопка або тумблер, які натискаються вказівним пальцем (PokeInteractable).
/// Кнопка утоплюється й змінює колір; у режимі latching працює як перемикач із двома станами.
/// </summary>
public class PokeButton3D : MonoBehaviour
{
    public PokeInteractable interactable;
    public Transform cap;
    public Renderer capRenderer;
    public bool latching;
    public float pressDepth = 0.018f;
    public Color idleColor = new Color(0.8f, 0.2f, 0.2f);
    public Color hoverColor = new Color(1f, 0.6f, 0.3f);
    public Color activeColor = new Color(0.2f, 0.85f, 0.35f);
    public UnityEvent onPressed;
    public UnityEvent<bool> onToggled;

    public bool IsOn { get; private set; }

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Material _material;
    Vector3 _restPos;
    InteractableState _state = InteractableState.Normal;
    float _flash;

    void Awake()
    {
        if (capRenderer != null) _material = capRenderer.material;
        if (cap != null) _restPos = cap.localPosition;
    }

    void OnEnable()
    {
        if (interactable != null) interactable.WhenStateChanged += OnStateChanged;
    }

    void OnDisable()
    {
        if (interactable != null) interactable.WhenStateChanged -= OnStateChanged;
    }

    void OnStateChanged(InteractableStateChangeArgs args)
    {
        _state = args.NewState;
        if (args.NewState == InteractableState.Select) Press();
    }

    void Press()
    {
        if (latching)
        {
            IsOn = !IsOn;
            onToggled?.Invoke(IsOn);
        }
        else
        {
            _flash = 0.3f;
        }
        onPressed?.Invoke();
    }

    public void SetOn(bool value)
    {
        IsOn = value;
    }

    void Update()
    {
        if (_flash > 0f) _flash -= Time.deltaTime;

        bool pressedLook = _state == InteractableState.Select || _flash > 0f || (latching && IsOn);
        if (cap != null)
        {
            // кришка рухається вглиб панелі (локальна вісь +Z)
            Vector3 target = _restPos + (pressedLook ? Vector3.forward * pressDepth : Vector3.zero);
            cap.localPosition = Vector3.Lerp(cap.localPosition, target, 1f - Mathf.Exp(-20f * Time.deltaTime));
        }

        if (_material != null)
        {
            Color c = idleColor;
            if (_state == InteractableState.Hover) c = hoverColor;
            if (pressedLook) c = activeColor;
            _material.SetColor(BaseColorId, c);
        }
    }
}
