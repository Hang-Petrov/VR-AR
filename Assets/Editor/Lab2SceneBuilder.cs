using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Меню Labs > Lab 2 > Build VR scene: збирає сцену Lab2_VR (Meta XR Interaction SDK):
/// камера-рига з контролерами, телепорт, хват деталей, зона фіксації (Snap Zone).
/// </summary>
public static class Lab2SceneBuilder
{
    const string PartPrefabPath = "Assets/Prefabs/PCPart.prefab";
    const string ScenePath = "Assets/Scenes/Lab2_VR.unity";

    static readonly string[] PartNames =
    {
        "Материнська плата", "Процесор", "Оперативна пам'ять", "Відеокарта", "Блок живлення"
    };

    [MenuItem("Labs/Lab 2/Build VR scene")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material floorMat = Mat("Lab2_Floor", new Color(0.55f, 0.57f, 0.62f));
        Material wallMat = Mat("Lab2_Wall", new Color(0.86f, 0.84f, 0.78f));
        Material woodMat = Mat("Lab2_Wood", new Color(0.55f, 0.36f, 0.2f));
        Material legMat = Mat("Lab2_Metal", new Color(0.25f, 0.27f, 0.3f));
        Material zoneMat = Mat("Lab2_Zone", new Color(0.2f, 0.45f, 0.95f));

        // Світло
        var sun = new GameObject("Directional Light");
        var sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.intensity = 1.1f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var lamp = new GameObject("RoomLamp");
        var lampLight = lamp.AddComponent<Light>();
        lampLight.type = LightType.Point;
        lampLight.range = 10f;
        lampLight.intensity = 1.2f;
        lamp.transform.position = new Vector3(0f, 2.6f, 1f);

        // Кімната 8 x 8 м
        var room = new GameObject("Room").transform;
        Box("Floor", room, new Vector3(0f, -0.05f, 1f), new Vector3(8f, 0.1f, 8f), floorMat);
        Box("Wall_Back", room, new Vector3(0f, 1.5f, 5f), new Vector3(8f, 3f, 0.1f), wallMat);
        Box("Wall_Front", room, new Vector3(0f, 1.5f, -3f), new Vector3(8f, 3f, 0.1f), wallMat);
        Box("Wall_Left", room, new Vector3(-4f, 1.5f, 1f), new Vector3(0.1f, 3f, 8f), wallMat);
        Box("Wall_Right", room, new Vector3(4f, 1.5f, 1f), new Vector3(0.1f, 3f, 8f), wallMat);

        // Робочий стіл (стільниця на висоті 0.8 м)
        var table = new GameObject("WorkTable").transform;
        table.position = new Vector3(0f, 0f, 0.9f);
        Box("TableTop", table, new Vector3(0f, 0.77f, 0f), new Vector3(1.8f, 0.06f, 0.9f), woodMat);
        foreach (float sx in new[] { -0.85f, 0.85f })
            foreach (float sz in new[] { -0.4f, 0.4f })
                Box("TableLeg", table, new Vector3(sx, 0.37f, sz), new Vector3(0.06f, 0.74f, 0.06f), legMat);

        // VR-рига: OVRCameraRig + інтеракційний риг (руки, контролери, інтерактори, локомоція)
        GameObject rig = BuildRig();
        if (rig != null) rig.transform.root.position = new Vector3(0f, 0f, -0.5f);

        // Телепорт: підлога стає телепорт-зоною (Plane)
        var floor = room.Find("Floor").gameObject;
        List<GameObject> tp = QuickActionsAPI.AddTeleportInteraction(floor, TeleportSurfaceType.Plane);
        Debug.Log($"[Lab2] Телепорт на підлозі: створено об'єктів {tp.Count}");

        // Зона фіксації (Snap Zone) на столі
        var zone = new GameObject("SnapZone");
        zone.transform.position = new Vector3(0.55f, 0.93f, 0.9f);
        var zoneBody = zone.AddComponent<Rigidbody>();
        zoneBody.isKinematic = true;
        zoneBody.useGravity = false;
        var zoneCollider = zone.AddComponent<BoxCollider>();
        zoneCollider.isTrigger = true;
        zoneCollider.size = new Vector3(0.35f, 0.35f, 0.35f);
        var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "ZoneMarker";
        Object.DestroyImmediate(marker.GetComponent<Collider>());
        marker.transform.SetParent(zone.transform, false);
        marker.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        marker.transform.localScale = new Vector3(0.3f, 0.02f, 0.3f);
        marker.GetComponent<Renderer>().sharedMaterial = zoneMat;
        var assemblyZone = zone.AddComponent<AssemblyZone>();
        assemblyZone.markerRenderer = marker.GetComponent<Renderer>();
        var snapZone = zone.AddComponent<SnapInteractable>();
        snapZone.InjectAllSnapInteractable(zoneBody);

        // Деталі: префаб PCPart + хват (Quick Action) + SnapInteractor
        var partPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PartPrefabPath);
        for (int i = 0; i < PartNames.Length; i++)
        {
            var part = (GameObject)PrefabUtility.InstantiatePrefab(partPrefab, scene);
            part.name = "PCPart_" + (i + 1);
            part.transform.position = new Vector3(-0.6f + i * 0.25f, 0.9f, 0.7f);
            var pc = part.GetComponent<PCPart>();
            if (pc != null) pc.partName = PartNames[i];

            QuickActionsAPI.AddGrabInteraction(part);
            QuickActionsAPI.AddRayGrabInteraction(part); // захват променем: наводимо і тиснемо тригер

            var grabbable = part.GetComponentInChildren<Grabbable>();
            var body = part.GetComponent<Rigidbody>();
            var snapper = Undo.AddComponent<SnapInteractor>(part);
            snapper.InjectAllSnapInteractor(grabbable, body);
            var so = new SerializedObject(snapper);
            var threshold = so.FindProperty("_distanceThreshold");
            if (threshold != null) threshold.floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Directory(ScenePath);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Debug.Log("[Lab2] Сцену Lab2_VR збудовано і збережено: " + ScenePath);
    }

    // Штатний майстер Meta (internal) викликаємо через reflection:
    // створює OVRCameraRig і додає під нього OVRComprehensiveInteractionRig.
    static GameObject BuildRig()
    {
        var wizardType = System.Type.GetType(
            "Oculus.Interaction.OVR.Editor.QuickActions.OVRComprehensiveInteractionRigWizard, Oculus.Interaction.OVR.Editor");
        if (wizardType == null)
        {
            Debug.LogError("[Lab2] Не знайдено OVRComprehensiveInteractionRigWizard");
            return null;
        }
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var wizard = ScriptableObject.CreateInstance(wizardType);
        var editable = wizardType.GetField("_generateAsEditableCopy", F);
        if (editable != null) editable.SetValue(wizard, false);
        wizardType.GetMethod("CreateMissingCameraRig", F).Invoke(wizard, null);
        var rig = (GameObject)wizardType.GetMethod("CreateInteractionRig", F).Invoke(wizard, null);
        Object.DestroyImmediate(wizard);
        return rig;
    }

    static void Directory(string path)
    {
        string dir = System.IO.Path.GetDirectoryName(path);
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
    }

    static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes) if (s.path == ScenePath) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Directory(path);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
