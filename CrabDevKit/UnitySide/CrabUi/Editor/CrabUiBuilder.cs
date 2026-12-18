using CrabDevKit.Utilities;
using CrabGame;
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CrabUiBuilder
{
    private const string MenuFolder = "Tools/CrabUi/";
    private const string ScenePath = "Assets/Scenes/Menu.unity";
    private const string PicturePath = "Assets/GameObject/MapSelectionUi.prefab";
    private const string CheckboxPath = "Assets/GameObject/GameModeToggle.prefab";
    private const string CustomFolder = "Assets/Custom/";
    private const string PrefabFolder = "Assets/Custom/CrabUi";
    private const string PrefabPath = PrefabFolder + "/CrabUi.prefab";
    private const string BundlePrefabFolderName = "Bundle";
    private const string BundlePrefabFolder = PrefabFolder + "/" + BundlePrefabFolderName;
    private const string BundlePrefabPath = BundlePrefabFolder + "/CrabUi.prefab";
    private const string OutputFolder = "AssetBundles/CrabUi";
    private const string BundleName = "crabui.bundle";

    private const float MinimumFontSize = 18f;
    private const float ScrollTextWidth = 300f;
    private const float ScrollTextHeight = 40f;
    private const float KeybindHeight = 40f;
    private const float TitleHeight = 50f;
    private const float FrameSpacing = 10f;
    private const float ButtonTextPadding = 10f;
    private const float TextOverhang = 5f;
    private const float TitlePadding = 10f;
    private const float ScrollSpeed = 100f;
    private const float TabScrollBarHeight = 14f;
    private const float TabScrollBarSpacing = 4f;
    private const float TextScrollBarWidth = 14f;
    private const float TooltipFontSize = 18f;
    private const float TooltipPadding = 16f;
    private const float TextRowFontSize = 24f;
    private const float UnbindButtonWidth = 40f;
    private const float UnbindFontSize = 22f;
    private const float ApplyTextPadding = 10f;
    private const float PanelButtonPadding = 8f;
    private const float PanelMinimumFontSize = 14f;
    private const float PanelSliderWidth = 150f;
    private const float PanelSliderHeight = 32f;
    private const float PanelSliderHandleWidth = 4f;
    private const float PanelSliderFontSize = 19f;

    private static readonly Color TextScrollBarColor = new Color(0.45f, 0.45f, 0.55f);
    private static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.5f);
    private static readonly Color TooltipColor = new Color(0.1f, 0.1f, 0.14f, 0.93f);
    private static readonly Color TextRowColor = new Color(0.8f, 0.8f, 0.85f);
    private static readonly Color PanelSliderColor = new Color(0f, 0f, 0f, 0.58f);
    private static readonly Color PanelSliderFillColor = new Color(0.2235f, 0.2745f, 0.8f);


    [MenuItem(MenuFolder + "Recreate prefab from the game's menu")]
    public static void CreatePrefabAfterAsking()
    {
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (exists && !EditorUtility.DisplayDialog("CrabUi", $"Replace {PrefabPath}? Changes made to it will be lost.", "Replace", "Cancel"))
            return;

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            CreatePrefab();
    }

    [MenuItem(MenuFolder + "Build bundle")]
    public static void BuildBundle()
    {
        try
        {
            CreateBundlePrefab();
            Directory.CreateDirectory(OutputFolder);
            AssetBundleBuild build = new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = new[] { BundlePrefabPath }
            };

            if (BuildPipeline.BuildAssetBundles(OutputFolder, new[] { build }, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64) == null)
                throw new InvalidOperationException("Unity couldn't build the bundle. The errors above say why.");
        }
        finally
        {
            AssetDatabase.DeleteAsset(BundlePrefabFolder);
        }

        Debug.Log($"Built {Path.GetFullPath(Path.Combine(OutputFolder, BundleName))}");
    }

    /// <summary>
    /// A copy of the prefab without the game's textures, which CrabUi finds in game instead, so the bundle doesn't hold them.
    /// Fonts stay, as their licenses allow it.
    /// </summary>
    private static void CreateBundlePrefab()
    {
        AssetDatabase.DeleteAsset(BundlePrefabFolder);
        AssetDatabase.CreateFolder(PrefabFolder, BundlePrefabFolderName);
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (RawImage image in root.GetComponentsInChildren<RawImage>(true).Where(image => IsGameTexture(image.texture)))
            {
                MarkGameTexture(image, image.texture);
                image.texture = null;
            }

            foreach (Image image in root.GetComponentsInChildren<Image>(true).Where(image => IsGameTexture(image.sprite)))
            {
                MarkGameTexture(image, image.sprite);
                image.sprite = null;
            }

            PrefabUtility.SaveAsPrefabAsset(root, BundlePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        string[] dependencies = AssetDatabase.GetDependencies(BundlePrefabPath, true);
        string[] fontAtlases = dependencies.Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(TMP_FontAsset))
            .SelectMany(font => AssetDatabase.GetDependencies(font, true))
            .ToArray();
        string[] leftOver = dependencies.Where(IsGameTexturePath).Except(fontAtlases).ToArray();
        if (leftOver.Length > 0)
            throw new InvalidOperationException($"The bundle would still hold the game's textures: {string.Join(", ", leftOver)}");
    }

    public static void CreatePrefab()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform settings = FindInScene<Settings>(scene).transform;
        Transform lobbySettings = FindInScene<LobbySettings>(scene).transform;
        Transform lobbyFooter = lobbySettings.parent.Find("Footer");
        GridLayoutGroup mapGrid = lobbySettings.parent.Find("Modes & Maps/ViewPort/Container/Content").GetComponent<GridLayoutGroup>();

        GameObject root = new GameObject("CrabUi", typeof(RectTransform));
        root.SetActive(false);
        Transform parent = root.transform;
        CrabUiTemplates templates = root.AddComponent<CrabUiTemplates>();

        Assign(templates, "_setting", CreateSetting(Row(settings, "Gameplay", "Enable Chat Messages"), parent));
        Assign(templates, "_toggle", CreateToggle(Row(settings, "Gameplay", "Enable Chat Messages"), parent));
        Assign(templates, "_slider", CreateSlider(Row(settings, "Gameplay", "FOV"), parent));
        Assign(templates, "_scroll", CreateScroll(Row(settings, "Graphics", "Bloom"), parent));
        Assign(templates, "_keybind", CreateKeybind(Row(settings, "Controls", "Jump"), parent));
        Assign(templates, "_button", CreateButton(Row(settings, "Gameplay", "Reset save file"), parent));
        Assign(templates, "_dropdown", CreateDropdown(Row(settings, "Video", "Resolution"), parent));
        Assign(templates, "_textbox", CreateTextbox(RowIn(lobbySettings.Find("Container/Content"), "Server Name"), settings, parent));
        Assign(templates, "_text", CreateText(Row(settings, "Gameplay", "Enable Chat Messages"), parent));
        Assign(templates, "_panelButton", CreatePanelButton(lobbyFooter.Find("Tabs").GetChild(0), parent));
        Assign(templates, "_panelSlider", CreatePanelSlider(LabelOf(Row(settings, "Gameplay", "FOV")), parent));
        Assign(templates, "_footer", CreateFooter(lobbyFooter, parent));
        Assign(templates, "_grid", CreateGrid(mapGrid, parent));
        Assign(templates, "_pictureItem", CreatePictureItem(AssetDatabase.LoadAssetAtPath<GameObject>(PicturePath).transform, parent));
        Assign(templates, "_checkboxItem", CreateCheckboxItem(AssetDatabase.LoadAssetAtPath<GameObject>(CheckboxPath).transform, parent));
        Assign(templates, "_tab", CreateTab(settings, parent));
        Assign(templates, "_tabScroll", CreateTabScroll(settings, parent));
        Assign(templates, "_category", CreateCategory(settings, parent));
        Assign(templates, "_window", CreateWindow(settings, parent));
        Assign(templates, "_tooltip", CreateTooltip(LabelOf(Row(settings, "Gameplay", "FOV")), parent));

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
    }



    private static GameObject CreateSetting(Transform row, Transform parent)
    {
        GameObject setting = Copy(row, parent, "Setting");
        Object.DestroyImmediate(setting.GetComponent<Setting>());
        Object.DestroyImmediate(setting.transform.Find("Interact").gameObject);

        TextMeshProUGUI label = LabelOf(setting.transform);
        label.text = "Setting";
        ShrinkToFit(label);
        label.enableWordWrapping = true;
        return setting;
    }

    private static CrabToggle CreateToggle(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Toggle");
        KeepPreferredWidth(control);

        CrabToggle toggle = control.AddComponent<CrabToggle>();
        Transform button = control.transform.Find("Button");
        Listen(button.GetComponent<Button>().onClick, toggle.Toggle);
        Assign(toggle, "_checkMark", button.Find("Toggle").gameObject);
        return toggle;
    }

    private static CrabSlider CreateSlider(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Slider");
        CrabSlider crabSlider = control.AddComponent<CrabSlider>();
        Slider slider = control.GetComponentInChildren<Slider>(true);
        Listen(slider.onValueChanged, crabSlider.ReadSlider);

        TextMeshProUGUI valueText = control.transform.Find("RawImage/Text (TMP)").GetComponent<TextMeshProUGUI>();
        ShrinkToFit(valueText);

        Assign(crabSlider, "_slider", slider);
        Assign(crabSlider, "_valueText", valueText);
        return crabSlider;
    }

    private static CrabScroll CreateScroll(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Scroll");
        CrabScroll scroll = control.AddComponent<CrabScroll>();

        Transform previous = control.transform.Find("Left");
        Transform next = control.transform.Find("Right");
        Listen(previous.GetComponent<Button>().onClick, scroll.ScrollToPrevious);
        Listen(next.GetComponent<Button>().onClick, scroll.ScrollToNext);

        TextMeshProUGUI text = control.transform.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();
        text.rectTransform.sizeDelta = new Vector2(ScrollTextWidth, ScrollTextHeight);
        ShrinkToFit(text);

        Assign(scroll, "_optionText", text);
        Assign(scroll, "_previousArrow", previous.GetComponent<RawImage>());
        Assign(scroll, "_nextArrow", next.GetComponent<RawImage>());
        return scroll;
    }

    private static CrabKeybind CreateKeybind(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Keybind");
        RectTransform controlTransform = (RectTransform)control.transform;
        controlTransform.sizeDelta = new Vector2(controlTransform.sizeDelta.x, KeybindHeight);

        CrabKeybind keybind = control.AddComponent<CrabKeybind>();
        Transform button = control.transform.Find("Button");
        Listen(button.GetComponent<Button>().onClick, keybind.Listen);

        ControlSetting listener = control.AddComponent<ControlSetting>();
        listener.keyText = button.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();
        ShrinkToFit(listener.keyText);

        Assign(keybind, "_unbindButton", CreateUnbindButton(button, keybind));
        Assign(keybind, "_listener", listener);
        return keybind;
    }

    private static GameObject CreateUnbindButton(Transform keyButton, CrabKeybind keybind)
    {
        GameObject unbindButton = Copy(keyButton, keyButton, "Unbind");
        Listen(unbindButton.GetComponent<Button>().onClick, keybind.Unbind);
        unbindButton.SetActive(false);

        RectTransform area = (RectTransform)unbindButton.transform;
        area.anchorMin = Vector2.right;
        area.anchorMax = Vector2.one;
        area.pivot = new Vector2(1f, 0.5f);
        area.anchoredPosition = Vector2.zero;
        area.sizeDelta = new Vector2(UnbindButtonWidth, 0f);

        TextMeshProUGUI text = unbindButton.GetComponentInChildren<TextMeshProUGUI>(true);
        text.text = "X";
        text.enableAutoSizing = false;
        text.fontSize = UnbindFontSize;

        TextMeshProUGUI keyText = keyButton.Find("Text (TMP)").GetComponent<TextMeshProUGUI>();
        keyText.margin += new Vector4(UnbindButtonWidth, 0f, UnbindButtonWidth, 0f);
        return unbindButton;
    }

    private static CrabButton CreateButton(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Button");
        KeepPreferredWidth(control);

        CrabButton crabButton = control.AddComponent<CrabButton>();
        Button button = control.GetComponentInChildren<Button>(true);
        Listen(button.onClick, crabButton.Press);

        TextMeshProUGUI text = control.GetComponentInChildren<TextMeshProUGUI>(true);
        Object.DestroyImmediate(text.GetComponent<ContentSizeFitter>());
        FillParent(text.rectTransform, ButtonTextPadding);
        ShrinkToFit(text);

        Assign(crabButton, "_button", button);
        Assign(crabButton, "_text", text);
        return crabButton;
    }

    private static CrabDropdown CreateDropdown(Transform row, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Dropdown");
        CrabDropdown crabDropdown = control.AddComponent<CrabDropdown>();

        TMP_Dropdown dropdown = control.GetComponentInChildren<TMP_Dropdown>(true);
        dropdown.ClearOptions();
        dropdown.itemText.enableWordWrapping = false;
        dropdown.itemText.overflowMode = TextOverflowModes.Ellipsis;
        dropdown.captionText.enableWordWrapping = false;
        dropdown.captionText.overflowMode = TextOverflowModes.Ellipsis;
        Listen(dropdown.onValueChanged, crabDropdown.ReadDropdown);

        ScrollRect list = dropdown.template.GetComponent<ScrollRect>();
        list.scrollSensitivity = ScrollSpeed;
        CrabDropdownList dropdownList = list.gameObject.AddComponent<CrabDropdownList>();
        Assign(dropdownList, "_dropdown", dropdown);
        Assign(dropdownList, "_scrollRect", list);

        Transform applyButton = control.transform.Find("Apply");
        Listen(applyButton.GetComponent<Button>().onClick, crabDropdown.Apply);

        Assign(crabDropdown, "_dropdown", dropdown);
        Assign(crabDropdown, "_applyButton", applyButton.gameObject);
        Assign(crabDropdown, "_applyText", FitApplyText(applyButton));
        return crabDropdown;
    }

    private static TextMeshProUGUI FitApplyText(Transform applyButton)
    {
        TextMeshProUGUI text = applyButton.GetComponentInChildren<TextMeshProUGUI>(true);
        FillParent(text.rectTransform, ApplyTextPadding);
        ShrinkToFit(text);
        return text;
    }

    private static CrabTextbox CreateTextbox(Transform row, Transform settings, Transform parent)
    {
        GameObject control = CopyControl(row, parent, "Textbox");
        CrabTextbox textbox = control.AddComponent<CrabTextbox>();

        TMP_InputField inputField = control.GetComponentInChildren<TMP_InputField>(true);
        RemoveListeners(inputField.onValueChanged);
        RemoveListeners(inputField.onSubmit);
        Listen(inputField.onEndEdit, textbox.ReadInputField);
        inputField.richText = false;
        inputField.textComponent.richText = false;
        inputField.textComponent.overflowMode = TextOverflowModes.Overflow;

        Scrollbar scrollBar = CopyScrollBar(settings, inputField.transform, Scrollbar.Direction.TopToBottom);
        RectTransform bar = (RectTransform)scrollBar.transform;
        bar.anchorMin = Vector2.right;
        bar.anchorMax = Vector2.one;
        bar.pivot = new Vector2(1f, 0.5f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(TextScrollBarWidth, 0f);
        scrollBar.gameObject.SetActive(false);

        scrollBar.handleRect.GetComponent<Image>().color = TextScrollBarColor;

        Assign(textbox, "_scrollBar", scrollBar);
        Assign(textbox, "_inputField", inputField);
        Assign(textbox, "_placeholder", inputField.placeholder.GetComponent<TextMeshProUGUI>());
        return textbox;
    }



    private static CrabText CreateText(Transform row, Transform parent)
    {
        GameObject textRow = CreateSetting(row, parent);
        textRow.name = "Text";
        Object.DestroyImmediate(textRow.GetComponent<RawImage>());

        TextMeshProUGUI text = LabelOf(textRow.transform);
        text.text = "Text";
        text.enableAutoSizing = false;
        text.fontSize = TextRowFontSize;
        text.color = TextRowColor;
        text.overflowMode = TextOverflowModes.Overflow;
        text.margin = Vector4.zero;

        CrabText crabText = textRow.AddComponent<CrabText>();
        Assign(crabText, "_text", text);
        return crabText;
    }



    private static CrabButton CreatePanelButton(Transform original, Transform parent)
    {
        GameObject control = Copy(original, parent, "Panel Button");
        CrabButton crabButton = control.AddComponent<CrabButton>();
        Button button = control.GetComponent<Button>();
        Listen(button.onClick, crabButton.Press);

        TextMeshProUGUI text = control.GetComponentInChildren<TextMeshProUGUI>(true);
        Object.DestroyImmediate(text.GetComponent<ContentSizeFitter>());
        FillParent(text.rectTransform, PanelButtonPadding);
        text.fontSizeMin = PanelMinimumFontSize;
        text.overflowMode = TextOverflowModes.Ellipsis;

        Assign(crabButton, "_button", button);
        Assign(crabButton, "_text", text);
        return crabButton;
    }

    private static CrabSlider CreatePanelSlider(TextMeshProUGUI label, Transform parent)
    {
        RawImage background = CreateImage("Panel Slider", parent, PanelSliderColor);
        background.rectTransform.sizeDelta = new Vector2(PanelSliderWidth, PanelSliderHeight);

        RawImage fill = CreateImage("Fill", background.transform, PanelSliderFillColor);
        FillParent(fill.rectTransform, 0f);

        RectTransform handleArea = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(background.transform, false);
        FillParent(handleArea, 0f);
        handleArea.sizeDelta = new Vector2(-PanelSliderHandleWidth, 0f);
        RawImage handle = CreateImage("Handle", handleArea, Color.white);
        FillParent(handle.rectTransform, 0f);
        handle.rectTransform.sizeDelta = new Vector2(PanelSliderHandleWidth, 0f);

        Slider slider = background.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;

        TextMeshProUGUI text = Copy(label.transform, background.transform, "Text (TMP)").GetComponent<TextMeshProUGUI>();
        FillParent(text.rectTransform, PanelButtonPadding);
        text.text = "Value";
        text.fontSize = PanelSliderFontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        ShrinkToFit(text);
        text.fontSizeMin = PanelMinimumFontSize;

        CrabSlider crabSlider = background.gameObject.AddComponent<CrabSlider>();
        Listen(slider.onValueChanged, crabSlider.ReadSlider);
        Assign(crabSlider, "_slider", slider);
        Assign(crabSlider, "_valueText", text);
        return crabSlider;
    }

    private static GameObject CreateFooter(Transform original, Transform parent)
    {
        GameObject footer = Copy(original, parent, "Footer");
        RemoveChildren(footer.transform.Find("Tabs"));
        return footer;
    }



    private static CrabGrid CreateGrid(GridLayoutGroup original, Transform parent)
    {
        GameObject gridObject = Copy(original.transform, parent, "Grid");
        RemoveChildren(gridObject.transform);
        foreach (ContentSizeFitter fitter in gridObject.GetComponents<ContentSizeFitter>())
            Object.DestroyImmediate(fitter);
        Object.DestroyImmediate(gridObject.GetComponent<LayoutElement>());

        GridLayoutGroup layout = gridObject.GetComponent<GridLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;

        CrabGrid grid = gridObject.AddComponent<CrabGrid>();
        Assign(grid, "_layout", layout);
        return grid;
    }

    private static CrabGridItem CreatePictureItem(Transform original, Transform parent)
    {
        GameObject itemObject = Copy(original, parent, "Picture Item");
        CrabGridItem item = itemObject.AddComponent<CrabGridItem>();
        Listen(itemObject.GetComponent<Button>().onClick, item.Click);

        TextMeshProUGUI text = itemObject.GetComponentInChildren<TextMeshProUGUI>(true);
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;

        Assign(item, "_nameText", text);
        RawImage picture = itemObject.GetComponent<RawImage>();
        picture.texture = null;
        Assign(item, "_picture", picture);
        Assign(item, "_unselectedShade", itemObject.transform.Find("Overlay").gameObject);
        return item;
    }

    private static CrabGridItem CreateCheckboxItem(Transform original, Transform parent)
    {
        GameObject itemObject = Copy(original, parent, "Checkbox Item");
        Object.DestroyImmediate(itemObject.GetComponent<Toggle>());
        Button button = itemObject.AddComponent<Button>();
        button.targetGraphic = itemObject.transform.Find("Background").GetComponent<Image>();

        CrabGridItem item = itemObject.AddComponent<CrabGridItem>();
        Listen(button.onClick, item.Click);

        TextMeshProUGUI text = itemObject.GetComponentInChildren<TextMeshProUGUI>(true);
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;

        Assign(item, "_nameText", text);
        Assign(item, "_selectedMark", itemObject.transform.Find("Background/Checkmark").gameObject);
        return item;
    }



    private static CrabTab CreateTab(Transform settings, Transform parent)
    {
        GameObject tabObject = Copy(settings.Find("Header/Tabs").GetChild(0), parent, "Tab");
        CrabTab tab = tabObject.AddComponent<CrabTab>();
        Listen(tabObject.GetComponent<Button>().onClick, tab.Select);

        TextMeshProUGUI text = tabObject.GetComponentInChildren<TextMeshProUGUI>(true);
        text.text = "Category";
        text.overflowMode = TextOverflowModes.Ellipsis;
        Assign(tab, "_text", text);
        return tab;
    }

    private static ScrollRect CreateTabScroll(Transform settings, Transform parent)
    {
        GameObject tabScroll = Copy(settings.Find("Header/Tabs"), parent, "Tab Scroll");
        RemoveChildren(tabScroll.transform);
        Object.DestroyImmediate(tabScroll.GetComponent<TopNavigate>());
        Object.DestroyImmediate(tabScroll.GetComponent<HorizontalLayoutGroup>());
        Object.DestroyImmediate(tabScroll.GetComponent<RawImage>());
        tabScroll.AddComponent<RectMask2D>();

        ScrollRect scroll = tabScroll.AddComponent<ScrollRect>();
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = -ScrollSpeed;
        scroll.horizontalScrollbar = CreateTabScrollBar(settings, tabScroll.transform);
        return scroll;
    }

    private static Scrollbar CreateTabScrollBar(Transform settings, Transform tabScroll)
    {
        Scrollbar scrollBar = CopyScrollBar(settings, tabScroll, Scrollbar.Direction.LeftToRight);
        RectTransform bar = (RectTransform)scrollBar.transform;
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.right;
        bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(0f, TabScrollBarHeight);

        scrollBar.handleRect.sizeDelta = new Vector2(0f, -TabScrollBarSpacing);
        scrollBar.handleRect.anchoredPosition = new Vector2(0f, -TabScrollBarSpacing / 2f);
        return scrollBar;
    }

    private static Scrollbar CopyScrollBar(Transform settings, Transform parent, Scrollbar.Direction direction)
    {
        GameObject copy = Copy(settings.Find("Gameplay/Container/ScrollBar"), parent, "ScrollBar");
        Object.DestroyImmediate(copy.GetComponent<LayoutElement>());

        Scrollbar scrollBar = copy.GetComponent<Scrollbar>();
        scrollBar.SetDirection(direction, false);
        FillParent(scrollBar.handleRect, 0f);
        return scrollBar;
    }

    private static GameObject CreateCategory(Transform settings, Transform parent)
    {
        GameObject category = Copy(settings.Find("Gameplay"), parent, "Category");
        RemoveChildren(category.transform.Find("Container/Content"));
        category.GetComponentInChildren<ScrollRect>(true).scrollSensitivity = ScrollSpeed;
        category.SetActive(false);
        return category;
    }

    private static CrabWindowFrame CreateWindow(Transform settings, Transform parent)
    {
        GameObject window = new GameObject("Window", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        window.transform.SetParent(parent, false);
        window.SetActive(false);
        window.GetComponent<RawImage>().color = BackdropColor;
        FillParent((RectTransform)window.transform, 0f);
        CrabWindowFrame frame = window.AddComponent<CrabWindowFrame>();

        GameObject panel = Copy(settings, window.transform, "Panel");
        Object.DestroyImmediate(panel.GetComponent<Settings>());
        panel.SetActive(true);

        Transform header = panel.transform.Find("Header");
        foreach (Transform category in panel.transform.Cast<Transform>().Where(child => child != header).ToArray())
            Object.DestroyImmediate(category.gameObject);

        TopNavigate tabs = header.Find("Tabs").GetComponent<TopNavigate>();
        RemoveChildren(tabs.transform);
        tabs.settingMenus = new GameObject[0];
        tabs.btns = new RawImage[0];
        tabs.useLastSelected = true;

        Button closeButton = header.Find("CloseBtn").GetComponentInChildren<Button>(true);
        Listen(closeButton.onClick, frame.Close);
        panel.GetComponent<EscapeUI>().backBtn = closeButton;

        RectTransform panelTransform = (RectTransform)panel.transform;
        panelTransform.sizeDelta += new Vector2(0f, TitleHeight + FrameSpacing);

        Assign(frame, "_tabs", tabs);
        Assign(frame, "_titleText", CreateTitle(LabelOf(Row(settings, "Gameplay", "FOV")), panel.transform));
        return frame;
    }

    private static TextMeshProUGUI CreateTitle(TextMeshProUGUI label, Transform panel)
    {
        GameObject title = Copy(label.transform, panel, "Title");
        title.transform.SetAsFirstSibling();

        LayoutElement layout = title.AddComponent<LayoutElement>();
        layout.minHeight = TitleHeight;
        layout.preferredHeight = TitleHeight;

        TextMeshProUGUI text = title.GetComponent<TextMeshProUGUI>();
        text.text = "Title";
        text.alignment = TextAlignmentOptions.Center;
        ShrinkToFit(text);
        text.margin += new Vector4(TitlePadding, 0f, TitlePadding, 0f);
        return text;
    }



    private static CrabTooltip CreateTooltip(TextMeshProUGUI label, Transform parent)
    {
        GameObject tooltipObject = new GameObject("Tooltip", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer), typeof(RawImage), typeof(LayoutElement));
        tooltipObject.transform.SetParent(parent, false);
        tooltipObject.SetActive(false);
        ((RectTransform)tooltipObject.transform).pivot = Vector2.up;
        tooltipObject.GetComponent<LayoutElement>().ignoreLayout = true;

        RawImage background = tooltipObject.GetComponent<RawImage>();
        background.color = TooltipColor;
        background.raycastTarget = false;

        TextMeshProUGUI text = Copy(label.transform, tooltipObject.transform, "Text").GetComponent<TextMeshProUGUI>();
        FillParent(text.rectTransform, TooltipPadding);
        text.text = "Tooltip";
        text.fontSize = TooltipFontSize;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        CrabTooltip tooltip = tooltipObject.AddComponent<CrabTooltip>();
        Assign(tooltip, "_canvas", tooltipObject.GetComponent<Canvas>());
        Assign(tooltip, "_text", text);
        return tooltip;
    }



    private static T FindInScene<T>(Scene scene) where T : Component
        => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

    private static Transform Row(Transform settings, string category, string label)
        => RowIn(settings.Find($"{category}/Container/Content"), label);

    private static Transform RowIn(Transform content, string label)
        => content.Cast<Transform>().First(row => LabelOf(row).text == label);

    private static TextMeshProUGUI LabelOf(Transform row)
        => row.Find("Text/Text (TMP)").GetComponent<TextMeshProUGUI>();

    private static GameObject CopyControl(Transform row, Transform parent, string name)
        => Copy(row.Find("Interact"), parent, name);

    private static GameObject Copy(Transform original, Transform parent, string name)
    {
        GameObject copy = Object.Instantiate(original.gameObject, parent);
        copy.name = name;
        return copy;
    }

    private static void MarkGameTexture(Graphic image, Object texture)
    {
        SerializedObject marker = new SerializedObject(image.gameObject.AddComponent<CrabGameTexture>());
        marker.FindProperty("_textureName").stringValue = texture.name;
        marker.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool IsGameTexture(Object asset)
        => asset != null && IsGameTexturePath(AssetDatabase.GetAssetPath(asset));

    private static bool IsGameTexturePath(string path)
        => path.StartsWith("Assets/") &&
            !path.StartsWith(CustomFolder) &&
            (typeof(Texture).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(path)) || AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Sprite));

    private static RawImage CreateImage(string name, Transform parent, Color color)
    {
        RawImage image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    private static void RemoveChildren(Transform parent)
    {
        for (int index = parent.childCount - 1; index >= 0; index--)
            Object.DestroyImmediate(parent.GetChild(index).gameObject);
    }

    private static void KeepPreferredWidth(GameObject control)
    {
        control.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
    }

    private static void ShrinkToFit(TextMeshProUGUI text)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = MinimumFontSize;
        text.fontSizeMax = text.fontSize;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.margin = new Vector4(0f, -TextOverhang, 0f, -TextOverhang);
    }

    private static void FillParent(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * -padding;
    }


    private static void Listen(UnityEventBase unityEvent, UnityAction listener)
    {
        RemoveListeners(unityEvent);
        UnityEventTools.AddVoidPersistentListener(unityEvent, listener);
    }

    private static void RemoveListeners(UnityEventBase unityEvent)
    {
        for (int index = unityEvent.GetPersistentEventCount() - 1; index >= 0; index--)
            UnityEventTools.RemovePersistentListener(unityEvent, index);
    }

    private static void Assign(Component component, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(component);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null)
            throw new InvalidOperationException($"{component.GetType().Name} has no field {field}.");

        property.objectReferenceValue = value;
        if (property.objectReferenceValue != value || value == null)
            throw new InvalidOperationException($"{component.GetType().Name}.{field} can't hold {value}.");

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}