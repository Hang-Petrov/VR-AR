using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Лаб. 1: керування гравцем з клавіатури через стандартну систему вводу (UnityEngine.Input).
/// WASD / стрілки - рух, Shift - біг, Space - стрибок, Q/E - поворот, миша - огляд (після ПКМ у Game view),
/// F - кинути деталь (Instantiate префаба), R - перезапуск сцени, Esc - відпустити курсор.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Рух")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.0f;
    public float gravity = -9.81f;
    public float pushStrength = 2.5f;

    [Header("Огляд")]
    public Transform cameraTransform;
    public float mouseSensitivity = 2f;
    public float keyboardTurnSpeed = 90f;
    public float maxPitch = 80f;

    [Header("Кидок деталі")]
    public GameObject partPrefab;
    public float throwSpeed = 6f;

    CharacterController _cc;
    float _yaw;
    float _pitch;
    float _verticalVelocity;
    bool _cursorLocked;

    public bool CursorLocked => _cursorLocked;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        _yaw = transform.eulerAngles.y;
    }

    void Update()
    {
        HandleCursor();
        Look();
        Move();

        if (Input.GetKeyDown(KeyCode.F)) ThrowPart();
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void HandleCursor()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetCursorLock(false);
        else if (!_cursorLocked && Input.GetMouseButtonDown(1)) SetCursorLock(true);
    }

    void SetCursorLock(bool locked)
    {
        _cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Look()
    {
        float turn = 0f;
        if (Input.GetKey(KeyCode.E)) turn += 1f;
        if (Input.GetKey(KeyCode.Q)) turn -= 1f;
        _yaw += turn * keyboardTurnSpeed * Time.deltaTime;

        if (_cursorLocked)
        {
            _yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, -maxPitch, maxPitch);
        }

        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    void Move()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 dir = transform.right * h + transform.forward * v;
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;

        if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
        if (_cc.isGrounded && Input.GetKeyDown(KeyCode.Space))
            _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = dir * speed + Vector3.up * _verticalVelocity;
        _cc.Move(motion * Time.deltaTime);
    }

    public void ThrowPart()
    {
        if (partPrefab == null || cameraTransform == null) return;
        Vector3 pos = cameraTransform.position + cameraTransform.forward * 0.8f;
        GameObject go = SpawnPart(pos, "Кинута деталь");
        var rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = cameraTransform.forward * throwSpeed;
            rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.Impulse);
        }
        Lab1Hud.Log("Кинуто нову деталь (Instantiate префаба PCPart)");
    }

    /// <summary>Створює деталь у вказаній точці (падає під дією гравітації).</summary>
    public void DropPartAt(Vector3 worldPos)
    {
        if (partPrefab == null) return;
        SpawnPart(worldPos, "Деталь зі стенда");
        Lab1Hud.Log("Деталь створено над зоною збірки (Instantiate префаба PCPart)");
    }

    GameObject SpawnPart(Vector3 pos, string partName)
    {
        GameObject go = Instantiate(partPrefab, pos, Random.rotation);
        go.transform.localScale = Vector3.one * 0.2f;
        var part = go.GetComponent<PCPart>();
        if (part != null) part.partName = partName;
        return go;
    }

    // Гравець штовхає динамічні об'єкти (Rigidbody), на які наштовхується CharacterController.
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb == null || rb.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return;
        rb.linearVelocity = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * pushStrength;
    }
}
