using System.Collections.Generic;
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using Oculus.Interaction.Surfaces;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Меню Labs > Lab 4 > Build VR scene: бере сцену Lab3_VR (планшет і форми лишаються) і перероблює її під руки:
/// верстак із відкритим корпусом ПК, деталі (плата, процесор, RAM, відеокарта, БЖ) беруться щипком або долонею
/// і ставляться в пази за логікою справжнього ПК. Праворуч консоль: тумблер, об'ємна кнопка і слайдер (Poke).
/// </summary>
public static class Lab4SceneBuilder
{
    const string Lab3Path = "Assets/Scenes/Lab3_VR.unity";
    const string Lab4Path = "Assets/Scenes/Lab4_VR.unity";
    const string PartPrefabPath = "Assets/Prefabs/PCPart.prefab";

    // Висота стільниці: руки в симуляторі тримаються на ~1.4 м, тому верстак високий, «стоячий»
    const float BenchTop = 1.30f;
    const float TrayTop = BenchTop + 0.04f;

    class PartDef
    {
        public string name, shortName;
        public Vector3 size;          // габарити деталі (м)
        public Vector3 trayPos;       // де лежить на лотку (центр)
        public Vector3 seatPos;       // де стоїть у пазі (центр)
        public Color body, accent;
    }

    // Материнська плата стоїть на стійках у корпусі, процесор/RAM/відеокарта ставляться на неї, БЖ у відсік
    static readonly Vector3 Mobo = new Vector3(0.17f, TrayTop + 0.036f, 0.90f);

    static readonly PartDef[] Defs =
    {
        new PartDef { name = "Материнська плата", shortName = "Мат. плата", size = new Vector3(0.30f, 0.012f, 0.30f),
            trayPos = new Vector3(-0.95f, TrayTop + 0.007f, 0.98f), seatPos = Mobo,
            body = new Color(0.08f, 0.38f, 0.22f), accent = new Color(0.2f, 0.75f, 0.4f) },
        new PartDef { name = "Процесор", shortName = "CPU", size = new Vector3(0.06f, 0.012f, 0.06f),
            trayPos = new Vector3(-0.48f, TrayTop + 0.007f, 0.74f), seatPos = Mobo + new Vector3(-0.07f, 0.016f, 0.075f),
            body = new Color(0.15f, 0.4f, 0.28f), accent = new Color(0.8f, 0.82f, 0.86f) },
        new PartDef { name = "Оперативна пам'ять", shortName = "RAM", size = new Vector3(0.14f, 0.014f, 0.04f),
            trayPos = new Vector3(-0.62f, TrayTop + 0.008f, 0.74f), seatPos = Mobo + new Vector3(0.07f, 0.017f, 0.10f),
            body = new Color(0.12f, 0.12f, 0.16f), accent = new Color(0.25f, 0.5f, 0.95f) },
        new PartDef { name = "Відеокарта", shortName = "GPU", size = new Vector3(0.26f, 0.04f, 0.09f),
            trayPos = new Vector3(-0.88f, TrayTop + 0.021f, 0.72f), seatPos = Mobo + new Vector3(0f, 0.030f, -0.07f),
            body = new Color(0.12f, 0.12f, 0.14f), accent = new Color(0.9f, 0.25f, 0.25f) },
        new PartDef { name = "Блок живлення", shortName = "БЖ", size = new Vector3(0.16f, 0.09f, 0.20f),
            trayPos = new Vector3(-0.58f, TrayTop + 0.046f, 1.02f), seatPos = new Vector3(-0.19f, TrayTop + 0.046f, 1.08f),
            body = new Color(0.16f, 0.16f, 0.18f), accent = new Color(0.95f, 0.75f, 0.2f) },
    };

    static Font _font;
    static DefaultControls.Resources _res;
    static readonly Dictionary<string, PartInfo> Infos = new Dictionary<string, PartInfo>();

    [MenuItem("Labs/Lab 4/Build VR scene")]
    public static void Build()
    {
        EnableHandTracking();

        if (!System.IO.File.Exists(Lab3Path)) Lab3SceneBuilder.Build();
        var scene = EditorSceneManager.OpenScene(Lab3Path, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, Lab4Path);

        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
        };

