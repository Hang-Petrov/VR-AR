using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using Oculus.Interaction.Surfaces;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Меню Labs > Lab 4 > Build VR scene: бере сцену Lab2_VR і перероблює її під відстеження рук:
/// деталі беруться щипком, збираються в монтажні пази, а на панелі стенда є об'ємна кнопка,
/// тумблер (Poke) і слайдер.
/// </summary>
public static class Lab4SceneBuilder
{
    const string Lab2Path = "Assets/Scenes/Lab2_VR.unity";
    const string Lab4Path = "Assets/Scenes/Lab4_VR.unity";
    const string PartPrefabPath = "Assets/Prefabs/PCPart.prefab";

    static readonly string[] PartNames =
    {
        "Материнська плата", "Процесор", "Оперативна пам'ять", "Відеокарта", "Блок живлення"
    };

    static readonly Color[] PartColors =
    {
        new Color(0.2f, 0.55f, 0.35f), new Color(0.75f, 0.75f, 0.8f), new Color(0.25f, 0.45f, 0.85f),
        new Color(0.85f, 0.3f, 0.3f), new Color(0.9f, 0.7f, 0.2f)
    };

    static Font _font;
    static DefaultControls.Resources _res;

    [MenuItem("Labs/Lab 4/Build VR scene")]
    public static void Build()
    {
        EnableHandTracking();

        if (!System.IO.File.Exists(Lab2Path)) Lab2SceneBuilder.Build();
        var scene = EditorSceneManager.OpenScene(Lab2Path, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, Lab4Path);

        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };

        // Прибираємо одиночну зону та деталі зі сцени Lab2: у Lab4 свої пази й кольорові деталі
        foreach (var name in new[] { "SnapZone", "PCPart_1", "PCPart_2", "PCPart_3", "PCPart_4", "PCPart_5" })
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        BuildAssemblyBoard();
        BuildParts(scene);
        BuildControlPanel();

