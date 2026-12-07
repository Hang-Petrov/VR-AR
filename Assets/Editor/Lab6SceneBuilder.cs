using System.IO;
using System.Linq;
using Fusion;
using Fusion.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Меню Labs > Lab 6 > Build VR scene: бере сцену Lab5_VR і додає мережевий шар Photon Fusion
/// (лобі й кімната, аватар гравця, мережеві деталі стенда, панель підключення на стіні).
/// Меню Labs > Lab 6 > Build Windows player збирає другу копію для перевірки без шолома.
/// </summary>
public static class Lab6SceneBuilder
{
    const string Lab5Path = "Assets/Scenes/Lab5_VR.unity";
    const string Lab6Path = "Assets/Scenes/Lab6_VR.unity";
    const string AvatarPath = "Assets/Prefabs/NetAvatar.prefab";
    const string PlayerPath = "Build/Lab6/VR-Labs-Lab6.exe";

    static readonly Color White = Color.white;
    static UnityEngine.SceneManagement.Scene _scene;

    [MenuItem("Labs/Lab 6/Build VR scene")]
    public static void Build()
    {
        var avatar = BuildAvatarPrefab();

        if (!File.Exists(Lab5Path)) Lab5SceneBuilder.Build();
        _scene = EditorSceneManager.OpenScene(Lab5Path, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(_scene, Lab6Path);
        Lab3SceneBuilder.InitUi();

        // ---------- Мережеві деталі ----------
        int n = 0;
        foreach (var part in Object.FindObjectsByType<PCPart>(FindObjectsSortMode.None).OrderBy(p => p.name))
        {
            var go = part.gameObject;
            var no = go.GetComponent<NetworkObject>() ?? go.AddComponent<NetworkObject>();
            no.Flags |= NetworkObjectFlags.AllowStateAuthorityOverride;
            if (go.GetComponent<NetworkedPart>() == null) go.AddComponent<NetworkedPart>();
            n++;
        }

        // ---------- Мережа й ріг ----------
        var netGo = new GameObject("Lab6_Net");
        var launcher = netGo.AddComponent<NetworkLauncher>();
        launcher.avatarPrefab = avatar.GetComponent<NetworkObject>();
        launcher.autoConnect = true;
        var local = netGo.AddComponent<LocalRig>();
        var ovr = Object.FindFirstObjectByType<OVRCameraRig>();
        if (ovr != null) local.vrRig = ovr.transform.root.gameObject;
        else Debug.LogWarning("[Lab6] OVRCameraRig у сцені не знайдено");

        BuildLobbyWall(launcher);
        FixTabletButton();

        EditorSceneManager.MarkSceneDirty(_scene);
        EditorSceneManager.SaveScene(_scene, Lab6Path);
        PutFirstInBuildSettings();
        NetworkProjectConfigUtilities.RebuildPrefabTable();
        Debug.Log($"[Lab6] Сцену Lab6_VR збудовано і збережено: {Lab6Path}; мережевих деталей: {n}");
    }

    // ================= Префаб аватара =================

    static GameObject BuildAvatarPrefab()
    {
        Directory.CreateDirectory("Assets/Prefabs");
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab6_Avatar.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, "Assets/Materials/Lab6_Avatar.mat");
        }

        var root = new GameObject("NetAvatar");
        root.AddComponent<NetworkObject>();
        var avatar = root.AddComponent<NetworkAvatar>();