        // Тексти карток деталей беремо з Lab3 (PartInfo), перш ніж прибрати старі деталі
        Infos.Clear();
        foreach (var info in Object.FindObjectsByType<PartInfo>(FindObjectsSortMode.None))
            Infos[info.title] = info;
        var saved = Infos.ToDictionary(kv => kv.Key, kv => new[] { kv.Value.title, kv.Value.description, kv.Value.specs });
        Infos.Clear();

        // Прибираємо з Lab3 те, що замінюється: зона, старі деталі, старий стіл
        foreach (var name in new[] { "SnapZone", "PCPart_1", "PCPart_2", "PCPart_3", "PCPart_4", "PCPart_5", "WorkTable" })
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        BuildRoomDecor();
        BuildWorkbench();
        BuildCase();
        BuildAssemblyBoard();
        BuildParts(scene, saved);
        BuildControlPanel();
        PlaceExistingObjects();

        EditorSceneManager.MarkSceneDirty(scene);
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

    // ---------- Оточення, верстак, корпус ----------

    static void BuildRoomDecor()
    {
        // гумовий килимок перед верстаком і прожектор над ним
        var mat = Mat("Lab4_FloorMat", new Color(0.09f, 0.1f, 0.12f));
        var rug = Box("FloorMat", null, new Vector3(0.175f, 0.006f, 0.35f), new Vector3(3.4f, 0.012f, 1.7f), mat);
        Object.DestroyImmediate(rug.GetComponent<Collider>());

        var spot = new GameObject("BenchLight");
        var light = spot.AddComponent<Light>();
        light.type = LightType.Spot;
        light.intensity = 3.2f;
        light.range = 5f;
        light.spotAngle = 100f;
        spot.transform.position = new Vector3(0.2f, 2.5f, 0.6f);
        spot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    static void BuildWorkbench()
    {
        var wood = Mat("Lab4_BenchWood", new Color(0.52f, 0.36f, 0.22f));
        var metal = Mat("Lab4_BenchMetal", new Color(0.2f, 0.22f, 0.26f));
        var root = new GameObject("Workbench").transform;

        const float cx = 0.175f, cz = 0.95f, w = 2.95f, d = 0.8f;
        Box("BenchTop", root, new Vector3(cx, BenchTop - 0.03f, cz), new Vector3(w, 0.06f, d), wood);
        Box("BenchEdgeFront", root, new Vector3(cx, BenchTop - 0.08f, cz - d / 2f + 0.02f), new Vector3(w - 0.1f, 0.06f, 0.04f), metal);
        Box("BenchEdgeBack", root, new Vector3(cx, BenchTop - 0.08f, cz + d / 2f - 0.02f), new Vector3(w - 0.1f, 0.06f, 0.04f), metal);
        float legH = BenchTop - 0.06f;
        foreach (float sx in new[] { cx - w / 2f + 0.07f, cx + w / 2f - 0.07f })
            foreach (float sz in new[] { cz - d / 2f + 0.07f, cz + d / 2f - 0.07f })
                Box("BenchLeg", root, new Vector3(sx, legH / 2f, sz), new Vector3(0.07f, legH, 0.07f), metal);
        Box("BenchShelf", root, new Vector3(cx, 0.32f, cz), new Vector3(w - 0.2f, 0.035f, d - 0.15f), wood);
    }

    static void BuildCase()
    {
        var mat = Mat("Lab4_Case", new Color(0.11f, 0.12f, 0.14f));
        var tray = Mat("Lab4_Tray", new Color(0.18f, 0.2f, 0.24f));
        var root = new GameObject("PCCase").transform;

        // відкритий корпус: піддон, три борти, відкритий бік до користувача
        const float cx = 0.05f, cz = 0.925f;
        Box("CaseTray", root, new Vector3(cx, BenchTop + 0.02f, cz), new Vector3(0.70f, 0.04f, 0.55f), mat);
        Box("CaseBack", root, new Vector3(cx, TrayTop + 0.06f, cz + 0.265f), new Vector3(0.70f, 0.12f, 0.02f), mat);
        Box("CaseLeft", root, new Vector3(cx - 0.34f, TrayTop + 0.06f, cz), new Vector3(0.02f, 0.12f, 0.55f), mat);
        Box("CaseRight", root, new Vector3(cx + 0.34f, TrayTop + 0.06f, cz), new Vector3(0.02f, 0.12f, 0.55f), mat);
        // стійки під материнську плату
        var metal = Mat("Lab4_BenchMetal", new Color(0.2f, 0.22f, 0.26f));
        foreach (float dx in new[] { -0.12f, 0.12f })
            foreach (float dz in new[] { -0.12f, 0.12f })
            {
                var post = Cyl("Standoff", root, new Vector3(Mobo.x + dx, TrayTop + 0.015f, Mobo.z + dz), 0.012f, 0.03f, metal);
                Object.DestroyImmediate(post.GetComponent<Collider>());
            }

        // лоток із деталями ліворуч від корпусу
        Box("PartsTray", root, new Vector3(-0.775f, BenchTop + 0.02f, cz), new Vector3(0.75f, 0.04f, 0.55f), tray);
        Box("TrayBack", root, new Vector3(-0.775f, TrayTop + 0.02f, cz + 0.265f), new Vector3(0.75f, 0.04f, 0.02f), tray);
    }

    // ---------- Монтажні пази ----------

    static readonly List<MountSlot> Slots = new List<MountSlot>();

    static void BuildAssemblyBoard()
    {
        Slots.Clear();
        var root = new GameObject("AssemblyBoard").transform;
        var ringMat = UnlitMat("Lab4_SlotRing", new Color(0.25f, 0.5f, 0.95f));

        for (int i = 0; i < Defs.Length; i++)
        {
            var def = Defs[i];
            var slotGo = new GameObject("Slot_" + def.name);
            slotGo.transform.SetParent(root, false);
            slotGo.transform.position = def.seatPos;

            var body = slotGo.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var trigger = slotGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            bool isBase = i == 0;
            // плата займає тонкий шар, щоб деталі над нею не потрапляли в її тригер
            trigger.size = isBase ? new Vector3(def.size.x + 0.03f, 0.018f, def.size.z + 0.03f)
                                  : def.size + new Vector3(0.03f, 0.03f, 0.03f);

            var snap = slotGo.AddComponent<SnapInteractable>();
            snap.InjectAllSnapInteractable(body);

            // приймає лише потрібну деталь; процесор, RAM і відеокарта ще й лише після материнської плати
            var filter = slotGo.AddComponent<TagSetFilter>();
            filter.InjectOptionalRequireTags(new[] { def.name });
            var gate = slotGo.AddComponent<SlotGate>();
            snap.InjectOptionalInteractorFilters(new List<IGameObjectFilter> { filter, gate });

            // контур-«відбиток» деталі: підсвічується при наближенні, зеленіє після встановлення
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ring.name = "SlotRing";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(slotGo.transform, false);
            ring.transform.localPosition = new Vector3(0f, -def.size.y / 2f + 0.002f, 0f);
            ring.transform.localScale = new Vector3(def.size.x + 0.03f, 0.002f, def.size.z + 0.03f);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;

            // підпис лежить на платі / піддоні поруч із відбитком (текст на поверхні, читається з боку користувача)
            float labelWorldY = (i >= 1 && i <= 3) ? Mobo.y + 0.0075f : TrayTop + 0.002f;
            float labelWorldZ;
            if (i == 1 || i == 2) labelWorldZ = Mobo.z + 0.142f;      // задній край плати
            else if (i == 3) labelWorldZ = Mobo.z - 0.141f;           // передній край плати
            else labelWorldZ = def.seatPos.z - (def.size.z / 2f + 0.03f); // перед відбитком на піддоні
            var labelPos = new Vector3(0f, labelWorldY - def.seatPos.y, labelWorldZ - def.seatPos.z);
            var label = Label("SlotLabel", slotGo.transform, labelPos, def.shortName, 0.0032f, Color.white);
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var slot = slotGo.AddComponent<MountSlot>();
            slot.requiredPart = def.name;
            slot.shortName = def.shortName;
            slot.ring = ring.GetComponent<Renderer>();
            slot.label = label;
            if (i >= 1 && i <= 3) { slot.requires = Slots[0]; gate.requires = Slots[0]; }
            Slots.Add(slot);
        }
    }

    // ---------- Деталі ----------

    static void BuildParts(UnityEngine.SceneManagement.Scene scene, Dictionary<string, string[]> texts)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PartPrefabPath);
        for (int i = 0; i < Defs.Length; i++)
        {
            var def = Defs[i];
            var part = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            part.name = "PCPart_" + (i + 1);
            part.transform.position = def.trayPos;
            part.transform.rotation = Quaternion.identity;
            part.transform.localScale = Vector3.one;
            part.GetComponent<PCPart>().partName = def.name;

            // власний вигляд: корінь лишається фізичним тілом, куб-заготовку ховаємо
            var rootRenderer = part.GetComponent<MeshRenderer>();
            if (rootRenderer != null) rootRenderer.enabled = false;
            var box = part.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(def.size.x, Mathf.Max(def.size.y, 0.02f), def.size.z);
            BuildPartLook(part.transform, i, def);

            var tags = part.AddComponent<TagSet>();
            tags.InjectOptionalTags(new List<string> { def.name });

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

            WireCard(part, texts);
        }
    }

    // Зовнішній вигляд деталей зі звичайних примітивів
    static void BuildPartLook(Transform part, int index, PartDef def)
    {
        var bodyMat = Mat("Lab4_PartBody_" + index, def.body);
        var accentMat = Mat("Lab4_PartAccent_" + index, def.accent);
        var dark = Mat("Lab4_PartDark", new Color(0.05f, 0.05f, 0.06f));
        var silver = Mat("Lab4_PartSilver", new Color(0.78f, 0.8f, 0.84f));
        var gold = Mat("Lab4_PartGold", new Color(0.85f, 0.68f, 0.25f));
        float top = def.size.y / 2f;

        Visual(Box("Body", part, Vector3.zero, def.size, bodyMat));

        switch (index)
        {
            case 0: // материнська плата: сокет, слот RAM, слот PCIe, радіатор, конденсатори
                Visual(Box("Socket", part, new Vector3(-0.07f, top + 0.002f, 0.075f), new Vector3(0.07f, 0.004f, 0.07f), dark));
                Visual(Box("RamSlot", part, new Vector3(0.07f, top + 0.002f, 0.10f), new Vector3(0.15f, 0.004f, 0.045f), dark));
                Visual(Box("PcieSlot", part, new Vector3(0f, top + 0.002f, -0.07f), new Vector3(0.22f, 0.004f, 0.02f), dark));
                Visual(Box("Heatsink", part, new Vector3(-0.12f, top + 0.01f, 0.12f), new Vector3(0.05f, 0.02f, 0.04f), silver));
                for (int k = 0; k < 4; k++)
                    Visual(Cyl("Capacitor", part, new Vector3(0.125f, top + 0.0075f, -0.1f + k * 0.04f), 0.012f, 0.015f, accentMat));
                Visual(Box("PortBlock", part, new Vector3(-0.13f, top + 0.012f, -0.04f), new Vector3(0.035f, 0.024f, 0.06f), silver));
                Visual(Box("PcieSlotEdge", part, new Vector3(0f, top + 0.0045f, -0.085f), new Vector3(0.22f, 0.002f, 0.004f), gold));
                break;
            case 1: // процесор: кришка-тепловідвід
                Visual(Box("Heatspreader", part, new Vector3(0f, top + 0.002f, 0f), new Vector3(0.048f, 0.004f, 0.048f), silver));
                break;
            case 2: // RAM: чипи й контактна доріжка
                for (int k = 0; k < 4; k++)
                    Visual(Box("Chip", part, new Vector3(-0.045f + k * 0.03f, top + 0.003f, 0f), new Vector3(0.022f, 0.006f, 0.03f), dark));
                Visual(Box("Contacts", part, new Vector3(0f, -top + 0.0015f, -0.0185f), new Vector3(0.13f, 0.003f, 0.004f), gold));
                Visual(Box("Stripe", part, new Vector3(0f, top + 0.0005f, 0.0175f), new Vector3(0.14f, 0.001f, 0.005f), accentMat));
                break;
            case 3: // відеокарта: два вентилятори й червона смуга
                foreach (float fx in new[] { -0.075f, 0.075f })
                {
                    Visual(Cyl("Fan", part, new Vector3(fx, top + 0.002f, 0f), 0.065f, 0.004f, dark));
                    Visual(Cyl("FanHub", part, new Vector3(fx, top + 0.0045f, 0f), 0.02f, 0.003f, silver));
                }
                Visual(Box("Stripe", part, new Vector3(0f, top + 0.001f, -0.037f), new Vector3(0.26f, 0.002f, 0.008f), accentMat));
                Visual(Box("Bracket", part, new Vector3(-0.1325f, 0f, 0f), new Vector3(0.005f, 0.07f, 0.09f), silver));
                break;
            case 4: // блок живлення: вентилятор, жовта смуга, вимикач
                Visual(Cyl("Fan", part, new Vector3(0f, top + 0.002f, 0.01f), 0.12f, 0.004f, dark));
                Visual(Cyl("FanHub", part, new Vector3(0f, top + 0.0045f, 0.01f), 0.03f, 0.003f, silver));
                Visual(Box("Stripe", part, new Vector3(0f, top - 0.012f, -0.0975f), new Vector3(0.16f, 0.02f, 0.005f), accentMat));
                Visual(Box("Switch", part, new Vector3(0.081f, 0.01f, 0.05f), new Vector3(0.004f, 0.025f, 0.02f), dark));
                break;
        }

        // підпис на верхній грані (білий на темному, темний на світлому)
        float labelY = top + (index == 0 ? 0.0062f : index == 4 ? 0.0075f : index == 3 ? 0.0065f : index == 2 ? 0.0075f : 0.0062f);
        Color labelColor = (index == 1) ? new Color(0.1f, 0.1f, 0.12f) : Color.white;
        Vector3 labelPos = new Vector3(0f, labelY, index == 0 ? -0.01f : index == 4 ? -0.06f : index == 2 ? -0.003f : 0f);
        if (index == 3) labelPos = new Vector3(0f, labelY, 0f);
        var tm = Label("PartLabel", part, labelPos, def.shortName, index == 0 ? 0.0045f : 0.0032f, labelColor);
        tm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    static void Visual(GameObject go)
    {
        var c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
    }

    // Картка з описом при наведенні (як у Lab 3)
    static void WireCard(GameObject part, Dictionary<string, string[]> texts)
    {
        var pc = part.GetComponent<PCPart>();
        if (!texts.TryGetValue(pc.partName, out var t)) return;
        var info = part.AddComponent<PartInfo>();
        info.title = t[0];
        info.description = t[1];
        info.specs = t[2];
        var relay = part.AddComponent<PartHoverRelay>();

        foreach (var view in part.GetComponentsInChildren<MonoBehaviour>(true).OfType<IInteractableView>().ToList())
        {
            var host = ((MonoBehaviour)view).gameObject;
            var wrapper = host.AddComponent<InteractableUnityEventWrapper>();
            wrapper.InjectAllInteractableUnityEventWrapper(view);
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(InteractableUnityEventWrapper).GetField("_whenHover", F).SetValue(wrapper, new UnityEvent());
            typeof(InteractableUnityEventWrapper).GetField("_whenUnhover", F).SetValue(wrapper, new UnityEvent());
            UnityEventTools.AddPersistentListener(wrapper.WhenHover, relay.OnHover);
            UnityEventTools.AddPersistentListener(wrapper.WhenUnhover, relay.OnUnhover);
            EditorUtility.SetDirty(wrapper);
        }
    }

    // Елементи Lab3, які лишаються: стартова позиція гравця, кнопка «Планшет»
    static void PlaceExistingObjects()
    {
        var rig = Object.FindFirstObjectByType<OVRCameraRig>();
        if (rig != null) rig.transform.root.position = new Vector3(-0.25f, 0f, -0.4f);

        var open = GameObject.Find("OpenTabletCanvas");
        if (open != null)
        {
            open.transform.position = new Vector3(0.64f, TrayTop + 0.005f, 0.62f);
            open.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
        }
    }

    // ---------- Панель стенда: кнопка, тумблер, слайдер, вентилятор, монітор ----------

    static void BuildControlPanel()
    {
        var panelMat = Mat("Lab4_Panel", new Color(0.18f, 0.2f, 0.24f));
        var frameMat = Mat("Lab4_BenchMetal", new Color(0.2f, 0.22f, 0.26f));
        var panel = new GameObject("ControlPanel").transform;
        panel.position = new Vector3(1.02f, 1.47f, 1.2f); // передня площина панелі, центр по висоті

        Box("PanelBody", panel, new Vector3(0f, 0f, 0.025f), new Vector3(1.0f, 0.34f, 0.05f), panelMat);
        foreach (float sx in new[] { -0.47f, 0.47f })
            Box("PanelPost", panel, new Vector3(sx, -0.02f, 0.09f), new Vector3(0.05f, 0.30f, 0.12f), frameMat);

        // Тумблер живлення і кнопка «Перевірити»
        var power = MakeButton("PowerSwitch", panel, new Vector3(-0.36f, 0.04f, 0f), true,
            new Color(0.8f, 0.2f, 0.2f), new Color(1f, 0.6f, 0.3f), new Color(0.2f, 0.85f, 0.35f));
        Label("PowerLabel", panel, new Vector3(-0.36f, 0.125f, -0.005f), "Живлення", 0.0030f, Color.white);

        var test = MakeButton("TestButton", panel, new Vector3(-0.21f, 0.04f, 0f), false,
            new Color(0.2f, 0.45f, 0.85f), new Color(0.4f, 0.65f, 1f), new Color(0.2f, 0.85f, 0.35f));
        Label("TestLabel", panel, new Vector3(-0.21f, 0.125f, -0.005f), "Перевірити", 0.0030f, Color.white);

        // Слайдер швидкості вентилятора (uGUI на World Space Canvas), Ray + Poke
        var canvasGo = new GameObject("FanCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(panel, false);
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var crt = canvasGo.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(640f, 150f);
        crt.localScale = Vector3.one * 0.0008f;
        crt.localPosition = new Vector3(0.1f, -0.085f, -0.006f);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGo.transform, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 1f);

        var labelGo = new GameObject("FanLabel", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(canvasGo.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.sizeDelta = new Vector2(600f, 56f);
        labelRt.anchoredPosition = new Vector2(0f, 42f);
        var fanLabel = labelGo.GetComponent<Text>();
        fanLabel.font = _font;
        fanLabel.fontSize = 38;
        fanLabel.alignment = TextAnchor.MiddleCenter;
        fanLabel.color = Color.white;
        fanLabel.text = "Вентилятор: 50%";

        var sliderGo = DefaultControls.CreateSlider(_res);
        sliderGo.name = "FanSlider";
        sliderGo.transform.SetParent(canvasGo.transform, false);
        var srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(560f, 50f);
        srt.anchoredPosition = new Vector2(0f, -28f);
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.5f;
        var handle = sliderGo.transform.Find("Handle Slide Area/Handle");
        if (handle != null) handle.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 70f);

        AddCanvasInteractions(canvasGo, panel);

        // Вентилятор
        var rotor = new GameObject("FanRotor").transform;
        rotor.SetParent(panel, false);
        rotor.localPosition = new Vector3(0.39f, 0.03f, -0.03f);
        var bladeMat = Mat("Lab4_Blade", new Color(0.85f, 0.87f, 0.9f));
        for (int i = 0; i < 3; i++)
        {
            var blade = Box("Blade" + i, rotor, Vector3.zero, new Vector3(0.10f, 0.028f, 0.01f), bladeMat);
            Object.DestroyImmediate(blade.GetComponent<Collider>());
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
        }

        // Монітор над панеллю
        var screenMat = Mat("Lab4_Screen", new Color(0.05f, 0.08f, 0.12f));
        Box("MonitorNeck", panel, new Vector3(0f, 0.19f, 0.04f), new Vector3(0.12f, 0.05f, 0.05f), frameMat);
        var screen = Box("Monitor", panel, new Vector3(0f, 0.34f, 0.02f), new Vector3(0.96f, 0.26f, 0.04f), screenMat);
        Object.DestroyImmediate(screen.GetComponent<Collider>());
        var monitorText = Label("MonitorText", panel, new Vector3(0f, 0.34f, -0.005f), "", 0.0055f, Color.white);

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

    static GameObject Cyl(string name, Transform parent, Vector3 localPos, float diameter, float height, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material Mat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.SetColor("_BaseColor", color);
            return existing;
        }
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material UnlitMat(string name, Color color)
    {
        string path = $"Assets/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = Shader.Find("Universal Render Pipeline/Unlit");
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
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
