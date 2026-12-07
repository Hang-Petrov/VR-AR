using UnityEngine;

/// <summary>
/// Планшет у просторі: відкривається кнопкою меню лівого контролера (або кнопкою «Планшет» на столі,
/// або клавішею M; клавіші 1 і 2 перемикають вкладки) і з'являється перед обличчям користувача.
/// </summary>
public class TabletController : MonoBehaviour
{
    [SerializeField] GameObject tablet;
    [SerializeField] GameObject formPage;
    [SerializeField] GameObject wizardPage;
    [SerializeField] GameObject sensorsPage; // є лише у сцені Lab 5
    [SerializeField] float distance = 0.75f;
    [SerializeField] float heightOffset = -0.32f;

    Transform _head;

    public bool IsOpen => tablet != null && tablet.activeSelf;

    void Start()
    {
        if (tablet != null) tablet.SetActive(false);
        ShowForm();
    }

    void Update()
    {
        if (OVRInput.GetDown(OVRInput.Button.Start) || Input.GetKeyDown(KeyCode.M)) Toggle();
        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) ShowForm();
            if (Input.GetKeyDown(KeyCode.Alpha2)) ShowWizard();
            if (Input.GetKeyDown(KeyCode.Alpha3) && sensorsPage != null) ShowSensors();
        }
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
    }

    public void Open()
    {
        if (_head == null)
        {
            var rig = FindFirstObjectByType<OVRCameraRig>();
            _head = rig != null ? rig.centerEyeAnchor : (Camera.main != null ? Camera.main.transform : null);
        }
        if (_head != null)
        {
            Vector3 forward = _head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            tablet.transform.position = _head.position + forward * distance + Vector3.up * heightOffset;
            tablet.transform.rotation = Quaternion.LookRotation(forward);
        }
        tablet.SetActive(true);
    }

    public void Close() { tablet.SetActive(false); }

    public void ShowForm() { SetPage(formPage); }
    public void ShowWizard() { SetPage(wizardPage); }
    public void ShowSensors() { SetPage(sensorsPage); }

    void SetPage(GameObject page)
    {
        formPage.SetActive(page == formPage);
        wizardPage.SetActive(page == wizardPage);
        if (sensorsPage != null) sensorsPage.SetActive(page == sensorsPage);
    }
}