        avatar.head = Prim("Head", root.transform, PrimitiveType.Sphere, new Vector3(0.22f, 0.26f, 0.24f), mat);
        var nose = Prim("Face", avatar.head, PrimitiveType.Cube, new Vector3(0.35f, 0.2f, 0.45f), mat);
        nose.localPosition = new Vector3(0f, -0.05f, 0.5f);
        nose.localScale = new Vector3(0.45f, 0.25f, 0.4f);
        avatar.leftHand = Prim("HandL", root.transform, PrimitiveType.Cube, new Vector3(0.08f, 0.04f, 0.13f), mat);
        avatar.rightHand = Prim("HandR", root.transform, PrimitiveType.Cube, new Vector3(0.08f, 0.04f, 0.13f), mat);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var tagGo = new GameObject("NameTag");
        tagGo.transform.SetParent(root.transform, false);
        var tm = tagGo.AddComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 0.008f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.text = "Гравець";
        tagGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        avatar.nameTag = tm;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, AvatarPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    static Transform Prim(string name, Transform parent, PrimitiveType type, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    // ================= Панель підключення на стіні =================

    static void BuildLobbyWall(NetworkLauncher launcher)
    {
        var wall = new GameObject("LobbyWall").transform;
        // окрема стійка ліворуч від верстака (на верстаку місця немає), ніжками на підлозі
        wall.position = new Vector3(-1.95f, 1.78f, 1.2f);
        wall.rotation = Quaternion.Euler(0f, -25f, 0f);

        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab4_BenchMetal.mat");
        Block("WallBack", wall, new Vector3(0f, 0f, 0.025f), new Vector3(0.95f, 0.57f, 0.03f), metal);
        const float wallBottom = 1.78f - 0.285f; // нижній край панелі над підлогою
        foreach (float sx in new[] { -0.38f, 0.38f })
        {
            Block("WallPost", wall, new Vector3(sx, wallBottom / 2f - 1.78f, 0.03f), new Vector3(0.05f, wallBottom, 0.05f), metal);
            Block("WallFoot", wall, new Vector3(sx, 0.015f - 1.78f, 0.03f), new Vector3(0.3f, 0.03f, 0.4f), metal);
        }

        var cv = Lab3SceneBuilder.NewCanvas("LobbyWallCanvas", wall, 900, 530);
        var bg = Lab3SceneBuilder.AddImage(cv.transform, "Background", Lab3SceneBuilder.PanelColor);
        Lab3SceneBuilder.Stretch(bg.rectTransform);

        Lab3SceneBuilder.AddText(cv.transform, "Title", "Мережа: Photon Fusion", 34, TextAnchor.MiddleLeft, White, 30, 5, 840, 50);

        var dot = Lab3SceneBuilder.AddImage(cv.transform, "Dot", new Color(0.55f, 0.6f, 0.65f));
        Lab3SceneBuilder.Place(dot.rectTransform, 30, 76, 24, 24);
        var status = Lab3SceneBuilder.AddText(cv.transform, "Status", "Не підключено", 28, TextAnchor.MiddleLeft, White, 66, 64, 800, 48);
        var nameText = Lab3SceneBuilder.AddText(cv.transform, "PlayerName", "Ви: —", 26, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.9f), 30, 112, 840, 40);
        var players = Lab3SceneBuilder.AddText(cv.transform, "Players", "Гравців у кімнаті: —", 30, TextAnchor.MiddleLeft, White, 30, 154, 840, 46);
        var rooms = Lab3SceneBuilder.AddText(cv.transform, "Rooms", "Кімнати в лобі: порожньо", 24, TextAnchor.UpperLeft, new Color(0.75f, 0.82f, 0.9f), 30, 206, 840, 160);

        var connect = Lab3SceneBuilder.AddButton(cv.transform, "ConnectButton", "Підключитись", 30, 400, 300, 80, Lab3SceneBuilder.ButtonColor);
        var disconnect = Lab3SceneBuilder.AddButton(cv.transform, "DisconnectButton", "Відключитись", 350, 400, 300, 80, Lab3SceneBuilder.ButtonColor);

        launcher.statusText = status;
        launcher.playersText = players;
        launcher.roomsText = rooms;
        launcher.nameText = nameText;
        launcher.dot = dot;
        launcher.connectButton = connect;
        launcher.disconnectButton = disconnect;

        Lab3SceneBuilder.AddInteractions(cv, wall);
    }

