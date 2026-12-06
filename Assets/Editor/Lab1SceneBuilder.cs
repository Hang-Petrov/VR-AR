using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Збирає сцену лаб. 1 (цех/клас збірки ПК), префаб PCPart і матеріали одним кліком.</summary>
public static class Lab1SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Lab1_Workshop.unity";
    const string PrefabPath = "Assets/Prefabs/PCPart.prefab";
    const string MatDir = "Assets/Materials";

    [MenuItem("Labs/Lab 1/Build workshop scene")]
    public static void Build()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(MatDir);
        EnsureFolder("Assets/Scenes");

        // --- матеріали ---
        Material floorMat = Mat("Floor", new Color(0.55f, 0.55f, 0.58f));
        Material wallMat = Mat("Wall", new Color(0.86f, 0.84f, 0.78f));
        Material woodMat = Mat("Wood", new Color(0.55f, 0.36f, 0.2f));
        Material metalMat = Mat("Metal", new Color(0.35f, 0.38f, 0.42f));
        Material crateMat = Mat("Crate", new Color(0.7f, 0.5f, 0.25f));
        Material zoneMat = Mat("ZoneMarker", new Color(0.2f, 0.45f, 0.95f));
        Material partMat = Mat("PartDefault", new Color(0.8f, 0.8f, 0.8f));

        // --- префаб PCPart ---
        GameObject prefab = CreatePartPrefab(partMat);

        // --- нова сцена ---
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);

        // освітлення
        var sun = new GameObject("Directional Light");
        var sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.intensity = 1.1f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var lamp = new GameObject("TableLamp");
        var lampLight = lamp.AddComponent<Light>();
        lampLight.type = LightType.Point;
        lampLight.range = 6f;
        lampLight.intensity = 3f;
        lamp.transform.position = new Vector3(0f, 2.4f, 1.5f);

        // приміщення 10 x 8 м
        Transform room = new GameObject("Room").transform;
        Prim(PrimitiveType.Cube, "Floor", new Vector3(0, -0.05f, 0), new Vector3(10f, 0.1f, 8f), floorMat, room);
        Prim(PrimitiveType.Cube, "Wall_North", new Vector3(0, 1.5f, 4.05f), new Vector3(10.2f, 3f, 0.1f), wallMat, room);
        Prim(PrimitiveType.Cube, "Wall_South", new Vector3(0, 1.5f, -4.05f), new Vector3(10.2f, 3f, 0.1f), wallMat, room);
        Prim(PrimitiveType.Cube, "Wall_West", new Vector3(-5.05f, 1.5f, 0), new Vector3(0.1f, 3f, 8.2f), wallMat, room);
        Prim(PrimitiveType.Cube, "Wall_East", new Vector3(5.05f, 1.5f, 0), new Vector3(0.1f, 3f, 8.2f), wallMat, room);

        // робочий стіл (стільниця на висоті 0.81 м)
        Transform table = new GameObject("WorkTable").transform;
        Prim(PrimitiveType.Cube, "TableTop", new Vector3(0, 0.78f, 1.5f), new Vector3(3.4f, 0.06f, 1.2f), woodMat, table);
        foreach (float x in new[] { -1.6f, 1.6f })
            foreach (float z in new[] { 0.95f, 2.05f })
                Prim(PrimitiveType.Cube, "TableLeg", new Vector3(x, 0.375f, z), new Vector3(0.08f, 0.75f, 0.08f), metalMat, table);

        // стенд (полиця біля східної стіни)
        Transform stand = new GameObject("TestStand").transform;
        Prim(PrimitiveType.Cube, "StandBase", new Vector3(4.2f, 0.5f, -1.5f), new Vector3(1.2f, 1.0f, 0.7f), metalMat, stand);
        Prim(PrimitiveType.Cube, "StandShelf", new Vector3(4.2f, 1.45f, -1.5f), new Vector3(1.2f, 0.06f, 0.7f), metalMat, stand);

        // перешкоди (статичні ящики) та динамічний ящик
        Prim(PrimitiveType.Cube, "Crate_1", new Vector3(-2.5f, 0.3f, -1.2f), new Vector3(0.6f, 0.6f, 0.6f), crateMat, null);
        Prim(PrimitiveType.Cube, "Crate_2", new Vector3(-3.3f, 0.3f, -1.8f), new Vector3(0.6f, 0.6f, 0.6f), crateMat, null);
        var heavy = Prim(PrimitiveType.Cube, "Crate_Dynamic", new Vector3(-1.5f, 0.3f, -2.5f), new Vector3(0.6f, 0.6f, 0.6f), crateMat, null);
        var heavyRb = heavy.AddComponent<Rigidbody>();
        heavyRb.mass = 8f;

        // деталі ПК на столі та на стенді (екземпляри префаба PCPart)
        SpawnPart(prefab, "Материнська плата", new Vector3(-1.1f, 0.84f, 1.5f), new Vector3(0.5f, 0.04f, 0.4f), new Color(0.1f, 0.5f, 0.2f));
        SpawnPart(prefab, "Процесор", new Vector3(-0.45f, 0.84f, 1.35f), new Vector3(0.1f, 0.03f, 0.1f), new Color(0.75f, 0.75f, 0.78f));
        SpawnPart(prefab, "Оперативна пам'ять", new Vector3(-0.15f, 0.85f, 1.35f), new Vector3(0.2f, 0.05f, 0.03f), new Color(0.2f, 0.4f, 0.9f));
        SpawnPart(prefab, "Відеокарта", new Vector3(0.4f, 0.86f, 1.55f), new Vector3(0.45f, 0.06f, 0.15f), new Color(0.12f, 0.12f, 0.14f));
        SpawnPart(prefab, "Блок живлення", new Vector3(4.2f, 1.58f, -1.5f), new Vector3(0.3f, 0.15f, 0.2f), new Color(0.3f, 0.3f, 0.32f));
        var dropCube = SpawnPart(prefab, "Тестовий куб (падіння)", new Vector3(-0.4f, 3.2f, -0.3f), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.9f, 0.25f, 0.2f));
        dropCube.name = "GravityTestCube";

        // зона збірки (тригер) на правому краї столу
        var zone = new GameObject("AssemblyZone");
        zone.transform.position = new Vector3(1.1f, 1.0f, 1.5f);
        var zoneCol = zone.AddComponent<BoxCollider>();
        zoneCol.size = new Vector3(0.6f, 0.4f, 0.6f);
        zoneCol.isTrigger = true;
        var marker = Prim(PrimitiveType.Cube, "ZoneMarker", Vector3.zero, new Vector3(0.6f, 0.02f, 0.6f), zoneMat, zone.transform);
        marker.transform.localPosition = new Vector3(0f, -0.19f, 0f);
        marker.transform.localScale = new Vector3(0.6f, 0.02f, 0.6f);
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        var zoneScript = zone.AddComponent<AssemblyZone>();
        zoneScript.markerRenderer = marker.GetComponent<Renderer>();

        // гравець + камера
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.05f, -2.5f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();
        var pc = player.AddComponent<PlayerController>();
        pc.cameraTransform = camGo.transform;
        pc.partPrefab = prefab;

        // HUD
        var hud = new GameObject("Lab1Hud").AddComponent<Lab1Hud>();
        hud.zone = zoneScript;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[Labs] Lab 1 scene built: " + ScenePath);
    }

    static GameObject CreatePartPrefab(Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "PCPart";
        go.transform.localScale = Vector3.one * 0.2f;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 0.5f;
        go.AddComponent<PCPart>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject SpawnPart(GameObject prefab, string partName, Vector3 pos, Vector3 scale, Color color)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = partName;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<PCPart>().partName = partName;
        go.GetComponent<Renderer>().sharedMaterial = Mat("Part_" + Sanitize(partName), color);
        return go;
    }

    static string Sanitize(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
        return sb.ToString();
    }

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
