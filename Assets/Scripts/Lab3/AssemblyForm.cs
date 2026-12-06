using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Форма «Паспорт збірки»: перемикачі, слайдер, поле введення, кнопки «Зберегти» і «Скинути».
/// Значення зберігаються у JSON у persistentDataPath.
/// </summary>
public class AssemblyForm : MonoBehaviour
{
    [Serializable]
    class Passport
    {
        public bool powerOff;
        public bool antiStatic;
        public bool thermalPaste;
        public int fanSpeed;
        public string serial;
        public string savedAt;
    }

    [SerializeField] Toggle powerOffToggle;
    [SerializeField] Toggle antiStaticToggle;
    [SerializeField] Toggle thermalPasteToggle;
    [SerializeField] Slider fanSlider;
    [SerializeField] Text fanValueText;
    [SerializeField] InputField serialField;
    [SerializeField] Text statusText;

    const int DefaultFan = 50;
    string FilePath => Path.Combine(Application.persistentDataPath, "passport.json");

    void Start()
    {
        fanSlider.wholeNumbers = true;
        fanSlider.onValueChanged.AddListener(v => fanValueText.text = Mathf.RoundToInt(v) + "%");
        serialField.contentType = InputField.ContentType.Alphanumeric;
        Load();
    }

    public void Save()
    {
        var p = new Passport
        {
            powerOff = powerOffToggle.isOn,
            antiStatic = antiStaticToggle.isOn,
            thermalPaste = thermalPasteToggle.isOn,
            fanSpeed = Mathf.RoundToInt(fanSlider.value),
            serial = serialField.text,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
        File.WriteAllText(FilePath, JsonUtility.ToJson(p, true));
        statusText.text = "Збережено: " + p.savedAt;
    }

    public void ResetValues()
    {
        Apply(new Passport { fanSpeed = DefaultFan, serial = "" });
        statusText.text = "Значення скинуто";
    }

    public void AppendToSerial(string symbol)
    {
        if (serialField.text.Length < 12) serialField.text += symbol;
    }

    public void ClearSerial() { serialField.text = ""; }

    public void BackspaceSerial()
    {
        if (serialField.text.Length > 0) serialField.text = serialField.text.Substring(0, serialField.text.Length - 1);
    }

    void Load()
    {
        if (File.Exists(FilePath))
        {
            Apply(JsonUtility.FromJson<Passport>(File.ReadAllText(FilePath)));
            statusText.text = "Завантажено збережені значення";
        }
        else
        {
            Apply(new Passport { fanSpeed = DefaultFan, serial = "" });
            statusText.text = "Заповніть форму та натисніть «Зберегти»";
        }
    }

    void Apply(Passport p)
    {
        powerOffToggle.isOn = p.powerOff;
        antiStaticToggle.isOn = p.antiStatic;
        thermalPasteToggle.isOn = p.thermalPaste;
        fanSlider.value = p.fanSpeed;
        fanValueText.text = p.fanSpeed + "%";
        serialField.text = p.serial ?? "";
    }
}
