using System;
using System.Collections.Generic;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

/// <summary>The main menu or the pause menu, whose buttons are on the left side of the screen.</summary>
public sealed class CrabButtonMenu
{
    private const string ButtonsPath = "BtnsPanel";
    private const string TemplateText = "Settings";
    private const float SpaceBelowButtons = 40f;


    private readonly GameObject _menu;
    private readonly RectTransform _buttons;
    private readonly VerticalLayoutGroup _layout;
    private readonly GameObject _template;
    private readonly float _gameHeight;
    private readonly float _gameTop;
    private readonly float _gameLeft;

    private bool _isHidden;


    internal static CrabButtonMenu Current { get; private set; }


    internal CrabButtonMenu(GameObject menu)
    {
        Current = this;
        _menu = menu;
        _buttons = menu.transform.Find(ButtonsPath).GetComponent<RectTransform>();
        _layout = _buttons.GetComponent<VerticalLayoutGroup>();
        _template = FindButton(TemplateText).gameObject;
        _gameHeight = MeasureHeight();
        _gameTop = FindTop();
        _gameLeft = _buttons.anchoredPosition.x;
    }


    public CrabMenuButton AddButton(string text, Place at = default)
    {
        int position = at.FindIndex(_buttons.childCount, otherText => FindButton(otherText).GetSiblingIndex());

        CrabMenuButton button = UnityEngine.Object.Instantiate(_template, _buttons).AddComponent<CrabMenuButton>();
        button.name = text;
        button.transform.SetSiblingIndex(position);
        button.Connect(this, text);
        FitButtons();
        return button;
    }


    internal static void ForgetOldScene()
    {
        Current = null;
    }

    internal void Hide()
    {
        if (!_menu.activeSelf)
            return;

        _menu.SetActive(false);
        _isHidden = true;
    }

    internal void Restore()
    {
        if (!_isHidden)
            return;

        _menu.SetActive(true);
        _isHidden = false;
    }

    /// <summary>The game's buttons overflow their panel, which the layout only keeps in place when the panel is as high as they are.</summary>
    internal void FitButtons()
    {
        float height = MeasureHeight();
        float lowestBottom = SpaceBelowButtons - _buttons.parent.GetComponent<RectTransform>().rect.height / 2f;

        float scale = 1f;
        if (height > _gameHeight)
            scale = Mathf.Min(1f, (_gameTop - lowestBottom) / height);

        RectOffset padding = _layout.padding;
        float panelHeight = height + padding.vertical;
        _buttons.sizeDelta = new(_buttons.sizeDelta.x, panelHeight);
        _buttons.localScale = new(scale, scale, 1f);
        _buttons.anchoredPosition = new(_gameLeft + padding.left * (1f - scale), _gameTop + (padding.top - panelHeight / 2f) * scale);
    }

    private float FindTop()
    {
        RectOffset padding = _layout.padding;
        float spaceLeft = Mathf.Max(0f, _buttons.sizeDelta.y - padding.vertical - _gameHeight);
        return _buttons.anchoredPosition.y + _buttons.sizeDelta.y / 2f - padding.top - spaceLeft / 2f;
    }

    private float MeasureHeight()
    {
        float height = -_layout.spacing;
        for (int index = 0; index < _buttons.childCount; index++)
        {
            GameObject child = _buttons.GetChild(index).gameObject;
            if (child.activeSelf)
                height += child.GetComponent<RectTransform>().sizeDelta.y + _layout.spacing;
        }

        return height;
    }

    private Transform FindButton(string text)
    {
        for (int index = 0; index < _buttons.childCount; index++)
        {
            Transform button = _buttons.GetChild(index);
            if (button.GetComponent<Button>() != null && button.gameObject.GetComponentInChildren<TextMeshProUGUI>(true).text.Trim() == text)
                return button;
        }

        throw new KeyNotFoundException($"This menu has no button named \"{text}\".");
    }
}

public sealed class CrabMenuButton(IntPtr pointer) : MonoBehaviour(pointer)
{
    private CrabButtonMenu _menu;
    private TextMeshProUGUI _text;


    [HideFromIl2Cpp]
    public event Action Pressed;

    /// <summary>The game centers its texts and moves each by hand so that they line up on the left.</summary>
    [HideFromIl2Cpp]
    public string Text
    {
        get => _text.text;
        set
        {
            float addedWidth = _text.GetPreferredValues(value).x - _text.GetPreferredValues(_text.text).x;
            _text.text = value;
            _text.rectTransform.anchoredPosition += new Vector2(addedWidth / 2f, 0f);
        }
    }

    [HideFromIl2Cpp]
    public bool IsVisible
    {
        get => gameObject.activeSelf;
        set
        {
            gameObject.SetActive(value);
            _menu.FitButtons();
        }
    }


    [HideFromIl2Cpp]
    internal void Connect(CrabButtonMenu menu, string text)
    {
        _menu = menu;
        _text = gameObject.GetComponentInChildren<TextMeshProUGUI>(true);
        _text.enableWordWrapping = false;
        Text = text;

        Button button = GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(new Action(() => Pressed?.Invoke()));
    }
}