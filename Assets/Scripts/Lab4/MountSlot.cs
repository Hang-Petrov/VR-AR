using System;
using System.Collections.Generic;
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
    [Tooltip("Коротка назва для підпису на платі (CPU, RAM ...)")]
    public string shortName;
    [Tooltip("Паз працює лише після того, як заповнено цей (наприклад, процесор потребує материнської плати).")]
    public MountSlot requires;
    public Renderer ring;
    public TextMesh label;
    public Color idleColor = new Color(0.25f, 0.5f, 0.95f);
    public Color nearColor = new Color(1f, 0.85f, 0.2f);
    public Color okColor = new Color(0.2f, 0.85f, 0.35f);
    public Color wrongColor = new Color(0.95f, 0.2f, 0.2f);

    public bool IsFilled { get; private set; }
    public bool Available => requires == null || requires.IsFilled;
    public event Action<MountSlot> Changed;
    /// <summary>Піднесено не ту деталь (слот, назва деталі).</summary>
    public event Action<MountSlot, string> WrongAttempt;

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

        // Вийняли основу (материнську плату): усе, що стояло на ній, відпадає
        foreach (var other in FindObjectsByType<MountSlot>(FindObjectsSortMode.None))
            if (other.requires == this && other.IsFilled) other.Eject();
    }

    public void Eject()
    {
        var ids = new List<int>();
        foreach (var v in _snap.SelectingInteractorViews) ids.Add(v.Identifier);
        foreach (var id in ids) _snap.RemoveInteractorByIdentifier(id);
    }

    void OnTriggerEnter(Collider other)
    {
        var part = other.GetComponentInParent<PCPart>();
        if (part == null || IsFilled || !Available) return;
        if (part.partName == requiredPart) _nearCount++;
        else
        {
            if (_wrongTimer <= 0f) WrongAttempt?.Invoke(this, part.partName);
            _wrongTimer = 1.2f;
        }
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
        string tag = string.IsNullOrEmpty(shortName) ? requiredPart : shortName;
        if (_wrongTimer > 0f && !IsFilled) label.text = "Не та деталь!\nСюди: " + requiredPart;
        else label.text = tag;
    }

    void Update()
    {
        if (_wrongTimer > 0f)
        {
            _wrongTimer -= Time.deltaTime;
            if (_wrongTimer <= 0f) RefreshLabel();
        }
        if (_pulse > 0f) _pulse -= Time.deltaTime;

        bool visible = Available || IsFilled;
        if (ring != null && ring.enabled != visible) ring.enabled = visible;
        if (label != null && label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);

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
