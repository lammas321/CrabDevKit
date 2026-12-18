using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnhollowerBaseLib;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CrabDevKit.Utilities;

public class CrabMenu
{
    private const float TabWidth = 150f;
    private const int MaximumFittedTabs = 7;
    private const float TabsShownWhileScrolling = 6.5f;
    private const string FooterPath = "Footer";
    private const string FooterButtonsPath = "Tabs";


    private readonly Transform _panel;
    private readonly TopNavigate _tabs;
    private readonly float _tabStripWidth;
    private readonly List<CrabCategory> _categories = [];

    private ScrollRect _tabScroll;
    private float _tabScrollBarHeight;


    public event Action CategorySelected;

    public IReadOnlyList<CrabCategory> Categories
        => _categories;

    public CrabCategory SelectedCategory
        => _categories.Find(category => category.GameObject.activeSelf);


    internal CrabMenu(Transform panel, TopNavigate tabs)
    {
        _panel = panel;
        _tabs = tabs;
        _tabStripWidth = tabs.GetComponent<RectTransform>().sizeDelta.x;

        for (int index = 0; index < tabs.settingMenus.Length; index++)
            _categories.Add(new(this, tabs.btns[index].gameObject, tabs.settingMenus[index], isAdded: false));

        panel.gameObject.AddComponent<CrabTooltipArea>();
        tabs.gameObject.AddComponent<CrabTabsLink>().Selected += () => CategorySelected?.Invoke();
    }


    public CrabCategory GetCategory(string name)
        => _categories.Find(category => category.Name == name) ?? throw new KeyNotFoundException($"This menu has no category named \"{name}\".");

    public CrabCategory CreateCategory(string name, Place at = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("The name can't be null or empty.", nameof(name));

        if (_categories.Exists(category => category.Name == name))
            throw new ArgumentException($"This menu already has a category named \"{name}\".", nameof(name));

        int tabPosition = at.FindIndex(_tabs.transform.childCount, otherName => GetCategory(otherName).Tab.transform.GetSiblingIndex());

        CrabUiTemplates templates = CrabUi.Templates;
        CrabTab tab = CrabUiTemplates.Copy(templates.Tab, _tabs.transform);
        tab.Connect(_tabs, _categories.Count, name);
        tab.transform.SetSiblingIndex(tabPosition);

        GameObject content = Object.Instantiate(templates.Category, _panel);
        content.name = name;
        if (_categories.Count > 0)
            content.transform.SetSiblingIndex(_categories[^1].GameObject.transform.GetSiblingIndex() + 1);
        else
            _panel.Find(FooterPath)?.SetAsLastSibling();

        RawImage tabImage = tab.GetComponent<RawImage>();
        tabImage.color = _tabs.idleColor;
        _tabs.btns = new Il2CppReferenceArray<RawImage>([.. _tabs.btns, tabImage]);
        _tabs.settingMenus = new Il2CppReferenceArray<GameObject>([.. _tabs.settingMenus, content]);

        CrabCategory category = new(this, tab.gameObject, content, isAdded: true);
        _categories.Add(category);
        FitTabs();

        if (_categories.Count == 1)
            _tabs.Select(0);

        return category;
    }

    public CrabButton AddFooterButton(string text, Place at = default)
    {
        CrabUiTemplates templates = CrabUi.Templates;
        Transform footer = _panel.Find(FooterPath);
        if (footer == null)
        {
            footer = Object.Instantiate(templates.Footer, _panel).transform;
            footer.name = FooterPath;
        }

        Transform buttons = footer.Find(FooterButtonsPath);
        int position = at.FindIndex(buttons.childCount, otherText => GetFooterButton(buttons, otherText).GetSiblingIndex());

        CrabButton button = CrabUiTemplates.Copy(templates.PanelButton, buttons);
        button.gameObject.AddComponent<CrabAddedRow>();
        button.transform.SetSiblingIndex(position);
        button.name = text;
        button.Text = text;
        return button;
    }


    private static Transform GetFooterButton(Transform buttons, string text)
    {
        for (int index = 0; index < buttons.childCount; index++)
            if (buttons.GetChild(index).gameObject.GetComponentInChildren<TextMeshProUGUI>(true).text == text)
                return buttons.GetChild(index);

        throw new KeyNotFoundException($"This menu has no footer button named \"{text}\".");
    }

