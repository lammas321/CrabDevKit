using CrabDevKit.Intermediary;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

/// <summary>The small window with Kick, Ban and Mute that opens from a player's row in the player list.</summary>
public sealed class CrabPlayerWindow
{
    private const int FirstRowIndex = 1;


    private readonly ManagePlayerListing _listing;
    private readonly RectTransform _window;
    private readonly VerticalLayoutGroup _rows;
    private readonly List<(string Name, RectTransform Row)> _gameRows = [];
    private readonly List<(string Name, RectTransform Row)> _addedRows = [];

    private float _addedHeight;
    private bool _wasPressedInside;


    internal static CrabPlayerWindow Current { get; private set; }

    public event Action Opened;

    public ulong ClientId
        => _listing.get_deobf_clientId();

    public bool IsOpen
        => _window.gameObject.activeInHierarchy;


    internal CrabPlayerWindow(ManagePlayerListing listing)
    {
        Current = this;
        _listing = listing;
        _window = listing.window.GetComponent<RectTransform>();
        _rows = listing.kickBtn.transform.parent.GetComponent<VerticalLayoutGroup>();

        AddGameRow(listing.kickBtn.transform);
        AddGameRow(listing.banBtn.transform);
        AddGameRow(listing.muteText.transform.parent);
    }


    public CrabButton AddButton(string text, Place at = default)
    {
        CrabButton button = AddRow(CrabUi.Templates.PanelButton, text, at);
        button.KeepWidth();
        button.Text = text;
        return button;
    }

    public CrabSlider AddSlider(string label, float value, float minimum, float maximum, int decimals = 0, float step = 0f, string unit = "", Place at = default)
    {
        CrabSlider.CheckRange(minimum, maximum, decimals, step);
        CrabSlider.CheckValue(value);

        CrabSlider slider = AddRow(CrabUi.Templates.PanelSlider, label, at);
        slider.SetRange(minimum, maximum, decimals, step, unit, label);
        slider.Show(value);
        return slider;
    }


    internal void ShowFor(Vector3 manageButtonPosition)
    {
        Opened?.Invoke();
        FitHeight();

        Vector2 size = _window.sizeDelta;
        float highestPosition = Screen.height - size.y * _window.lossyScale.y / 2f;
        Vector3 position = manageButtonPosition + new Vector3(-size.x / 2f, size.y / 2f);
        _window.position = new(position.x, Mathf.Min(position.y, highestPosition), position.z);
    }

    internal void FitHeight()
    {
        float addedHeight = _addedRows.Where(added => added.Row != null && added.Row.gameObject.activeSelf).Sum(added => added.Row.sizeDelta.y + _rows.spacing);
        if (addedHeight == _addedHeight)
            return;

        _window.sizeDelta += new Vector2(0f, addedHeight - _addedHeight);
        _addedHeight = addedHeight;
    }

    /// <summary>The game closes the window when the mouse is held outside it, which a slider dragged past its end would do.</summary>
    internal bool IsHeldFromInside()
    {
        if (Input.GetMouseButtonDown(0))
            _wasPressedInside = IsOpen && RectTransformUtility.RectangleContainsScreenPoint(_window, Input.mousePosition, null);

        return _wasPressedInside && Input.GetMouseButton(0);
    }

    private void AddGameRow(Transform button)
    {
        _gameRows.Add((button.gameObject.GetComponentInChildren<TextMeshProUGUI>(true).text, button.GetComponent<RectTransform>()));
    }

    private T AddRow<T>(T template, string name, Place at) where T : Component
    {
        int position = at.FindIndex(_rows.transform.childCount, otherName => FindRow(otherName).GetSiblingIndex());

        T row = CrabUiTemplates.Copy(template, _rows.transform);
        row.name = name;
        row.gameObject.AddComponent<CrabAddedRow>();
        row.transform.SetSiblingIndex(Mathf.Max(position, FirstRowIndex));

        RectTransform area = row.GetComponent<RectTransform>();
        area.sizeDelta = _listing.kickBtn.GetComponent<RectTransform>().sizeDelta;
        _addedRows.Add((name, area));
        return row;
    }

    private RectTransform FindRow(string name)
        => _gameRows.Concat(_addedRows).FirstOrDefault(row => row.Name == name && row.Row != null).Row ??
            throw new KeyNotFoundException($"The player window has nothing named \"{name}\".");
}