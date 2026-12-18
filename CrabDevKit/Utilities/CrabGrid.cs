using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

[InjectSerializedFields]
public sealed class CrabGrid(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private GridLayoutGroup _layout;

    private IReadOnlyList<CrabGridItem> _items = [];
    private bool _hasStarted;
    private float _fittedWidth;


    [HideFromIl2Cpp]
    public event Action Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public bool SelectsOne { get; set; }

    [HideFromIl2Cpp]
    public IReadOnlyCollection<int> Selected
    {
        get => [.. Enumerable.Range(0, _items.Count).Where(index => _items[index].IsSelected)];
        set
        {
            CheckSelected(value, _items.Count);
            if (value.ToHashSet().SetEquals(Selected))
                return;

            Show(value);
            Changed?.Invoke();
        }
    }


    internal static void CheckSelected(IReadOnlyCollection<int> selected, int count)
    {
        foreach (int index in selected)
            if (index < 0 || index >= count)
                throw new ArgumentOutOfRangeException(nameof(selected), index, $"There are only {count} options.");
    }


    [HideFromIl2Cpp]
    internal void Fill(CrabGridItem template, IReadOnlyList<string> options, IReadOnlyList<Texture> pictures, IReadOnlyCollection<int> selected)
    {
        _layout.cellSize = template.CellSize;
        _items = [.. options.Select(_ => CrabUiTemplates.Copy(template, transform))];
        for (int index = 0; index < _items.Count; index++)
            _items[index].Connect(this, index, options[index]);

        for (int index = 0; index < pictures.Count; index++)
            _items[index].Picture = pictures[index];

        Show(selected);
    }

    [HideFromIl2Cpp]
    internal void Click(int index)
    {
        bool clearsTheRest = SelectsOne || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (clearsTheRest)
            Selected = [index];
        else if (_items[index].IsSelected)
            Selected = [.. Selected.Where(selected => selected != index)];
        else
            Selected = [.. Selected, index];
    }

    [HideFromIl2Cpp]
    private void Show(IReadOnlyCollection<int> selected)
    {
        for (int index = 0; index < _items.Count; index++)
            _items[index].IsSelected = selected.Contains(index);
    }


    private void Start()
    {
        _hasStarted = true;
        FitHeight();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_hasStarted && GetComponent<RectTransform>().rect.width != _fittedWidth)
            FitHeight();
    }

    private void FitHeight()
    {
        RectTransform row = GetComponent<RectTransform>();
        _fittedWidth = row.rect.width;

        Vector2 cell = _layout.cellSize + _layout.spacing;
        float usableWidth = _fittedWidth - _layout.padding.horizontal + _layout.spacing.x;
        int columnCount = Mathf.Max(1, Mathf.FloorToInt(usableWidth / cell.x));
        int rowCount = Mathf.CeilToInt((float)_items.Count / columnCount);

        row.sizeDelta = new(row.sizeDelta.x, rowCount * cell.y - _layout.spacing.y + _layout.padding.vertical);
        LayoutRebuilder.MarkLayoutForRebuild(transform.parent.GetComponent<RectTransform>());
    }
}

[InjectSerializedFields]
internal sealed class CrabGridItem(IntPtr pointer) : MonoBehaviour(pointer)
{
    private static readonly Vector2 PictureSize = new(118.8f, 66.8f);
    private static readonly Vector2 CheckboxSize = new(188f, 30f);


    [InjectedSerializeField]
    private TextMeshProUGUI _nameText;
    [InjectedSerializeField]
    private RawImage _picture;
    [InjectedSerializeField]
    private GameObject _selectedMark;
    [InjectedSerializeField]
    private GameObject _unselectedShade;

    private CrabGrid _grid;
    private int _index;
    private bool _isSelected;


    [HideFromIl2Cpp]
    public Vector2 CellSize
    {
        get
        {
            if (_picture == null)
                return CheckboxSize;

            return PictureSize;
        }
    }

    [HideFromIl2Cpp]
    public Texture Picture
    {
        set => _picture.texture = value;
    }

    [HideFromIl2Cpp]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            _selectedMark?.SetActive(value);
            _unselectedShade?.SetActive(!value);
        }
    }


    [HideFromIl2Cpp]
    public void Connect(CrabGrid grid, int index, string text)
    {
        _grid = grid;
        _index = index;
        _nameText.text = text;
        name = text;
    }

    public void Click()
    {
        _grid.Click(_index);
    }
}