    internal void SelectVisibleCategory()
    {
        FitTabs();
        if (!_categories[0].IsVisible)
            _tabs.useLastSelected = true;

        if (_categories.Exists(category => category.IsVisible && category.GameObject.activeSelf))
            return;

        int firstVisible = _categories.FindIndex(category => category.IsVisible);
        if (firstVisible >= 0)
            _tabs.Select(firstVisible);
        else
            _categories.ForEach(category => category.GameObject.SetActive(false));
    }

    private void FitTabs()
    {
        int visibleTabCount = Math.Max(1, _categories.Count(category => category.IsVisible));
        bool mustScroll = visibleTabCount > MaximumFittedTabs;

        float width = Mathf.Min(TabWidth, _tabStripWidth / visibleTabCount);
        if (mustScroll)
            width = _tabStripWidth / TabsShownWhileScrolling;

        if (mustScroll || _tabScroll != null)
            ScrollTabs(width * visibleTabCount, mustScroll);

        foreach (CrabCategory category in _categories)
        {
            RectTransform tab = category.Tab.GetComponent<RectTransform>();
            tab.sizeDelta = new(width, tab.sizeDelta.y);
        }
    }

    private void ScrollTabs(float contentWidth, bool canScroll)
    {
        RectTransform tabs = _tabs.GetComponent<RectTransform>();
        if (_tabScroll == null)
        {
            _tabScroll = CrabUiTemplates.Copy(CrabUi.Templates.TabScroll, tabs.parent);
            _tabScroll.transform.SetSiblingIndex(tabs.GetSiblingIndex());
            _tabScroll.content = tabs;
            _tabScrollBarHeight = _tabScroll.horizontalScrollbar.GetComponent<RectTransform>().sizeDelta.y;

            tabs.SetParent(_tabScroll.transform, false);
            tabs.anchorMin = Vector2.zero;
            tabs.anchorMax = Vector2.up;
            tabs.pivot = new(0f, 0.5f);
            tabs.anchoredPosition = Vector2.zero;
        }

        _tabScroll.horizontal = canScroll;
        if (canScroll)
            PlaceTabs(tabs, tabs.anchoredPosition.x, contentWidth, _tabScrollBarHeight);
        else
            PlaceTabs(tabs, 0f, contentWidth, 0f);
    }

    private static void PlaceTabs(RectTransform tabs, float position, float width, float spaceBelow)
    {
        tabs.anchoredPosition = new(position, spaceBelow / 2f);
        tabs.sizeDelta = new(width, -spaceBelow);
    }
}



public readonly struct Place
{
    private enum Side
    {
        Last,
        First,
        Before,
        After
    }


    private readonly Side _side;
    private readonly string _name;


    public static Place First => new(Side.First, null);
    public static Place Last => default;


    private Place(Side side, string name)
    {
        _side = side;
        _name = name;
    }


    public static Place Before(string name)
        => new(Side.Before, name ?? throw new ArgumentNullException(nameof(name)));

    public static Place After(string name)
        => new(Side.After, name ?? throw new ArgumentNullException(nameof(name)));


    internal int FindIndex(int count, Func<string, int> findIndexOf)
        => _side switch
        {
            Side.First => 0,
            Side.Before => findIndexOf(_name),
            Side.After => findIndexOf(_name) + 1,
            _ => count
        };
}



public sealed class CrabCategory
{
    private const string ContentPath = "Container/Content";


    private readonly CrabMenu _menu;
    private readonly Transform _content;
    private readonly bool _isAdded;


    public string Name { get; }
    public GameObject Tab { get; }
    public GameObject GameObject { get; }

    public bool IsVisible
    {
        get => Tab.activeSelf;
        set
        {
            if (!_isAdded)
                throw new InvalidOperationException($"The {Name} category is one of the game's own, so it can only be added to.");

            if (value == IsVisible)
                return;

            Tab.SetActive(value);
            _menu.SelectVisibleCategory();
        }
    }

    public bool HasSettings
        => _content != null;

    public IReadOnlyList<CrabSetting> Settings
    {
        get
        {
            if (!HasSettings)
                return [];

            return [.. Enumerable.Range(0, _content.childCount).Select(index => new CrabSetting(_content.GetChild(index).gameObject))];
        }
    }


    internal CrabCategory(CrabMenu menu, GameObject tab, GameObject gameObject, bool isAdded)
    {
        _menu = menu;
        _isAdded = isAdded;
        Name = CrabTab.RemoveBreaks(tab.GetComponentInChildren<TextMeshProUGUI>(true).text).Trim();
        Tab = tab;
        GameObject = gameObject;
        _content = gameObject.transform.Find(ContentPath);
        if (HasSettings)
            CrabScrollArea.KeepPosition(_content.parent);
    }


