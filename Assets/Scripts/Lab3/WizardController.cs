using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Звіт про проходження візарда (для відправки на сервер у лабораторній 5).</summary>
[Serializable]
public class WizardReport
{
    public string sessionId;
    public float durationSeconds;
    public int score;
    public int total;
    public int errors;
    public bool passed;
    public string finishedAt;
}

/// <summary>
/// Покроковий «візард» як скінченний автомат: інструктаж → питання тесту → результат.
/// Перевіряє відповіді та зберігає підсумок у JSON.
/// </summary>
public class WizardController : MonoBehaviour
{
    enum State { Instruction, Question, Result }

    [Serializable]
    class Question
    {
        public string text;
        public string[] options;
        public int correct;
    }

    [Serializable]
    class Result
    {
        public int score;
        public int total;
        public bool passed;
        public string finishedAt;
    }

    [SerializeField] Text titleText;
    [SerializeField] Text bodyText;
    [SerializeField] Text progressText;
    [SerializeField] Button[] optionButtons;
    [SerializeField] Button backButton;
    [SerializeField] Button nextButton;
    [SerializeField] Text nextLabel;
    [SerializeField] GameObject resultExtras; // блок статусу відправки звіту, видимий лише на екрані результату
    [SerializeField] Color normalColor = new Color(0.25f, 0.27f, 0.32f);
    [SerializeField] Color selectedColor = new Color(0.2f, 0.5f, 0.85f);

    static readonly string[] InstructionTitles = { "Інструктаж: безпека", "Інструктаж: порядок складання" };
    static readonly string[] InstructionBodies =
    {
        "Перед роботою відключіть ПК від мережі живлення й зніміть статичну напругу антистатичним браслетом. Усі деталі тримайте за краї, не торкайтеся контактів.",
        "Порядок: процесор у сокет материнської плати, термопаста й кулер, оперативна пам'ять у слоти, плата у корпус, відеокарта, блок живлення та підключення кабелів.",
    };

    static readonly Question[] Questions =
    {
        new Question { text = "Що потрібно зробити перед початком складання?", options = new[] { "Відключити ПК від мережі й зняти статику", "Розігріти процесор", "Відкрити BIOS" }, correct = 0 },
        new Question { text = "Куди встановлюється процесор?", options = new[] { "У слот PCIe", "У сокет материнської плати", "У відсік блока живлення" }, correct = 1 },
        new Question { text = "Яка деталь живить усі компоненти?", options = new[] { "Відеокарта", "Оперативна пам'ять", "Блок живлення" }, correct = 2 },
        new Question { text = "Що наносять між процесором і кулером?", options = new[] { "Термопасту", "Мастило", "Клей" }, correct = 0 },
    };

    const int PassScore = 3;

    /// <summary>Спрацьовує, коли користувач завершив тест (екран результату).</summary>
    public event Action<WizardReport> Completed;

    State _state;
    float _startTime;
    int _index;
    int[] _answers;
    string ResultPath => Path.Combine(Application.persistentDataPath, "wizard_result.json");

    void Start()
    {
        for (int i = 0; i < optionButtons.Length; i++)
        {
            int captured = i;
            optionButtons[i].onClick.AddListener(() => Choose(captured));
        }
        backButton.onClick.AddListener(Back);
        nextButton.onClick.AddListener(Next);
        Restart();
    }

    public void Restart()
    {
        _answers = new int[Questions.Length];
        for (int i = 0; i < _answers.Length; i++) _answers[i] = -1;
        _state = State.Instruction;
        _index = 0;
        _startTime = Time.realtimeSinceStartup;
        Refresh();
    }

    void Choose(int option)
    {
        if (_state != State.Question) return;
        _answers[_index] = option;
        Refresh();
    }

    void Back()
    {
        switch (_state)
        {
            case State.Instruction:
                if (_index > 0) _index--;
                break;
            case State.Question:
                if (_index > 0) _index--;
                else { _state = State.Instruction; _index = InstructionTitles.Length - 1; }
                break;
            case State.Result:
                Restart();
                return;
        }
        Refresh();
    }

    void Next()
    {
        switch (_state)
        {
            case State.Instruction:
                if (_index < InstructionTitles.Length - 1) _index++;
                else { _state = State.Question; _index = 0; }
                break;
            case State.Question:
                if (_answers[_index] < 0) return; // без відповіді далі не пускаємо
                if (_index < Questions.Length - 1) _index++;
                else { _state = State.Result; Finish(); }
                break;
            case State.Result:
                Restart();
                return;
        }
        Refresh();
    }

    int Score()
    {
        int s = 0;
        for (int i = 0; i < Questions.Length; i++) if (_answers[i] == Questions[i].correct) s++;
        return s;
    }

    void Finish()
    {
        var r = new Result { score = Score(), total = Questions.Length, finishedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
        r.passed = r.score >= PassScore;
        File.WriteAllText(ResultPath, JsonUtility.ToJson(r, true));

        Completed?.Invoke(new WizardReport
        {
            durationSeconds = Mathf.Round((Time.realtimeSinceStartup - _startTime) * 10f) / 10f,
            score = r.score,
            total = r.total,
            errors = r.total - r.score,
            passed = r.passed,
            finishedAt = r.finishedAt,
        });
    }

    void Refresh()
    {
        foreach (var b in optionButtons) b.gameObject.SetActive(false);
        backButton.gameObject.SetActive(true);
        nextButton.gameObject.SetActive(true);
        nextButton.interactable = true;
        if (resultExtras != null) resultExtras.SetActive(_state == State.Result);

        switch (_state)
        {
            case State.Instruction:
                titleText.text = InstructionTitles[_index];
                bodyText.text = InstructionBodies[_index];
                progressText.text = $"Інструктаж {_index + 1}/{InstructionTitles.Length}";
                nextLabel.text = _index < InstructionTitles.Length - 1 ? "Далі" : "До тесту";
                backButton.gameObject.SetActive(_index > 0);
                break;

            case State.Question:
                var q = Questions[_index];
                titleText.text = $"Питання {_index + 1} з {Questions.Length}";
                bodyText.text = q.text;
                progressText.text = $"Тест {_index + 1}/{Questions.Length}";
                for (int i = 0; i < q.options.Length && i < optionButtons.Length; i++)
                {
                    optionButtons[i].gameObject.SetActive(true);
                    optionButtons[i].GetComponentInChildren<Text>().text = q.options[i];
                    optionButtons[i].GetComponent<Image>().color = _answers[_index] == i ? selectedColor : normalColor;
                }
                nextLabel.text = _index < Questions.Length - 1 ? "Далі" : "Завершити";
                nextButton.interactable = _answers[_index] >= 0;
                break;

            case State.Result:
                int s = Score();
                bool passed = s >= PassScore;
                titleText.text = passed ? "Допущено до роботи" : "Не допущено";
                bodyText.text = $"Правильних відповідей: {s} з {Questions.Length}. " +
                                (passed ? "Інструктаж пройдено." : $"Для допуску потрібно щонайменше {PassScore}. Пройдіть тест ще раз.");
                progressText.text = "Результат збережено";
                nextLabel.text = "Спочатку";
                backButton.gameObject.SetActive(false);
                break;
        }
    }
}
