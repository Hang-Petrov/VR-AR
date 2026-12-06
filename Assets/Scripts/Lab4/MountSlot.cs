using System;
using Oculus.Interaction;
using UnityEngine;

/// <summary>
/// Монтажний паз для однієї деталі. Приймає лише деталь із потрібним ім'ям (TagSetFilter у SnapInteractable).
/// Дає візуальний зворотний зв'язок: підсвітка при наближенні, зелений колір і звук при фіксації,
/// червоний спалах, якщо піднесено не ту деталь.
/// </summary>
[RequireComponent(typeof(SnapInteractable))]
public class MountSlot : MonoBehaviour
{
    public string requiredPart;
    public Renderer ring;
    public TextMesh label;
    public Color idleColor = new Color(0.25f, 0.5f, 0.95f);
    public Color nearColor = new Color(1f, 0.85f, 0.2f);
    public Color okColor = new Color(0.2f, 0.85f, 0.35f);
    public Color wrongColor = new Color(0.95f, 0.2f, 0.2f);

    public bool IsFilled { get; private set; }
    public event Action<MountSlot> Changed;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    SnapInteractable _snap;
    Material _material;
    AudioSource _audio;
    AudioClip _okClip;
    float _wrongTimer;
    int _nearCount;
    float _pulse;

    void Awake()
    {
        _snap = GetComponent<SnapInteractable>();
        if (ring != null) _material = ring.material;
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.spatialBlend = 1f;
        _audio.playOnAwake = false;
        _okClip = MakeBeep(880f, 0.18f);
        RefreshLabel();
    }

    void OnEnable()
    {
        _snap.WhenSelectingInteractorViewAdded += OnAdded;
        _snap.WhenSelectingInteractorViewRemoved += OnRemoved;
    }

    void OnDisable()
    {
        _snap.WhenSelectingInteractorViewAdded -= OnAdded;
        _snap.WhenSelectingInteractorViewRemoved -= OnRemoved;
    }

    void OnAdded(IInteractorView view)
    {
        IsFilled = true;
        _pulse = 0.4f;
        if (_okClip != null) _audio.PlayOneShot(_okClip);
        RefreshLabel();
        Changed?.Invoke(this);
    }

    void OnRemoved(IInteractorView view)
    {
        IsFilled = false;
        RefreshLabel();
        Changed?.Invoke(this);
    }

    void OnTriggerEnter(Collider other)
    {
        var part = other.GetComponentInParent<PCPart>();
        if (part == null || IsFilled) return;
        if (part.partName == requiredPart) _nearCount++;
        else _wrongTimer = 1.2f;
        RefreshLabel();
    }

    void OnTriggerExit(Collider other)
    {
        var part = other.GetComponentInParent<PCPart>();
        if (part == null) return;
        if (part.partName == requiredPart) _nearCount = Mathf.Max(0, _nearCount - 1);
        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (label == null) return;
        if (IsFilled) label.text = "Встановлено\n" + requiredPart;
        else if (_wrongTimer > 0f) label.text = "Не та деталь!\nСюди: " + requiredPart;
        else label.text = requiredPart;
    }

    void Update()
    {
        if (_wrongTimer > 0f)
        {
            _wrongTimer -= Time.deltaTime;
            if (_wrongTimer <= 0f) RefreshLabel();
        }
        if (_pulse > 0f) _pulse -= Time.deltaTime;

        if (_material == null) return;
        Color c = idleColor;
        if (IsFilled) c = okColor;
        else if (_wrongTimer > 0f) c = wrongColor;
        else if (_nearCount > 0) c = nearColor;
        if (_pulse > 0f) c = Color.Lerp(c, Color.white, _pulse / 0.4f);
        _material.SetColor(BaseColorId, c);
        if (label != null) label.color = IsFilled ? okColor : (_wrongTimer > 0f ? wrongColor : Color.white);
    }

    static AudioClip MakeBeep(float frequency, float length)
    {
        const int rate = 44100;
        int samples = Mathf.CeilToInt(rate * length);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float envelope = 1f - i / (float)samples;
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.3f * envelope;
        }
        var clip = AudioClip.Create("SnapBeep", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
