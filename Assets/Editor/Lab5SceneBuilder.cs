using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Меню Labs > Lab 5 > Build VR scene: бере сцену Lab4_VR і додає мережевий модуль,
/// дашборд датчиків (вкладка планшета та панель над верстаком), індикацію статусу мережі
/// й відправку звіту візарда на сервер.
/// </summary>
public static class Lab5SceneBuilder
{
    const string Lab4Path = "Assets/Scenes/Lab4_VR.unity";
    const string Lab5Path = "Assets/Scenes/Lab5_VR.unity";

    static readonly Color CardColor = new Color(0.16f, 0.18f, 0.22f, 1f);
    static readonly Color White = Color.white;

    static UnityEngine.SceneManagement.Scene _scene;

    [MenuItem("Labs/Lab 5/Build VR scene")]
    public static void Build()
    {
        if (!System.IO.File.Exists(Lab4Path)) Lab4SceneBuilder.Build();
        _scene = EditorSceneManager.OpenScene(Lab4Path, OpenSceneMode.Single);
        EditorSceneManager.SaveScene(_scene, Lab5Path);
        Lab3SceneBuilder.InitUi();

        var tablet = FindInScene<TabletController>();
        var wizard = FindInScene<WizardController>();
        var station = FindInScene<AssemblyStation>();
        var tabletRoot = FindByName("TabletRoot");
        var tc = tabletRoot.transform.Find("TabletCanvas");

        // ---------- Мережевий модуль і телеметрія ----------
        var netGo = new GameObject("Lab5_Net");
        var client = netGo.AddComponent<NetworkClient>();
        var reporter = netGo.AddComponent<TelemetryReporter>();
        Lab3SceneBuilder.Link(reporter, "client", client);
        Lab3SceneBuilder.Link(reporter, "station", station);
        Lab3SceneBuilder.Link(reporter, "wizard", wizard);
        Lab3SceneBuilder.Link(client, "station", station);

        // ---------- Планшет: нова вкладка «Датчики» ----------
        var title = tc.Find("Title").GetComponent<Text>();
        Lab3SceneBuilder.Place(title.rectTransform, 20, 10, 250, 56);
        title.fontSize = 28;
        Lab3SceneBuilder.Place((RectTransform)tc.Find("TabForm"), 280, 10, 140, 56);
        Lab3SceneBuilder.Place((RectTransform)tc.Find("TabWizard"), 430, 10, 140, 56);
        Lab3SceneBuilder.Place((RectTransform)tc.Find("TabClose"), 760, 10, 120, 56);
        var tabSensors = Lab3SceneBuilder.AddButton(tc, "TabSensors", "Датчики", 580, 10, 170, 56, Lab3SceneBuilder.ButtonColor);

        var sensorsPage = Lab3SceneBuilder.NewRect("SensorsPage", tc, 0, 80, 900, 470);
        BuildDashboard(sensorsPage, client);
        sensorsPage.gameObject.SetActive(false);
        Lab3SceneBuilder.Link(tablet, "sensorsPage", sensorsPage.gameObject);
        Lab3SceneBuilder.AddCall(tabSensors.onClick, tablet.ShowSensors);

        // ---------- Візард: статус відправки звіту на екрані результату ----------
        var wizardPage = tc.Find("WizardPage");
        var extras = Lab3SceneBuilder.NewRect("ResultExtras", wizardPage, 0, 250, 900, 150);
        AddStatusRow(extras, 30, 10, 830, NetStatusView.Channel.Report);
        var retryWizard = Lab3SceneBuilder.AddButton(extras, "RetryButton", "Повторити", 30, 80, 190, 56, Lab3SceneBuilder.ButtonColor);
        Lab3SceneBuilder.AddCall(retryWizard.onClick, client.RetryNow);
        var toggleWizard = extras.gameObject.AddComponent<RetryButtonToggle>();
        toggleWizard.button = retryWizard.gameObject;
        toggleWizard.reportOnly = true;
        retryWizard.gameObject.SetActive(false);
        Lab3SceneBuilder.Link(wizard, "resultExtras", extras.gameObject);
        extras.gameObject.SetActive(false);

        // ---------- Панель датчиків над верстаком ----------
        BuildWall(client);

        EditorSceneManager.MarkSceneDirty(_scene);
        EditorSceneManager.SaveScene(_scene, Lab5Path);
        AddToBuildSettings();
        Debug.Log("[Lab5] Сцену Lab5_VR збудовано і збережено: " + Lab5Path);
    }

    // ================= Панель над верстаком =================

