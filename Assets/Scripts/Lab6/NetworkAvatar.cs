using Fusion;
using UnityEngine;

/// <summary>
/// Мережевий аватар гравця: голова й дві руки. Власник пише їхні світові пози зі свого ріга
/// (VR або десктопного), решта клієнтів плавно показують отримані значення.
/// Свій власний аватар не малюється.
/// </summary>
public class NetworkAvatar : NetworkBehaviour
{
    [Networked] public NetworkString<_16> PlayerName { get; set; }
    [Networked] public Vector3 HeadPos { get; set; }
    [Networked] public Quaternion HeadRot { get; set; }
    [Networked] public Vector3 LeftPos { get; set; }
    [Networked] public Quaternion LeftRot { get; set; }
    [Networked] public Vector3 RightPos { get; set; }
    [Networked] public Quaternion RightRot { get; set; }

    public Transform head;
    public Transform leftHand;
    public Transform rightHand;
    public TextMesh nameTag;

    static readonly Color[] Palette =
    {
        new Color(0.95f, 0.45f, 0.25f), new Color(0.25f, 0.65f, 0.95f), new Color(0.4f, 0.85f, 0.4f),
        new Color(0.9f, 0.35f, 0.75f), new Color(0.95f, 0.85f, 0.25f), new Color(0.6f, 0.45f, 0.95f),
    };
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    float _logTimer;
    Vector3 _lastLogPos;

    public override void Spawned()
    {
        var color = Palette[Mathf.Abs(Object.StateAuthority.PlayerId) % Palette.Length];
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        foreach (var r in GetComponentsInChildren<MeshRenderer>())
            if (r.GetComponent<TextMesh>() == null) r.SetPropertyBlock(block);
        if (nameTag != null) nameTag.color = color;

        bool mine = HasStateAuthority;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = !mine;

        Lab6Log.Write("Аватар гравця " + Object.StateAuthority + (mine ? " створено (наш, не малюється)" : " з'явився у сцені (віддалений)"));
        _lastLogPos = HeadPos;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        Lab6Log.Write("Аватар гравця " + Object.StateAuthority + " прибрано");
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;
        var rig = LocalRig.Instance;
        if (rig == null || rig.Head == null) return;
        HeadPos = rig.Head.position; HeadRot = rig.Head.rotation;
        if (rig.Left != null) { LeftPos = rig.Left.position; LeftRot = rig.Left.rotation; }
        if (rig.Right != null) { RightPos = rig.Right.position; RightRot = rig.Right.rotation; }
    }

    public override void Render()
    {
        if (HasStateAuthority) return;
        head.SetPositionAndRotation(HeadPos, HeadRot);
        leftHand.SetPositionAndRotation(LeftPos, LeftRot);
        rightHand.SetPositionAndRotation(RightPos, RightRot);

        if (nameTag != null)
        {
            nameTag.text = PlayerName.ToString();
            nameTag.transform.position = HeadPos + Vector3.up * 0.28f;
            var cam = Camera.main;
            if (cam != null) nameTag.transform.rotation = Quaternion.LookRotation(nameTag.transform.position - cam.transform.position);
        }

        _logTimer += Time.deltaTime;
        if (_logTimer >= 2f)
        {
            _logTimer = 0f;
            if ((HeadPos - _lastLogPos).magnitude > 0.05f)
                Lab6Log.Write($"Аватар {PlayerName}: голова ({HeadPos.x:F2}; {HeadPos.y:F2}; {HeadPos.z:F2}), права рука ({RightPos.x:F2}; {RightPos.y:F2}; {RightPos.z:F2})");
            _lastLogPos = HeadPos;
        }
    }
}
