using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Стенд збірки: збирає стан монтажних пазів, тумблера живлення, слайдера швидкості вентилятора
/// та кнопки «Перевірити». Результат виводиться на монітор над стендом.
/// </summary>
public class AssemblyStation : MonoBehaviour
{
    public MountSlot[] slots;
    public PokeButton3D powerSwitch;
    public PokeButton3D testButton;
    public Slider fanSlider;
    public Text fanLabel;
    public Transform fanRotor;
    public TextMesh monitor;
    public Renderer monitorScreen;

    /// <summary>Результат натискання «Перевірити»: missing, power_off або passed.</summary>
    public event System.Action<string> TestRan;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Material _screenMaterial;
    string _message = "";
    Color _screenColor = new Color(0.05f, 0.08f, 0.12f);
    float _messageTimer;

    int Filled
    {
        get
        {
            int n = 0;
            foreach (var s in slots) if (s != null && s.IsFilled) n++;
            return n;
        }
    }

    bool AllFilled => Filled == slots.Length;

    // Стан стенда для мережевого модуля (Lab 5): що саме надсилається серверу датчиків
    public int FilledCount => Filled;
    public int SlotCount => slots.Length;
    public bool PowerOn => powerSwitch != null && powerSwitch.IsOn;
    public float FanSpeed => fanSlider != null ? fanSlider.value : 0.5f;

    void Awake()
    {
        if (monitorScreen != null) _screenMaterial = monitorScreen.material;
    }

    void OnEnable()
    {
        foreach (var s in slots) if (s != null) s.Changed += OnSlotChanged;
        if (testButton != null) testButton.onPressed.AddListener(RunTest);
        if (fanSlider != null) fanSlider.onValueChanged.AddListener(OnFanChanged);
    }

    void OnDisable()
    {
        foreach (var s in slots) if (s != null) s.Changed -= OnSlotChanged;
        if (testButton != null) testButton.onPressed.RemoveListener(RunTest);
        if (fanSlider != null) fanSlider.onValueChanged.RemoveListener(OnFanChanged);
    }

    void Start()
    {
        OnFanChanged(fanSlider != null ? fanSlider.value : 0.5f);
        ShowIdle();
    }

    void OnSlotChanged(MountSlot slot)
    {
        _message = "";
        ShowIdle();
    }

    void OnFanChanged(float value)
    {
        if (fanLabel != null) fanLabel.text = "Вентилятор: " + Mathf.RoundToInt(value * 100f) + "%";
    }

    void ShowIdle()
    {
        _messageTimer = 0f;
        SetScreen($"Деталей встановлено: {Filled} з {slots.Length}", new Color(0.05f, 0.08f, 0.12f));
    }

    public void RunTest()
    {
        if (!AllFilled)
        {
            string missing = "";
            int n = 0;
            foreach (var s in slots)
            {
                if (s == null || s.IsFilled) continue;
                missing += (n == 0 ? "" : n % 2 == 0 ? ",\n" : ", ") + s.requiredPart;
                n++;
            }
            SetScreen("Тест не пройдено. Не вистачає:\n" + missing, new Color(0.45f, 0.1f, 0.1f));
            TestRan?.Invoke("missing");
        }
        else if (powerSwitch != null && !powerSwitch.IsOn)
        {
            SetScreen("Усе встановлено.\nУвімкніть живлення тумблером.", new Color(0.5f, 0.38f, 0.05f));
            TestRan?.Invoke("power_off");
        }
        else
        {
            SetScreen($"Тест пройдено: ПК зібрано.\nВентилятор {Mathf.RoundToInt(fanSlider.value * 100f)}%", new Color(0.08f, 0.4f, 0.15f));
            TestRan?.Invoke("passed");
        }
        _messageTimer = 6f;
    }

    void SetScreen(string text, Color color)
    {
        _message = text;
        _screenColor = color;
        if (monitor != null) monitor.text = text;
        if (_screenMaterial != null) _screenMaterial.SetColor(BaseColorId, color);
    }

    void Update()
    {
        if (_messageTimer > 0f)
        {
            _messageTimer -= Time.deltaTime;
            if (_messageTimer <= 0f) ShowIdle();
        }

        // вентилятор крутиться, коли все встановлено і живлення увімкнено
        bool run = AllFilled && powerSwitch != null && powerSwitch.IsOn && fanSlider != null;
        if (fanRotor != null && run)
            fanRotor.Rotate(0f, 0f, fanSlider.value * 900f * Time.deltaTime, Space.Self);
    }
}