    static void BuildWall(NetworkClient client)
    {
        var wall = new GameObject("SensorWall").transform;
        wall.position = new Vector3(-0.3f, 1.78f, 1.28f);

        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab4_BenchMetal.mat");
        Prim("WallBack", wall, new Vector3(0f, 0f, 0.025f), new Vector3(0.95f, 0.57f, 0.03f), metal);
        foreach (float sx in new[] { -0.38f, 0.38f })
            Prim("WallPost", wall, new Vector3(sx, -0.265f - 0.105f, 0.03f), new Vector3(0.04f, 0.21f, 0.04f), metal);

        var cv = Lab3SceneBuilder.NewCanvas("SensorWallCanvas", wall, 900, 530);
        var bg = Lab3SceneBuilder.AddImage(cv.transform, "Background", Lab3SceneBuilder.PanelColor);
        Lab3SceneBuilder.Stretch(bg.rectTransform);
        Lab3SceneBuilder.AddText(cv.transform, "WallTitle", "Стенд: датчики", 34, TextAnchor.MiddleLeft, White, 30, 5, 840, 50);
        var page = Lab3SceneBuilder.NewRect("Page", cv.transform, 0, 60, 900, 470);
        BuildDashboard(page, client);
        Lab3SceneBuilder.AddInteractions(cv, wall);
    }

    static void Prim(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    // ================= Дашборд (спільний для планшета й панелі) =================

    static SensorsDashboard BuildDashboard(Transform page, NetworkClient client)
    {
        var d = page.gameObject.AddComponent<SensorsDashboard>();
        d.standText = Lab3SceneBuilder.AddText(page, "Stand", "Стенд", 32, TextAnchor.MiddleLeft, White, 30, 8, 840, 44);
        d.cpuText = Card(page, "Температура CPU", 30, 60);
        d.fanText = Card(page, "Вентилятор", 470, 60);
        d.voltText = Card(page, "Напруга блока живлення", 30, 190);
        d.ramText = Card(page, "Оперативна пам'ять", 470, 190);

        AddStatusRow(page, 30, 325, 520, NetStatusView.Channel.Sensors);
        d.queueText = Lab3SceneBuilder.AddText(page, "Queue", "У черзі: 0", 22, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.9f), 560, 325, 130, 48);
        var retry = Lab3SceneBuilder.AddButton(page, "RetryButton", "Повторити", 700, 321, 170, 52, Lab3SceneBuilder.ButtonColor);
        Lab3SceneBuilder.AddCall(retry.onClick, client.RetryNow);
        page.gameObject.AddComponent<RetryButtonToggle>().button = retry.gameObject;
        retry.gameObject.SetActive(false);

        AddStatusRow(page, 30, 385, 840, NetStatusView.Channel.Report);
        d.updatedText = Lab3SceneBuilder.AddText(page, "Updated", "", 20, TextAnchor.MiddleLeft, new Color(0.65f, 0.72f, 0.8f), 30, 435, 840, 32);
        return d;
    }

    static Text Card(Transform parent, string title, float x, float y)
    {
        var bg = Lab3SceneBuilder.AddImage(parent, "Card_" + title, CardColor);
        Lab3SceneBuilder.Place(bg.rectTransform, x, y, 400, 120);
        Lab3SceneBuilder.AddText(parent, "CardTitle", title, 22, TextAnchor.MiddleLeft, new Color(0.7f, 0.78f, 0.9f), x + 16, y + 8, 370, 32);
        return Lab3SceneBuilder.AddText(parent, "CardValue", "—", 44, TextAnchor.MiddleLeft, White, x + 16, y + 44, 370, 66);
    }

    static NetStatusView AddStatusRow(Transform parent, float x, float y, float w, NetStatusView.Channel channel)
    {
        var go = new GameObject("Status_" + channel, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Lab3SceneBuilder.Place((RectTransform)go.transform, x, y, w, 48);
        var dot = Lab3SceneBuilder.AddImage(go.transform, "Dot", new Color(0.55f, 0.6f, 0.65f));
        Lab3SceneBuilder.Place(dot.rectTransform, 0, 12, 24, 24);
        var label = Lab3SceneBuilder.AddText(go.transform, "Label", "", 26, TextAnchor.MiddleLeft, White, 36, 0, w - 36, 48);
        var view = go.AddComponent<NetStatusView>();
        view.channel = channel;
        view.dot = dot;
        view.label = label;
        return view;
    }

    // ================= Допоміжне =================

    static T FindInScene<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>().First(c => c.gameObject.scene == _scene);
    }

    static GameObject FindByName(string name)
    {
        return Resources.FindObjectsOfTypeAll<GameObject>().First(g => g.name == name && g.scene == _scene);
    }

    static void AddToBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == Lab5Path)) return;
        scenes.Add(new EditorBuildSettingsScene(Lab5Path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