        EditorSceneManager.SaveScene(scene, Lab4Path);
        AddToBuildSettings();
        Debug.Log("[Lab4] Сцену Lab4_VR збудовано і збережено: " + Lab4Path);
    }

    // Режим рук: Controllers and Hands у конфігурації проєкту Meta
    static void EnableHandTracking()
    {
        var config = OVRProjectConfig.CachedProjectConfig;
        config.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersAndHands;
        OVRProjectConfig.CommitProjectConfig(config);
        Debug.Log("[Lab4] Hand Tracking: Controllers and Hands");
    }

    // ---------- Монтажна плата з пазами ----------

    static readonly List<MountSlot> Slots = new List<MountSlot>();

    static void BuildAssemblyBoard()
    {
        Slots.Clear();
        var boardMat = Mat("Lab4_Board", new Color(0.12f, 0.14f, 0.17f));
        var root = new GameObject("AssemblyBoard").transform;
        // підвищена основа на рівні грудей: так зручніше працювати руками (і в шоломі, і в симуляторі)
        Box("Plinth", root, new Vector3(0.9f, 1.0f, 0.6f), new Vector3(1.7f, 0.5f, 0.34f), Mat("Lab4_Plinth", new Color(0.35f, 0.24f, 0.14f)));
        Box("Board", root, new Vector3(0.9f, 1.265f, 0.6f), new Vector3(1.7f, 0.03f, 0.34f), boardMat);
        var ringMat = Mat("Lab4_SlotRing", new Color(0.25f, 0.5f, 0.95f));

        for (int i = 0; i < PartNames.Length; i++)
        {
            var slotGo = new GameObject("Slot_" + PartNames[i]);
            slotGo.transform.SetParent(root, false);
            slotGo.transform.position = new Vector3(0.3f + i * 0.3f, 1.38f, 0.6f);

            var body = slotGo.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var trigger = slotGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.3f, 0.3f, 0.3f);

            var snap = slotGo.AddComponent<SnapInteractable>();
            snap.InjectAllSnapInteractable(body);

            // у паз стає лише деталь із потрібною міткою
            var filter = slotGo.AddComponent<TagSetFilter>();
            filter.InjectOptionalRequireTags(new[] { PartNames[i] });
            snap.InjectOptionalInteractorFilters(new List<IGameObjectFilter> { filter });

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "SlotRing";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(slotGo.transform, false);
            ring.transform.localPosition = new Vector3(0f, -0.097f, 0f);
            ring.transform.localScale = new Vector3(0.26f, 0.012f, 0.26f);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;

            var label = Label("SlotLabel", slotGo.transform, new Vector3(0f, 0.2f, 0f), PartNames[i], 0.0065f, Color.white);

            var slot = slotGo.AddComponent<MountSlot>();
            slot.requiredPart = PartNames[i];
            slot.ring = ring.GetComponent<Renderer>();
            slot.label = label;
            Slots.Add(slot);
        }
    }

    // ---------- Деталі: щипок / обхват долонею, промінь для контролера ----------

    static void BuildParts(UnityEngine.SceneManagement.Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PartPrefabPath);
        Box("PartsRack", null, new Vector3(-0.84f, 1.0f, 0.6f), new Vector3(1.3f, 0.5f, 0.3f), Mat("Lab4_Plinth", new Color(0.35f, 0.24f, 0.14f)));
        for (int i = 0; i < PartNames.Length; i++)
        {
            var part = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            part.name = "PCPart_" + (i + 1);
            part.transform.position = new Vector3(-1.3f + i * 0.23f, 1.37f, 0.6f);
            part.GetComponent<PCPart>().partName = PartNames[i];
            part.GetComponent<Renderer>().sharedMaterial = Mat("Lab4_Part_" + (i + 1), PartColors[i]);

            var tags = part.AddComponent<TagSet>();
            tags.InjectOptionalTags(new List<string> { PartNames[i] });

            QuickActionsAPI.AddGrabInteraction(part);     // HandGrabInteractable: щипок і обхват долонею
            QuickActionsAPI.AddRayGrabInteraction(part);  // те саме променем (контролери, симулятор)

            var grabbable = part.GetComponentInChildren<Grabbable>();
            var body = part.GetComponent<Rigidbody>();
            var snapper = Undo.AddComponent<SnapInteractor>(part);
            snapper.InjectAllSnapInteractor(grabbable, body);
            var so = new SerializedObject(snapper);
            var threshold = so.FindProperty("_distanceThreshold");
            if (threshold != null) threshold.floatValue = 0.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ---------- Панель стенда: кнопка, тумблер, слайдер, вентилятор, монітор ----------

    static void BuildControlPanel()
    {
        var panelMat = Mat("Lab4_Panel", new Color(0.18f, 0.2f, 0.24f));
        var panel = new GameObject("ControlPanel").transform;
        panel.position = new Vector3(1.3f, 1.4f, 1.275f); // передня площина панелі, центр по висоті

        Box("PanelBody", panel, new Vector3(0f, 0f, 0.025f), new Vector3(1.1f, 0.5f, 0.05f), panelMat);
        Box("PanelStand", panel, new Vector3(0f, -0.45f, 0.05f), new Vector3(0.5f, 0.5f, 0.1f), panelMat);

        // Тумблер живлення і кнопка «Перевірити»
        var power = MakeButton("PowerSwitch", panel, new Vector3(-0.45f, 0f, 0f), true,
            new Color(0.8f, 0.2f, 0.2f), new Color(1f, 0.6f, 0.3f), new Color(0.2f, 0.85f, 0.35f));
        Label("PowerLabel", panel, new Vector3(-0.45f, 0.085f, -0.01f), "Живлення", 0.0045f, Color.white);

        var test = MakeButton("TestButton", panel, new Vector3(-0.29f, 0f, 0f), false,
            new Color(0.2f, 0.45f, 0.85f), new Color(0.4f, 0.65f, 1f), new Color(0.2f, 0.85f, 0.35f));
        Label("TestLabel", panel, new Vector3(-0.29f, 0.085f, -0.01f), "Перевірити", 0.0045f, Color.white);

        // Слайдер (uGUI на World Space Canvas), Ray + Poke
        var canvasGo = new GameObject("FanCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(panel, false);
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var crt = canvasGo.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(700f, 260f);
        crt.localScale = Vector3.one * 0.0008f;
        crt.localPosition = new Vector3(0.1f, 0.04f, -0.006f);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 1f);

        var labelGo = new GameObject("FanLabel", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(canvasGo.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.sizeDelta = new Vector2(640f, 70f);
        labelRt.anchoredPosition = new Vector2(0f, 70f);
        var fanLabel = labelGo.GetComponent<Text>();
        fanLabel.font = _font;
        fanLabel.fontSize = 44;
        fanLabel.alignment = TextAnchor.MiddleCenter;
        fanLabel.color = Color.white;
        fanLabel.text = "Вентилятор: 50%";

        var sliderGo = DefaultControls.CreateSlider(_res);
        sliderGo.name = "FanSlider";
        sliderGo.transform.SetParent(canvasGo.transform, false);
        var srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(580f, 60f);
        srt.anchoredPosition = new Vector2(0f, -35f);
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.5f;
        var handle = sliderGo.transform.Find("Handle Slide Area/Handle");
        if (handle != null) handle.GetComponent<RectTransform>().sizeDelta = new Vector2(56f, 80f);

        AddCanvasInteractions(canvasGo, panel);

        // Вентилятор
        var rotor = new GameObject("FanRotor").transform;
        rotor.SetParent(panel, false);
        rotor.localPosition = new Vector3(0.46f, 0f, -0.03f);
        var bladeMat = Mat("Lab4_Blade", new Color(0.85f, 0.87f, 0.9f));
        for (int i = 0; i < 3; i++)
        {
            var blade = Box("Blade" + i, rotor, Vector3.zero, new Vector3(0.17f, 0.04f, 0.01f), bladeMat);
            Object.DestroyImmediate(blade.GetComponent<Collider>());
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
        }

        // Монітор над панеллю
        var screenMat = Mat("Lab4_Screen", new Color(0.05f, 0.08f, 0.12f));
        var screen = Box("Monitor", panel, new Vector3(0f, 0.45f, 0.02f), new Vector3(1.0f, 0.3f, 0.04f), screenMat);
        Object.DestroyImmediate(screen.GetComponent<Collider>());
        var monitorText = Label("MonitorText", panel, new Vector3(0f, 0.45f, -0.005f), "", 0.006f, Color.white);

        // Логіка стенда
        var station = new GameObject("AssemblyStation").AddComponent<AssemblyStation>();
        station.slots = Slots.ToArray();
        station.powerSwitch = power;
        station.testButton = test;
        station.fanSlider = slider;
        station.fanLabel = fanLabel;
        station.fanRotor = rotor;
        station.monitor = monitorText;
        station.monitorScreen = screen.GetComponent<Renderer>();
    }

    static PokeButton3D MakeButton(string name, Transform parent, Vector3 localPos, bool latching,
        Color idle, Color hover, Color active)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.localPosition = localPos;

        var cap = GameObject.CreatePrimitive(latching ? PrimitiveType.Cube : PrimitiveType.Cylinder);
        cap.name = "Cap";
        Object.DestroyImmediate(cap.GetComponent<Collider>());
        cap.transform.SetParent(root, false);
        if (latching)
        {
            cap.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            cap.transform.localScale = new Vector3(0.09f, 0.06f, 0.04f);
        }
        else
        {
            cap.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cap.transform.localScale = new Vector3(0.09f, 0.02f, 0.09f);
        }
        cap.GetComponent<Renderer>().sharedMaterial = Mat("Lab4_" + name, idle);

        // Поверхня натискання: площина по передній грані кнопки, нормаль у бік користувача (-Z)
        var surface = new GameObject("Surface");
        surface.transform.SetParent(root, false);
        surface.transform.localPosition = new Vector3(0f, 0f, -0.04f);
        var plane = surface.AddComponent<PlaneSurface>();
        plane.InjectAllPlaneSurface(PlaneSurface.NormalFacing.Backward, false);
        var clipper = surface.AddComponent<BoundsClipper>();
        clipper.Position = Vector3.zero;
        clipper.Size = new Vector3(0.1f, 0.1f, 1f);
        var clipped = surface.AddComponent<ClippedPlaneSurface>();
        clipped.InjectAllClippedPlaneSurface(plane, new List<IBoundsClipper> { clipper });

        var poke = root.gameObject.AddComponent<PokeInteractable>();
        poke.InjectAllPokeInteractable(clipped);

        var button = root.gameObject.AddComponent<PokeButton3D>();
        button.interactable = poke;
        button.cap = cap.transform;
        button.capRenderer = cap.GetComponent<Renderer>();
        button.latching = latching;
        button.idleColor = idle;
        button.hoverColor = hover;
        button.activeColor = active;
        return button;
    }

    static void AddCanvasInteractions(GameObject canvas, Transform newParent)
    {
        var created = new List<GameObject>();
        created.AddRange(QuickActionsAPI.AddRayCanvasInteraction(canvas));
        created.AddRange(QuickActionsAPI.AddPokeCanvasInteraction(canvas));
        foreach (var go in created)
        {
            if (go == null || go == canvas) continue;
            if (go.transform.parent == null && newParent != null && newParent != go.transform)
                go.transform.SetParent(newParent, true);
        }
        Debug.Log($"[Lab4] {canvas.name}: Ray + Poke, створено об'єктів {created.Count}");
    }

    // ---------- Допоміжні ----------

    static TextMesh Label(string name, Transform parent, Vector3 localPos, string text, float charSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.font = _font;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.text = text;
        go.GetComponent<MeshRenderer>().sharedMaterial = _font.material;
        return tm;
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
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes) if (s.path == Lab4Path) return;
        scenes.Add(new EditorBuildSettingsScene(Lab4Path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