    public CrabSetting GetSetting(string label)
        => Settings.Where(setting => setting.Label == label).OrderByDescending(setting => setting.GameObject.activeSelf).FirstOrDefault() ??
            throw new KeyNotFoundException($"The {Name} category has no setting labelled \"{label}\".");

    public CrabSetting CreateSetting(string label, Place at = default)
    {
        GameObject row = CreateRow(CrabUi.Templates.Setting, label, at);
        return new(row) { Label = label };
    }

    public CrabText AddHeading(string text, Place at = default)
    {
        CrabText heading = AddText(text, at);
        heading.ShowAsHeading();
        return heading;
    }

    public CrabText AddText(string text, Place at = default)
    {
        CrabText row = CreateRow(CrabUi.Templates.Text.gameObject, text, at).GetComponent<CrabText>();
        row.Text = text;
        return row;
    }


    public CrabToggle AddToggle(string label, bool value, Place at = default)
        => AddRow(label, at, setting => setting.AddToggle(value));

    public CrabSlider AddSlider(string label, float value, float minimum, float maximum, int decimals = 0, float step = 0f, string unit = "", Place at = default)
        => AddRow(label, at, setting => setting.AddSlider(value, minimum, maximum, decimals, step, unit));

    public CrabScroll AddScroll(string label, IReadOnlyList<string> options, int value, Place at = default)
        => AddRow(label, at, setting => setting.AddScroll(options, value));

    public CrabKeybind AddKeybind(string label, KeyCode value, bool canUnbind = true, Place at = default)
        => AddRow(label, at, setting => setting.AddKeybind(value, canUnbind));

    public CrabButton AddButton(string label, string text, Place at = default)
        => AddRow(label, at, setting => setting.AddButton(text));

    public CrabDropdown AddDropdown(string label, IReadOnlyList<string> options, int value, bool hasApplyButton = false, Place at = default)
        => AddRow(label, at, setting => setting.AddDropdown(options, value, hasApplyButton));

    public CrabTextbox AddTextbox(string label, string value, string placeholder = "", int lines = 1, Place at = default)
        => AddRow(label, at, setting => setting.AddTextbox(value, placeholder, lines));


    public CrabGrid AddCheckboxes(IReadOnlyList<string> options, IReadOnlyCollection<int> selected, Place at = default)
        => AddGrid(CrabUi.Templates.CheckboxItem, options, [], selected, at);

    public CrabGrid AddPictures(IReadOnlyList<string> options, IReadOnlyList<Texture> pictures, IReadOnlyCollection<int> selected, Place at = default)
    {
        if (pictures.Count != options.Count)
            throw new ArgumentException($"There are {options.Count} options but {pictures.Count} pictures.", nameof(pictures));

        return AddGrid(CrabUi.Templates.PictureItem, options, pictures, selected, at);
    }


    private GameObject CreateRow(GameObject template, string name, Place at)
    {
        if (!HasSettings)
            throw new InvalidOperationException($"The {Name} category doesn't hold settings, so nothing can be added to it.");

        int position = at.FindIndex(_content.childCount, otherLabel => GetSetting(otherLabel).GameObject.transform.GetSiblingIndex());
        GameObject row = Object.Instantiate(template, _content);
        row.name = name;
        row.AddComponent<CrabAddedRow>();
        row.transform.SetSiblingIndex(position);
        return row;
    }

    private CrabGrid AddGrid(CrabGridItem template, IReadOnlyList<string> options, IReadOnlyList<Texture> pictures, IReadOnlyCollection<int> selected, Place at)
    {
        CrabOptions.Check(options);
        CrabGrid.CheckSelected(selected, options.Count);

        CrabGrid grid = CreateRow(CrabUi.Templates.Grid.gameObject, "Grid", at).GetComponent<CrabGrid>();
        grid.Fill(template, options, pictures, selected);
        return grid;
    }

    private T AddRow<T>(string label, Place at, Func<CrabSetting, T> addControl)
    {
        CrabSetting setting = CreateSetting(label, at);
        try
        {
            return addControl(setting);
        }
        catch
        {
            Object.DestroyImmediate(setting.GameObject);
            throw;
        }
    }
}



public sealed class CrabSetting
{
    private const float VerticalPadding = 10f;
    private const float DisabledOpacity = 0.4f;
    private const string LabelPath = "Text/Text (TMP)";


