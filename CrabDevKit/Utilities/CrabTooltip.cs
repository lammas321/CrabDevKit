using System;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CrabDevKit.Utilities;

[InjectSerializedFields]
internal sealed class CrabTooltip(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const int AboveDropdownLists = 30001;
    private const float MaximumTextWidth = 450f;
    private const float Padding = 16f;
    private const float CursorHeight = 32f;
    private const float GapAboveCursor = 8f;


    [InjectedSerializeField]
    private Canvas _canvas;
    [InjectedSerializeField]
    private TextMeshProUGUI _text;


    [HideFromIl2Cpp]
    public void Show(string text, Vector2 cursor)
    {
        _canvas.enabled = true;
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = AboveDropdownLists;

        _text.text = text;
        Vector2 textSize = _text.GetPreferredValues(text, MaximumTextWidth, Mathf.Infinity);

        RectTransform panel = GetComponent<RectTransform>();
        panel.sizeDelta = new(Mathf.Ceil(Mathf.Min(textSize.x, MaximumTextWidth)) + Padding, Mathf.Ceil(textSize.y) + Padding);
        panel.position = FindPosition(cursor, panel.sizeDelta * panel.lossyScale.x, panel.lossyScale.x);
    }

    public void Hide()
    {
        _canvas.enabled = false;
    }


    [HideFromIl2Cpp]
    private static Vector3 FindPosition(Vector2 cursor, Vector2 size, float scale)
    {
        float left = Mathf.Clamp(cursor.x, 0f, Mathf.Max(0f, Screen.width - size.x));
        float top = cursor.y - CursorHeight * scale;
        if (top < size.y)
            top = cursor.y + GapAboveCursor * scale + size.y;

        return new(left, Mathf.Min(top, Screen.height), 0f);
    }
}

internal sealed class CrabTooltipArea(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const float Delay = 0.4f;


    private CrabTooltip _tooltip;
    private string _text;
    private int _sourceId;
    private float _hoverStartTime;
    private bool _isShown;


    private void Update()
    {
        (string text, int sourceId) = FindHoveredTooltip();
        if (text != _text || sourceId != _sourceId)
        {
            Hide();
            _text = text;
            _sourceId = sourceId;
            _hoverStartTime = Time.unscaledTime;
        }

        if (text != null && !_isShown && Time.unscaledTime - _hoverStartTime >= Delay)
            Show();
    }

    private void OnDisable()
    {
        Hide();
        _text = null;
    }


    private void Show()
    {
        if (_tooltip == null)
        {
            _tooltip = CrabUiTemplates.Copy(CrabUi.Templates.Tooltip, transform);
            _tooltip.gameObject.SetActive(true);
        }

        _tooltip.Show(_text, Input.mousePosition);
        _isShown = true;
    }

    private void Hide()
    {
        if (_isShown)
            _tooltip.Hide();

        _isShown = false;
    }


    [HideFromIl2Cpp]
    private (string Text, int SourceId) FindHoveredTooltip()
    {
        GameObject hovered = FindHovered();
        if (hovered == null || Input.GetMouseButton(0) || !hovered.transform.IsChildOf(transform))
            return default;

        CrabRowTooltip rowTooltip = FindRowTooltip(hovered);
        TMP_Text hoveredText = hovered.GetComponent<TMP_Text>();
        bool isCutOff = hoveredText != null && hoveredText.isTextTruncated;
        if (isCutOff && rowTooltip != null)
            return ($"{CrabRichText.Read(hoveredText)}\n\n{rowTooltip.Text}", hoveredText.GetInstanceID());

        if (isCutOff)
            return (CrabRichText.Read(hoveredText), hoveredText.GetInstanceID());

        if (rowTooltip != null)
            return (rowTooltip.Text, rowTooltip.GetInstanceID());

        return default;
    }

    private static GameObject FindHovered()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentInputModule == null)
            return null;

        PointerInputModule inputModule = eventSystem.currentInputModule.TryCast<PointerInputModule>();
        return inputModule?.GetLastPointerEventData(PointerInputModule.kMouseLeftId)?.pointerEnter;
    }

    [HideFromIl2Cpp]
    private static CrabRowTooltip FindRowTooltip(GameObject hovered)
    {
        CrabRowTooltip rowTooltip = hovered.transform.GetComponentInParent<CrabRowTooltip>();
        if (rowTooltip == null || string.IsNullOrWhiteSpace(rowTooltip.Text))
            return null;

        bool isInDropdownList = hovered.transform.GetComponentInParent<Canvas>() != rowTooltip.GetComponentInParent<Canvas>();
        if (isInDropdownList)
            return null;

        return rowTooltip;
    }
}

internal sealed class CrabRowTooltip(IntPtr pointer) : MonoBehaviour(pointer)
{
    [HideFromIl2Cpp]
    public string Text { get; set; }


    public static string Read(GameObject source)
    {
        CrabRowTooltip tooltip = source.GetComponent<CrabRowTooltip>();
        if (tooltip == null)
            return null;

        return tooltip.Text;
    }

    public static void Write(GameObject source, string text)
    {
        CrabRowTooltip tooltip = source.GetComponent<CrabRowTooltip>() ?? source.AddComponent<CrabRowTooltip>();
        tooltip.Text = text;
    }
}