using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Собирает сцену главного меню одной командой:
/// Tools → Dead Sibiria → Собрать главное меню.
/// Повторный запуск пересобирает меню с нуля.
/// </summary>
public static class MainMenuBuilder
{
    private const string Root = "Assets/_Project/Menu";
    private const string ArtDir = Root + "/Art";
    private const string FontsDir = Root + "/Fonts";
    private const string ScenePath = Root + "/MainMenu.unity";
    private const string FirstLevelPath = "Assets/Scenes/Level_01.unity";
    private const string FirstLevelName = "Level_01";

    private static readonly string[] SpriteNames =
        { "menu_bg", "logo", "btn_normal", "btn_hover", "btn_disabled" };

    private static readonly Color TextColor = new Color(0.92f, 0.88f, 0.82f);
    private static readonly Color AccentColor = new Color(0.85f, 0.3f, 0.25f);

    private const string ControlsText =
        "<b>W A S D</b> или <b>стрелки</b> — идти\n" +
        "<b>Мышь</b> — целиться\n" +
        "<b>ЛКМ</b> — удар топором или выстрел\n" +
        "<b>Зажать ЛКМ</b> — очередь из автомата\n" +
        "<b>E</b> у двери — открыть или закрыть\n" +
        "<b>E</b> у оружия — подобрать";

    private const string RulesText =
        "У егеря всего 1 HP: любой удар монстра смертелен.\n\n" +
        "В руках только одно оружие. Подобранное заменяет текущее, а старое остаётся лежать на полу.\n\n" +
        "Топор бьёт вблизи и не тратит патроны. Пистолет, обрез и автомат стреляют, пока есть патроны.\n\n" +
        "Магазин пуст — нажми ЛКМ ещё раз, перезарядка займёт 2 секунды.\n\n" +
        "Комната с ультрафиолетом — чек-поинт.";

    [MenuItem("Tools/Dead Sibiria/Собрать главное меню")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();
        if (!SetupSprites())
            return;

        Scene scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        RemoveOldMenu(scene);

        Font font = FindFont();

        // Canvas
        GameObject canvasGo = Create("MenuCanvas", null,
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvasT = canvasGo.transform;

        // EventSystem под новую систему ввода
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // Фон: заполняет экран при любом соотношении сторон
        GameObject bg = Create("Background", canvasT, typeof(Image), typeof(AspectRatioFitter));
        SetRect(bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280, 720));
        Image bgImage = bg.GetComponent<Image>();
        bgImage.sprite = LoadSprite("menu_bg");
        bgImage.raycastTarget = false;
        AspectRatioFitter fitter = bg.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        // Логотип
        GameObject logo = Create("Logo", canvasT, typeof(Image));
        SetRect(logo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -36), new Vector2(460, 294));
        Image logoImage = logo.GetComponent<Image>();
        logoImage.sprite = LoadSprite("logo");
        logoImage.preserveAspect = true;
        logoImage.raycastTarget = false;

        // Контроллер меню
        GameObject controllerGo = new GameObject("MenuController", typeof(MainMenu));
        MainMenu menu = controllerGo.GetComponent<MainMenu>();