    private readonly TextMeshProUGUI _labelText;


    public GameObject GameObject { get; }

    public string Label
    {
        get
        {
            if (_labelText == null)
                return string.Empty;

            return _labelText.text.Split('\n')[0].Trim();
        }
        set
        {
            RequireAdded();
            RequireLabel();

            CrabDescription description = _labelText.GetComponent<CrabDescription>();
            if (description == null)
                _labelText.text = value ?? string.Empty;
            else
                description.Show(value, description.Text);
        }
    }

    public string Description
    {
        get
        {
            if (_labelText == null)
                return null;

            CrabDescription description = _labelText.GetComponent<CrabDescription>();
            if (description == null)
                return null;

            return description.Text;
        }
        set
        {
            RequireAdded();
            RequireLabel();

            CrabDescription description = _labelText.GetComponent<CrabDescription>() ?? _labelText.gameObject.AddComponent<CrabDescription>();
            description.Show(Label, value);
        }
    }

    public string Tooltip
    {
        get => CrabRowTooltip.Read(GameObject);
        set => CrabRowTooltip.Write(GameObject, value);
    }

    public bool IsVisible
    {
        get => GameObject.activeSelf;
        set
        {
            RequireAdded();
            GameObject.SetActive(value);
        }
    }

    public bool IsEnabled
    {
        get
        {
            CanvasGroup group = GameObject.GetComponent<CanvasGroup>();
            return group == null || group.interactable;
        }
        set
        {
            RequireAdded();
            if (value == IsEnabled)
                return;

            CanvasGroup group = GameObject.GetComponent<CanvasGroup>() ?? GameObject.AddComponent<CanvasGroup>();
            if (!value)
                Deselect();

            foreach (Selectable selectable in GameObject.GetComponentsInChildren<Selectable>(true))
                KeepColorWhenDisabled(selectable);

            group.interactable = value;
            if (value)
                group.alpha = 1f;
            else
                group.alpha = DisabledOpacity;
        }
    }


    internal CrabSetting(GameObject gameObject)
    {
        GameObject = gameObject;
        Transform label = gameObject.transform.Find(LabelPath);
        if (label != null)
            _labelText = label.GetComponent<TextMeshProUGUI>();
    }


    internal static CrabSetting Of(Component control)
    {
        if (control.GetComponent<CrabAddedRow>() != null)
            return new(control.gameObject);

        return new(control.transform.parent.gameObject);
    }


    public void Remove()
    {
        RequireAdded();
        GameObject.SetActive(false);
        GameObject.transform.SetParent(null, false);
        Object.Destroy(GameObject);
    }


    public CrabToggle AddToggle(bool value)
    {
        CrabToggle toggle = AddControl(CrabUi.Templates.Toggle);
        toggle.Show(value);
        return toggle;
    }

    public CrabSlider AddSlider(float value, float minimum, float maximum, int decimals = 0, float step = 0f, string unit = "")
    {
        CrabSlider.CheckRange(minimum, maximum, decimals, step);
        CrabSlider.CheckValue(value);

        CrabSlider slider = AddControl(CrabUi.Templates.Slider);
        slider.SetRange(minimum, maximum, decimals, step, unit);
        slider.Show(value);
        return slider;
    }

    public CrabScroll AddScroll(IReadOnlyList<string> options, int value)
    {
        CrabOptions.Check(options);

        CrabScroll scroll = AddControl(CrabUi.Templates.Scroll);
        scroll.SetOptions(options, value);
        return scroll;
    }

    public CrabKeybind AddKeybind(KeyCode value, bool canUnbind = true)
    {
        CrabKeybind keybind = AddControl(CrabUi.Templates.Keybind);
        keybind.Connect(Label);
        keybind.Show(value);
        keybind.CanUnbind = canUnbind;
        return keybind;
    }

    public CrabButton AddButton(string text)
    {
        CrabButton button = AddControl(CrabUi.Templates.Button);
        button.Text = text;
        return button;
    }

    public CrabDropdown AddDropdown(IReadOnlyList<string> options, int value, bool hasApplyButton = false)
    {
        CrabOptions.Check(options);

        CrabDropdown dropdown = AddControl(CrabUi.Templates.Dropdown);
        dropdown.SetOptions(options, value);
        dropdown.HasApplyButton = hasApplyButton;
        return dropdown;
    }

