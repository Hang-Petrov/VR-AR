using UnityEngine;

/// <summary>
/// Зв'язує сцену з мережевим модулем:
///  - після завершення візарда формує звіт і відправляє його POST-запитом;
///  - дописує телеметрію: початок сесії, встановлення й зняття деталей, помилкові спроби, результат перевірки.
/// </summary>
public class TelemetryReporter : MonoBehaviour
{
    public NetworkClient client;
    public AssemblyStation station;
    public WizardController wizard;

    void OnEnable()
    {
        if (wizard != null) wizard.Completed += OnWizardCompleted;
        if (station != null)
        {
            foreach (var s in station.slots)
            {
                if (s == null) continue;
                s.Changed += OnSlotChanged;
                s.WrongAttempt += OnWrongAttempt;
            }
            station.TestRan += OnTestRan;
        }
    }

    void OnDisable()
    {
        if (wizard != null) wizard.Completed -= OnWizardCompleted;
        if (station != null)
        {
            foreach (var s in station.slots)
            {
                if (s == null) continue;
                s.Changed -= OnSlotChanged;
                s.WrongAttempt -= OnWrongAttempt;
            }
            station.TestRan -= OnTestRan;
        }
    }

    void Start()
    {
        client.PostEvent("session_start", "", "Lab5_VR");
    }

    void OnWizardCompleted(WizardReport report) { client.PostReport(report); }

    void OnSlotChanged(MountSlot slot)
    {
        if (!NetworkedPart.ShouldReport(slot.requiredPart)) return; // у мережевій сцені подію шле лише власник деталі
        client.PostEvent(slot.IsFilled ? "part_installed" : "part_removed", slot.requiredPart, "");
    }

    void OnWrongAttempt(MountSlot slot, string partName)
    {
        client.PostEvent("wrong_part", partName, "слот: " + slot.requiredPart);
    }

    void OnTestRan(string result)
    {
        client.PostEvent("assembly_test", "", result);
    }
}
