using CrabDevKit.Intermediary;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CrabDevKit.Utilities;

/// <summary>A player's row in the player list. What's added to it stays through the game's own updates of the row.</summary>
public sealed class CrabPlayerRow
{
    private const float MinimumColumnWidth = 50f;
    private const float MinimumFontSize = 18f;

    private static readonly HashSet<CrabPlayerRow> _rows = [];


    private readonly PlayerListingPrefab _listing;
    private readonly bool _isGameNameRich;
    private readonly List<CrabPlayerText> _tags = [];
    private readonly List<CrabPlayerText> _statuses = [];

    private string _gameName;
    private string _gameStatus;
    private Color _gameBackgroundColor;
    private Color? _backgroundColor;


    /// <summary>The game updated the row, which it does when the player list opens and every 7 seconds while it's open.</summary>
    public event Action Updated;

    /// <summary>The player left, or the map changed.</summary>
    public event Action Removed;

    public GameObject GameObject
        => _listing.gameObject;

    public ulong ClientId
        => _listing.get_deobf_clientId();

    public bool IsSpectator
        => !GameManager.Instance.activePlayers.ContainsKey(ClientId);

    public string Tooltip
    {
        get => CrabRowTooltip.Read(GameObject);
        set => CrabRowTooltip.Write(GameObject, value);
    }

    /// <summary>Null shows the game's own color, which is gray for dead players and spectators.</summary>
    public Color? BackgroundColor
    {
        get => _backgroundColor;
        set
        {
            _backgroundColor = value;
            Show();
        }
    }


    private CrabPlayerRow(PlayerListingPrefab listing)
    {
        _listing = listing;
        _isGameNameRich = listing.username.richText;
        ReadGameValues();
        listing.gameObject.AddComponent<CrabPlayerRowLink>().Row = this;
        ShrinkToFit(listing.username);
        ShrinkToFit(listing.score);
        _rows.Add(this);
    }


    /// <summary>Shown after the name.</summary>
    public CrabPlayerText AddTag(string text, Color? color = null)
        => AddText(_tags, text, color);

    /// <summary>Shown in the column that says Dead for dead players.</summary>
    public CrabPlayerText AddStatus(string text, Color? color = null)
        => AddText(_statuses, text, color);

    public CrabPlayerIcon AddIcon(Texture texture)
    {
        Transform row = _listing.transform;
        float neededWidth = _listing.icon.GetComponent<RectTransform>().sizeDelta.x + row.GetComponent<HorizontalLayoutGroup>().spacing;
        RectTransform shrunkColumn = new TMP_Text[] { _listing.ping, _listing.score, _listing.username }
            .Select(column => column.rectTransform)
            .First(column => column.sizeDelta.x - neededWidth >= MinimumColumnWidth);
        shrunkColumn.sizeDelta -= new Vector2(neededWidth, 0f);

        RawImage image = Object.Instantiate(_listing.icon.gameObject, row).GetComponent<RawImage>();
        image.transform.SetSiblingIndex(_listing.manageButton.GetSiblingIndex());
        image.name = "Added Icon";
        image.enabled = true;
        image.color = Color.white;
        return new(image) { Texture = texture };
    }


    internal static void Update(PlayerListingPrefab listing, Action<CrabPlayerRow> announceCreated)
    {
        CrabPlayerRowLink link = listing.GetComponent<CrabPlayerRowLink>();
        if (link == null)
        {
            announceCreated(new(listing));
            return;
        }

        link.Row.ReadGameValues();
        link.Row.Show();
        link.Row.Updated?.Invoke();
    }

    internal static void NotifyAllRemoved()
    {
        foreach (CrabPlayerRow row in _rows.ToArray())
            row.NotifyRemoved();
    }

    internal void NotifyRemoved()
    {
        if (_rows.Remove(this))
            Removed?.Invoke();
    }