    public CrabTextbox AddTextbox(string value, string placeholder = "", int lines = 1)
    {
        CrabTextbox.CheckLines(lines);

        CrabTextbox textbox = AddControl(CrabUi.Templates.Textbox);
        textbox.AllowLines(lines);
        GrowToFit(textbox);
        textbox.Show(value);
        textbox.Placeholder = placeholder;
        return textbox;
    }


    private void RequireAdded()
    {
        if (GameObject.GetComponent<CrabAddedRow>() == null)
            throw new InvalidOperationException($"\"{Label}\" is one of the game's own settings, so it can only be added to.");
    }

    private void RequireLabel()
    {
        if (_labelText == null)
            throw new InvalidOperationException("This control has no label.");
    }

    private void Deselect()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.alreadySelecting || eventSystem.currentSelectedGameObject == null)
            return;

        if (eventSystem.currentSelectedGameObject.transform.IsChildOf(GameObject.transform))
            eventSystem.SetSelectedGameObject(null);
    }

    private static void KeepColorWhenDisabled(Selectable selectable)
    {
        ColorBlock colors = selectable.colors;
        colors.disabledColor = colors.normalColor;
        selectable.colors = colors;
    }

    private T AddControl<T>(T template) where T : Component
    {
        T control = CrabUiTemplates.Copy(template, GameObject.transform);
        GrowToFit(control);
        return control;
    }

    private void GrowToFit(Component control)
    {
        RectTransform row = GameObject.GetComponent<RectTransform>();
        float neededHeight = control.GetComponent<RectTransform>().sizeDelta.y + VerticalPadding;
        row.sizeDelta = new(row.sizeDelta.x, Mathf.Max(row.sizeDelta.y, neededHeight));
    }
}



internal sealed class CrabAddedRow(IntPtr pointer) : MonoBehaviour(pointer);

internal sealed class CrabDescription(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const string Format = "{0}\n<size=18><color=#CCCCD9>{1}</color></size>";
    private const float VerticalPadding = 10f;


    private bool _hasStarted;
    private float _fittedWidth;
    private float _minimumHeight;


    [HideFromIl2Cpp]
    public string Text { get; private set; }


    private void Start()
    {
        _hasStarted = true;
        _minimumHeight = GetRow().sizeDelta.y;
        FitHeight();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_hasStarted && GetComponent<RectTransform>().rect.width != _fittedWidth)
            FitHeight();
    }

    [HideFromIl2Cpp]
    public void Show(string label, string description)
    {
        Text = description;
        TextMeshProUGUI labelText = GetComponent<TextMeshProUGUI>();
        if (string.IsNullOrWhiteSpace(description))
            labelText.text = label;
        else
            labelText.text = string.Format(Format, label, description);

        if (_hasStarted)
            FitHeight();
    }

    private void FitHeight()
    {
        _fittedWidth = GetComponent<RectTransform>().rect.width;
        TextMeshProUGUI labelText = GetComponent<TextMeshProUGUI>();
        float textHeight = labelText.GetPreferredValues(labelText.text, _fittedWidth, Mathf.Infinity).y;

        RectTransform row = GetRow();
        row.sizeDelta = new(row.sizeDelta.x, Mathf.Max(_minimumHeight, Mathf.Ceil(textHeight) + VerticalPadding));
        LayoutRebuilder.MarkLayoutForRebuild(row.parent.GetComponent<RectTransform>());
    }

    [HideFromIl2Cpp]
    private RectTransform GetRow()
        => transform.parent.parent.GetComponent<RectTransform>();
}

internal sealed class CrabTabsLink(IntPtr pointer) : MonoBehaviour(pointer)
{
    [HideFromIl2Cpp]
    public event Action Selected;


    [HideFromIl2Cpp]
    public void AnnounceSelected()
    {
        Selected?.Invoke();
    }
}

[InjectSerializedFields]
internal sealed class CrabTab(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const string InvisibleBreak = "\u200B";
    private const string BetweenWords = "(?<=[a-z])(?=[A-Z])";


    [InjectedSerializeField]
    private TextMeshProUGUI _text;

    private TopNavigate _tabs;
    private int _index;


    [HideFromIl2Cpp]
    public void Connect(TopNavigate tabs, int index, string text)
    {
        _tabs = tabs;
        _index = index;
        _text.text = Regex.Replace(text, BetweenWords, InvisibleBreak);
        name = text;
    }

    public void Select()
    {
        _tabs.Select(_index);
    }


    [HideFromIl2Cpp]
    public static string RemoveBreaks(string text)
        => text.Replace(InvisibleBreak, string.Empty);
}