        // Кнопки
        GameObject buttons = Create("Buttons", canvasT, typeof(VerticalLayoutGroup));
        SetRect(buttons, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -350), new Vector2(340, 340));
        VerticalLayoutGroup layout = buttons.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Button continueButton = MakeButton(buttons.transform, "ContinueButton", "Продолжить", font, menu.OnContinue);
        MakeButton(buttons.transform, "NewGameButton", "Новая игра", font, menu.OnNewGame);
        MakeButton(buttons.transform, "ControlsButton", "Управление", font, menu.OnOpenControls);
        MakeButton(buttons.transform, "QuitButton", "Выход", font, menu.OnQuit);

        // Экран управления
        GameObject controls = Create("ControlsPanel", canvasT, typeof(Image));
        SetRect(controls, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        controls.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.05f, 0.92f);

        Text title = MakeText(controls.transform, "Title", "Управление", font, 44, TextAnchor.MiddleCenter);
        SetRect(title.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 70));

        Text keysHeader = MakeText(controls.transform, "KeysHeader", "Клавиши", font, 30, TextAnchor.UpperLeft);
        SetRect(keysHeader.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(-30, -130), new Vector2(520, 44));
        keysHeader.color = AccentColor;

        Text keys = MakeText(controls.transform, "Keys", ControlsText, font, 24, TextAnchor.UpperLeft);
        SetRect(keys.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(-30, -184), new Vector2(520, 360));
        keys.lineSpacing = 1.3f;

        Text rulesHeader = MakeText(controls.transform, "RulesHeader", "Как выжить", font, 30, TextAnchor.UpperLeft);
        SetRect(rulesHeader.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(30, -130), new Vector2(520, 44));
        rulesHeader.color = AccentColor;

        Text rules = MakeText(controls.transform, "Rules", RulesText, font, 22, TextAnchor.UpperLeft);
        SetRect(rules.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(30, -184), new Vector2(520, 400));
        rules.lineSpacing = 1.15f;

        Button back = MakeButton(controls.transform, "BackButton", "Назад", font, menu.OnCloseControls);
        SetRect(back.gameObject, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(340, 76));
        controls.SetActive(false);

        // Ссылки в скрипте меню
        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("firstSceneName").stringValue = FirstLevelName;
        so.FindProperty("continueButton").objectReferenceValue = continueButton;
        so.FindProperty("controlsPanel").objectReferenceValue = controls;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddScenesToBuild();

        Debug.Log("Главное меню собрано: " + ScenePath);
    }

    private static bool SetupSprites()
    {
        foreach (string name in SpriteNames)
        {
            string path = ArtDir + "/" + name + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("Не найдена картинка " + path);
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        return true;
    }

    private static void RemoveOldMenu(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            bool isMenuObject = root.GetComponentInChildren<Canvas>(true) != null
                || root.GetComponentInChildren<EventSystem>(true) != null
                || root.GetComponentInChildren<MainMenu>(true) != null;
            if (isMenuObject && root.GetComponentInChildren<Camera>(true) == null)
                Object.DestroyImmediate(root);
        }
    }

    private static Font FindFont()
    {
        // Если положить .ttf в Menu/Fonts, меню возьмёт его
        string[] guids = AssetDatabase.FindAssets("t:Font", new[] { FontsDir });
        if (guids.Length > 0)
        {
            Font custom = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (custom != null)
                return custom;
        }
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + name + ".png");
    }

    private static GameObject Create(string name, Transform parent, params System.Type[] components)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        foreach (System.Type type in components)
            go.AddComponent(type);
        go.layer = LayerMask.NameToLayer("UI");
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Text MakeText(Transform parent, string name, string value, Font font, int size, TextAnchor alignment)
    {
        GameObject go = Create(name, parent, typeof(Text), typeof(Shadow));
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = TextColor;
        text.raycastTarget = false;
        Shadow shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.8f);
        shadow.effectDistance = new Vector2(2, -2);
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string label, Font font, UnityAction action)
    {
        GameObject go = Create(name, parent, typeof(Image), typeof(Button), typeof(LayoutElement));
        Image image = go.GetComponent<Image>();
        image.sprite = LoadSprite("btn_normal");

        LayoutElement element = go.GetComponent<LayoutElement>();
        element.preferredWidth = 340;
        element.preferredHeight = 76;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        Sprite hover = LoadSprite("btn_hover");
        button.spriteState = new SpriteState
        {
            highlightedSprite = hover,
            pressedSprite = hover,
            selectedSprite = hover,
            disabledSprite = LoadSprite("btn_disabled")
        };
        UnityEventTools.AddPersistentListener(button.onClick, action);

        // Отступ слева, чтобы текст не налезал на стрелку при наведении
        Text text = MakeText(go.transform, "Label", label, font, 26, TextAnchor.MiddleLeft);
        RectTransform rect = (RectTransform)text.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(70, 0);
        rect.offsetMax = new Vector2(-20, 0);
        return button;
    }

    private static void AddScenesToBuild()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        if (File.Exists(FirstLevelPath) && !scenes.Any(s => s.path == FirstLevelPath))
            scenes.Add(new EditorBuildSettingsScene(FirstLevelPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