    private CrabPlayerText AddText(List<CrabPlayerText> texts, string text, Color? color)
    {
        CrabPlayerText added = new(Show, text, color);
        texts.Add(added);
        Show();
        return added;
    }

    private void ReadGameValues()
    {
        _gameName = _listing.username.text;
        _gameStatus = _listing.score.text;
        _gameBackgroundColor = _listing.background.color;
    }

    private void Show()
    {
        ShowName();
        _listing.score.text = Join(", ", _gameStatus, _statuses);
        _listing.background.color = _backgroundColor ?? _gameBackgroundColor;
    }

    private void ShowName()
    {
        bool needsRichText = !_isGameNameRich && _tags.Count > 0;
        string name = _gameName;
        if (needsRichText)
            name = CrabRichText.Escape(name);

        _listing.username.richText = _isGameNameRich || needsRichText;
        _listing.username.text = Join(" ", name, _tags);
    }

    private static string Join(string separator, string gameText, List<CrabPlayerText> texts)
        => string.Join(separator, texts.Select(text => text.Format()).Prepend(gameText).Where(text => !string.IsNullOrEmpty(text)));

    private static void ShrinkToFit(TMP_Text text)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = MinimumFontSize;
        text.fontSizeMax = text.fontSize;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
    }
}

public sealed class CrabPlayerText
{
    private readonly Action _changed;

    private string _text;
    private Color? _color;


    /// <summary>Null or empty hides it.</summary>
    public string Text
    {
        get => _text;
        set
        {
            _text = value;
            _changed();
        }
    }

    public Color? Color
    {
        get => _color;
        set
        {
            _color = value;
            _changed();
        }
    }


    internal CrabPlayerText(Action changed, string text, Color? color)
    {
        _changed = changed;
        _text = text;
        _color = color;
    }


    internal string Format()
    {
        if (string.IsNullOrEmpty(_text) || _color == null)
            return _text;

        Color32 color = _color.Value;
        return $"<color=#{color.r:X2}{color.g:X2}{color.b:X2}{color.a:X2}>{_text}</color>";
    }
}

public sealed class CrabPlayerIcon
{
    private readonly RawImage _image;
    private readonly Button _button;

    private Action _pressed;


    /// <summary>The icon can only be clicked while something listens to this.</summary>
    public event Action Pressed
    {
        add
        {
            _pressed += value;
            _button.enabled = _pressed != null;
        }
        remove
        {
            _pressed -= value;
            _button.enabled = _pressed != null;
        }
    }

    public Texture Texture
    {
        get => _image.texture;
        set => _image.texture = value;
    }

    public Color Color
    {
        get => _image.color;
        set => _image.color = value;
    }

    /// <summary>A hidden icon keeps its space, so the rest of the row stays where it is.</summary>
    public bool IsVisible
    {
        get => _image.enabled;
        set => _image.enabled = value;
    }

    public string Tooltip
    {
        get => CrabRowTooltip.Read(_image.gameObject);
        set => CrabRowTooltip.Write(_image.gameObject, value);
    }


    internal CrabPlayerIcon(RawImage image)
    {
        _image = image;
        _button = image.gameObject.AddComponent<Button>();
        _button.targetGraphic = image;
        _button.enabled = false;
        _button.onClick.AddListener(new Action(() => _pressed?.Invoke()));
    }
}

internal sealed class CrabPlayerRowLink(IntPtr pointer) : MonoBehaviour(pointer)
{
    [HideFromIl2Cpp]
    public CrabPlayerRow Row { get; set; }


    private void OnDestroy()
    {
        Row.NotifyRemoved();
    }
}

/// <summary>Unity never calls OnDestroy on rows made while the list was closed if it isn't opened before the map changes, so the list removes those.</summary>
internal sealed class CrabPlayerListLink(IntPtr pointer) : MonoBehaviour(pointer)
{
    private void OnDestroy()
    {
        CrabPlayerRow.NotifyAllRemoved();
    }
}