    // Кнопка «Планшет» лежала похилою пластиною, що висіла над верстаком: опускаємо нижнім краєм на стільницю
    // і підпираємо ззаду (пластина спирається на стійку).
    static void FixTabletButton()
    {
        const float benchTop = 1.30f;
        var open = GameObject.Find("OpenTabletCanvas");
        if (open == null) return;
        var old = GameObject.Find("OpenTabletStand");
        if (old != null) Object.DestroyImmediate(old);

        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab4_BenchMetal.mat");
        var rt = (RectTransform)open.transform;
        float w = rt.rect.width * rt.lossyScale.x, h = rt.rect.height * rt.lossyScale.y;
        Quaternion q = rt.rotation;

        // найнижчий кут пластини (з підложкою товщиною 2 см)
        float lowest = float.MaxValue;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = 0; sz <= 1; sz++)
                    lowest = Mathf.Min(lowest, (rt.position + q * new Vector3(sx * w / 2f, sy * h / 2f, sz * 0.02f)).y);
        open.transform.position += Vector3.up * (benchTop - lowest);

        var stand = new GameObject("OpenTabletStand").transform;
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
        back.name = "Backing";
        back.transform.SetParent(stand, false);
        back.transform.SetPositionAndRotation(rt.position + q * new Vector3(0f, 0f, 0.011f), q);
        back.transform.localScale = new Vector3(w + 0.02f, h + 0.02f, 0.02f);
        back.GetComponent<Renderer>().sharedMaterial = metal;
        Object.DestroyImmediate(back.GetComponent<Collider>());

        // задня стійка: від стільниці до верхнього заднього краю пластини
        Vector3 topBack = rt.position + q * new Vector3(0f, h / 2f + 0.01f, 0.021f);
        float height = topBack.y - benchTop;
        Block("Prop", stand, new Vector3(topBack.x, benchTop + height / 2f, topBack.z + 0.015f), new Vector3(w * 0.8f, height, 0.03f), metal);
    }

    static void Block(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    // Індекс сцени в Build Settings має збігатись у редакторі й у збірці (його обмінюють між собою учасники кімнати),
    // тому Lab6_VR стоїть першою, а збірка для Windows містить тільки її.
    static void PutFirstInBuildSettings()
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != Lab6Path).ToList();
        list.Insert(0, new EditorBuildSettingsScene(Lab6Path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ================= Збірка другої копії =================

    [MenuItem("Labs/Lab 6/Build Windows player")]
    public static void BuildPlayer()
    {
        if (!File.Exists(Lab6Path)) Build();
        CloseSecond();
        try { if (Directory.Exists("Build/Lab6")) Directory.Delete("Build/Lab6", true); }
        catch (System.Exception e) { Debug.LogWarning("[Lab6] Не вдалося очистити Build/Lab6: " + e.Message); }
        var options = new BuildPlayerOptions
        {
            scenes = new[] { Lab6Path },
            locationPathName = PlayerPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[Lab6] Збірка Windows: {report.summary.result}, {report.summary.totalErrors} помилок, {PlayerPath}");
    }

    // ================= Запуск другої копії =================

    [MenuItem("Labs/Lab 6/Run second copy (manual)")]
    static void RunSecond() { Launch(""); }

    [MenuItem("Labs/Lab 6/Run second copy (bot)")]
    static void RunSecondBot() { Launch("-bot -name Bot" + Random.Range(10, 100) + " -quit-after 600"); }

    static void Launch(string extra)
    {
        string exe = Path.GetFullPath(PlayerPath);
        if (!File.Exists(exe))
        {
            Debug.LogWarning("[Lab6] Збірки ще немає, спочатку Labs > Lab 6 > Build Windows player");
            return;
        }
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = exe,
            Arguments = "-screen-fullscreen 0 -screen-width 960 -screen-height 540 " + extra,
            UseShellExecute = false,
        });
        Debug.Log("[Lab6] Запущено другу копію " + extra);
    }

    [MenuItem("Labs/Lab 6/Close second copies")]
    static void CloseSecond()
    {
        int n = 0;
        foreach (var p in System.Diagnostics.Process.GetProcessesByName("VR-Labs-Lab6"))
        {
            try { p.Kill(); n++; } catch (System.Exception) { }
        }
        Debug.Log("[Lab6] Закрито копій: " + n);
    }
}
