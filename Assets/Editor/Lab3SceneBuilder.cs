using System.Collections.Generic;
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Editor.QuickActions;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Меню Labs > Lab 3 > Build VR scene: бере сцену Lab2_VR і додає просторовий інтерфейс:
/// планшет (World-Space Canvas з Ray і Poke), форму, візард та картки деталей.
/// </summary>
public static class Lab3SceneBuilder
{
    const string Lab2Path = "Assets/Scenes/Lab2_VR.unity";
    const string Lab3Path = "Assets/Scenes/Lab3_VR.unity";

    internal static readonly Color PanelColor = new Color(0.09f, 0.10f, 0.13f, 0.97f);
    internal static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.32f, 1f);
    internal static readonly Color AccentColor = new Color(0.2f, 0.5f, 0.85f, 1f);

    static Font _font;
    static DefaultControls.Resources _res;

    class PartText
    {
        public string title, description, specs;
    }

    static readonly Dictionary<string, PartText> Parts = new Dictionary<string, PartText>
    {
        ["Материнська плата"] = new PartText { title = "Материнська плата", description = "З'єднує всі компоненти ПК та розподіляє живлення й дані між ними.", specs = "Форм-фактор ATX\nСокет під процесор\nСлоти RAM, PCIe, M.2" },
        ["Процесор"] = new PartText { title = "Процесор", description = "Виконує обчислення й керує роботою системи. Встановлюється в сокет плати.", specs = "Кілька ядер\nПотрібен кулер\nНа кришку наносять термопасту" },
        ["Оперативна пам'ять"] = new PartText { title = "Оперативна пам'ять", description = "Швидка тимчасова пам'ять для даних, з якими зараз працює процесор.", specs = "Модулі DIMM\nВстановлюються в слоти плати\nПрацюють парами" },
        ["Відеокарта"] = new PartText { title = "Відеокарта", description = "Формує зображення та прискорює графіку й паралельні обчислення.", specs = "Слот PCIe x16\nДодаткове живлення\nПотрібен вільний відсік у корпусі" },
        ["Блок живлення"] = new PartText { title = "Блок живлення", description = "Перетворює змінну напругу мережі на постійну для всіх компонентів.", specs = "Потужність у ватах\nКабелі для плати, CPU, GPU\nВстановлюється в корпус" },
    };

    internal static void InitUi()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
    }

    [MenuItem("Labs/Lab 3/Build VR scene")]
    public static void Build()
    {
        if (!System.IO.File.Exists(Lab2Path)) Lab2SceneBuilder.Build();
        var scene = EditorSceneManager.OpenScene(Lab2Path, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene, Lab3Path);

        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        var systems = new GameObject("Lab3_UI");
        var tabletController = systems.AddComponent<TabletController>();

        // ---------- Планшет ----------
        var tabletRoot = new GameObject("TabletRoot");
        tabletRoot.transform.position = new Vector3(0f, 1.4f, 0.2f);
        var canvasGo = NewCanvas("TabletCanvas", tabletRoot.transform, 900, 560);
        var bg = AddImage(canvasGo.transform, "Background", PanelColor);
        Stretch(bg.rectTransform);

        AddText(canvasGo.transform, "Title", "Планшет збирача", 34, TextAnchor.MiddleLeft, Color.white, 20, 10, 430, 56);
        var tabForm = AddButton(canvasGo.transform, "TabForm", "Форма", 470, 10, 150, 56, AccentColor);
        var tabWizard = AddButton(canvasGo.transform, "TabWizard", "Візард", 630, 10, 150, 56, ButtonColor);
        var tabClose = AddButton(canvasGo.transform, "TabClose", "X", 790, 10, 90, 56, new Color(0.7f, 0.2f, 0.2f, 1f));

        var formPage = NewRect("FormPage", canvasGo.transform, 0, 80, 900, 470);
        var wizardPage = NewRect("WizardPage", canvasGo.transform, 0, 80, 900, 470);

        var form = BuildForm(formPage.transform);
        BuildWizard(wizardPage.transform);

        Link(tabletController, "tablet", tabletRoot);
        Link(tabletController, "formPage", formPage.gameObject);
        Link(tabletController, "wizardPage", wizardPage.gameObject);
        AddCall(tabForm.onClick, tabletController.ShowForm);
        AddCall(tabWizard.onClick, tabletController.ShowWizard);
        AddCall(tabClose.onClick, tabletController.Close);

        AddInteractions(canvasGo, tabletRoot.transform);

        // ---------- Кнопка «Планшет» на столі ----------
        var openCanvas = NewCanvas("OpenTabletCanvas", null, 260, 90);
        openCanvas.transform.position = new Vector3(0.2f, 0.84f, 0.5f);
        openCanvas.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
        var openBg = AddImage(openCanvas.transform, "Background", PanelColor);
        Stretch(openBg.rectTransform);
        var openBtn = AddButton(openCanvas.transform, "OpenButton", "Планшет", 10, 10, 240, 70, AccentColor);
        AddCall(openBtn.onClick, tabletController.Toggle);
        AddInteractions(openCanvas, openCanvas.transform);

        // ---------- Картка деталі ----------
        var card = BuildCard();

        // ---------- Деталі: дані та події наведення ----------
        foreach (var pc in Object.FindObjectsByType<PCPart>(FindObjectsSortMode.None))
        {
            if (!Parts.TryGetValue(pc.partName, out var text)) continue;
            var info = pc.gameObject.AddComponent<PartInfo>();
            info.title = text.title;
            info.description = text.description;
            info.specs = text.specs;
            var relay = pc.gameObject.AddComponent<PartHoverRelay>();

            foreach (var view in pc.GetComponentsInChildren<MonoBehaviour>(true).OfType<IInteractableView>().ToList())
            {
                var host = ((MonoBehaviour)view).gameObject;
                var wrapper = host.AddComponent<InteractableUnityEventWrapper>();
                wrapper.InjectAllInteractableUnityEventWrapper(view);
                // у щойно доданого компонента UnityEvent ще не створені
                const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(InteractableUnityEventWrapper).GetField("_whenHover", F).SetValue(wrapper, new UnityEvent());
                typeof(InteractableUnityEventWrapper).GetField("_whenUnhover", F).SetValue(wrapper, new UnityEvent());
                UnityEventTools.AddPersistentListener(wrapper.WhenHover, relay.OnHover);
                UnityEventTools.AddPersistentListener(wrapper.WhenUnhover, relay.OnUnhover);
                EditorUtility.SetDirty(wrapper);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, Lab3Path);
        AddToBuildSettings();
        Debug.Log("[Lab3] Сцену Lab3_VR збудовано і збережено: " + Lab3Path);
    }

    // ================= Форма =================
    static AssemblyForm BuildForm(Transform page)
    {
        var form = page.gameObject.AddComponent<AssemblyForm>();
        var t1 = AddToggle(page, "ToggleP", "Живлення відключено", 30, 10, 520);
        var t2 = AddToggle(page, "ToggleA", "Антистатичний браслет", 30, 70, 520);
        var t3 = AddToggle(page, "ToggleT", "Термопаста нанесена", 30, 130, 520);

        AddText(page, "FanLabel", "Швидкість вентилятора", 26, TextAnchor.MiddleLeft, Color.white, 30, 195, 400, 36);
        var slider = AddSlider(page, "FanSlider", 30, 238, 400, 40);
        var fanValue = AddText(page, "FanValue", "50%", 28, TextAnchor.MiddleLeft, Color.white, 450, 236, 100, 44);

        AddText(page, "SerialLabel", "Серійний номер", 26, TextAnchor.MiddleLeft, Color.white, 30, 290, 400, 36);
        var input = AddInputField(page, "SerialField", "Введіть номер", 30, 330, 400, 56);

        var save = AddButton(page, "SaveButton", "Зберегти", 30, 410, 190, 56, AccentColor);
        var reset = AddButton(page, "ResetButton", "Скинути", 240, 410, 190, 56, ButtonColor);
        var status = AddText(page, "Status", "", 22, TextAnchor.MiddleLeft, new Color(0.8f, 0.9f, 1f), 450, 410, 430, 56);

        // цифрова клавіатура
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "C" };
        for (int i = 0; i < keys.Length; i++)
        {
            var b = AddButton(page, "Key" + keys[i], keys[i], 580 + (i % 3) * 100, 10 + (i / 3) * 72, 90, 62, ButtonColor);
            string k = keys[i];
            if (k == "<") AddCall(b.onClick, form.BackspaceSerial);
            else if (k == "C") AddCall(b.onClick, form.ClearSerial);
            else UnityEventTools.AddStringPersistentListener(b.onClick, form.AppendToSerial, k);
        }

        Link(form, "powerOffToggle", t1);
        Link(form, "antiStaticToggle", t2);
        Link(form, "thermalPasteToggle", t3);
        Link(form, "fanSlider", slider);
        Link(form, "fanValueText", fanValue);
        Link(form, "serialField", input);
        Link(form, "statusText", status);
        AddCall(save.onClick, form.Save);
        AddCall(reset.onClick, form.ResetValues);

        slider.minValue = 0; slider.maxValue = 100; slider.wholeNumbers = true; slider.value = 50;
        return form;
    }

    // ================= Візард =================
    static void BuildWizard(Transform page)
    {
        var wizard = page.gameObject.AddComponent<WizardController>();
        var progress = AddText(page, "Progress", "", 24, TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 0.95f), 30, 0, 600, 36);
        var title = AddText(page, "WizardTitle", "", 36, TextAnchor.MiddleLeft, Color.white, 30, 40, 840, 60);
        var body = AddText(page, "WizardBody", "", 28, TextAnchor.UpperLeft, Color.white, 30, 110, 840, 120);
        var options = new Button[3];
        for (int i = 0; i < 3; i++)
            options[i] = AddButton(page, "Option" + (i + 1), "", 30, 240 + i * 62, 840, 54, ButtonColor);
        var back = AddButton(page, "BackButton", "Назад", 30, 420, 190, 56, ButtonColor);
        var next = AddButton(page, "NextButton", "Далі", 680, 420, 190, 56, AccentColor);

        Link(wizard, "titleText", title);
        Link(wizard, "bodyText", body);
        Link(wizard, "progressText", progress);
        LinkArray(wizard, "optionButtons", options);
        Link(wizard, "backButton", back);
        Link(wizard, "nextButton", next);
        Link(wizard, "nextLabel", next.GetComponentInChildren<Text>());
    }

    // ================= Картка деталі =================
    static PartCardController BuildCard()
    {
        var holder = new GameObject("PartCard");
        var controller = holder.AddComponent<PartCardController>();
        var canvasGo = NewCanvas("PartCardCanvas", holder.transform, 420, 300, raycaster: false);
        var bg = AddImage(canvasGo.transform, "Background", PanelColor);
        Stretch(bg.rectTransform);
        var title = AddText(canvasGo.transform, "CardTitle", "", 34, TextAnchor.MiddleLeft, Color.white, 16, 10, 390, 50);
        var desc = AddText(canvasGo.transform, "CardDescription", "", 22, TextAnchor.UpperLeft, new Color(0.85f, 0.9f, 1f), 16, 64, 390, 100);
        var specs = AddText(canvasGo.transform, "CardSpecs", "", 20, TextAnchor.UpperLeft, new Color(0.65f, 0.85f, 0.7f), 16, 170, 390, 120);
        Link(controller, "root", canvasGo);
        Link(controller, "titleText", title);
        Link(controller, "descriptionText", desc);
        Link(controller, "specsText", specs);
        return controller;
    }

    // ================= Взаємодія Ray + Poke =================
    internal static void AddInteractions(GameObject canvas, Transform newParent)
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
        Debug.Log($"[Lab3] {canvas.name}: Ray + Poke, створено об'єктів {created.Count}");
    }

    // ================= UI-хелпери =================
    internal static GameObject NewCanvas(string name, Transform parent, float w, float h, bool raycaster = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        if (parent != null) go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one * 0.001f;
        if (raycaster) go.AddComponent<GraphicRaycaster>();
        return go;
    }

    internal static RectTransform NewRect(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        Place(rt, x, y, w, h);
        return rt;
    }

    internal static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    internal static Image AddImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    internal static Text AddText(Transform parent, string name, string content, int size, TextAnchor anchor, Color color,
        float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        var t = go.GetComponent<Text>();
        StyleText(t, content, size, anchor, color);
        t.raycastTarget = false;
        return t;
    }

    static void StyleText(Text t, string content, int size, TextAnchor anchor, Color color)
    {
        t.font = _font;
        t.text = content;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    internal static Button AddButton(Transform parent, string name, string label, float x, float y, float w, float h, Color color)
    {
        var go = DefaultControls.CreateButton(_res);
        go.name = name;
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        go.GetComponent<Image>().color = color;
        var t = go.GetComponentInChildren<Text>();
        StyleText(t, label, 28, TextAnchor.MiddleCenter, Color.white);
        return go.GetComponent<Button>();
    }

    static Toggle AddToggle(Transform parent, string name, string label, float x, float y, float w)
    {
        var go = DefaultControls.CreateToggle(_res);
        go.name = name;
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, 50);
        var toggle = go.GetComponent<Toggle>();
        var bgRt = (RectTransform)go.transform.Find("Background");
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0f, 0.5f);
        bgRt.anchoredPosition = new Vector2(25f, 0f);
        bgRt.sizeDelta = new Vector2(44f, 44f);
        var check = (RectTransform)bgRt.Find("Checkmark");
        check.sizeDelta = new Vector2(34f, 34f);
        var lbl = go.transform.Find("Label");
        var lrt = (RectTransform)lbl;
        lrt.offsetMin = new Vector2(62f, 0f);
        lrt.offsetMax = Vector2.zero;
        StyleText(lbl.GetComponent<Text>(), label, 28, TextAnchor.MiddleLeft, Color.white);
        return toggle;
    }

    static Slider AddSlider(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = DefaultControls.CreateSlider(_res);
        go.name = name;
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        var slider = go.GetComponent<Slider>();
        var handle = (RectTransform)go.transform.Find("Handle Slide Area/Handle");
        handle.sizeDelta = new Vector2(36f, 0f);
        return slider;
    }

    static InputField AddInputField(Transform parent, string name, string placeholder, float x, float y, float w, float h)
    {
        var go = DefaultControls.CreateInputField(_res);
        go.name = name;
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        var input = go.GetComponent<InputField>();
        StyleText(input.textComponent, "", 28, TextAnchor.MiddleLeft, new Color(0.1f, 0.1f, 0.1f));
        StyleText((Text)input.placeholder, placeholder, 26, TextAnchor.MiddleLeft, new Color(0.4f, 0.4f, 0.4f));
        return input;
    }

    internal static void AddCall(UnityEvent ev, UnityAction call) { UnityEventTools.AddPersistentListener(ev, call); }

    internal static void Link(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[Lab3] Немає поля {field} у {target.GetType().Name}"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void LinkArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Any(s => s.path == Lab3Path)) return;
        scenes.Add(new EditorBuildSettingsScene(Lab3Path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
