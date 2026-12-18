using CrabDevKit.Intermediary;
using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

[InjectSerializedFields]
public sealed class CrabToggle(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private GameObject _checkMark;

    private bool _value;


    [HideFromIl2Cpp]
    public event Action<bool> Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public bool Value
    {
        get => _value;
        set
        {
            if (value == _value)
                return;

            Show(value);
            Changed?.Invoke(value);
        }
    }


    [HideFromIl2Cpp]
    internal void Show(bool value)
    {
        _value = value;
        _checkMark.SetActive(value);
    }

    public void Toggle()
    {
        Value = !Value;
    }
}



[InjectSerializedFields]
public sealed class CrabSlider(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const int MaximumDecimals = 6;
    private const float MaximumValueWidth = 200f;
    private const float ValuePadding = 10f;
    private const float StepTolerance = 0.001f;


    [InjectedSerializeField]
    private Slider _slider;
    [InjectedSerializeField]
    private TextMeshProUGUI _valueText;

    private float _value;
    private int _decimals;
    private float _step;
    private string _unit;
    private string _label;


    [HideFromIl2Cpp]
    public event Action<float> Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public Slider Slider
        => _slider;

    [HideFromIl2Cpp]
    public float Value
    {
        get => _value;
        set
        {
            CheckValue(value);

            float previousValue = _value;
            Show(value);
            if (_value != previousValue)
                Changed?.Invoke(_value);
        }
    }


    internal static void CheckRange(float minimum, float maximum, int decimals, float step)
    {
        if (!float.IsFinite(minimum) || !float.IsFinite(maximum))
            throw new ArgumentException("The minimum and maximum must be finite numbers.");

        if (minimum > maximum)
            throw new ArgumentException("The minimum can't be greater than the maximum.", nameof(minimum));

        if (decimals < 0 || decimals > MaximumDecimals)
            throw new ArgumentOutOfRangeException(nameof(decimals), decimals, $"The decimals must be between 0 and {MaximumDecimals}.");

        if (!float.IsFinite(step) || step < 0f)
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be a positive number, or 0 for none.");

        if (MathF.Round(step, decimals) != step)
            throw new ArgumentException($"A step of {step} needs more than {decimals} decimals.", nameof(step));
    }

    internal static void CheckValue(float value)
    {
        if (float.IsNaN(value))
            throw new ArgumentException("The value must be a number.", nameof(value));
    }


    [HideFromIl2Cpp]
    internal void SetRange(float minimum, float maximum, int decimals, float step, string unit, string label = null)
    {
        _label = label;
        _decimals = decimals;
        _step = step;
        _unit = unit;
        _slider.wholeNumbers = decimals == 0;
        _slider.minValue = minimum;
        _slider.maxValue = maximum;
    }

    [HideFromIl2Cpp]
    internal void Show(float value)
    {
        _value = Mathf.Clamp(MathF.Round(SnapToStep(value), _decimals), _slider.minValue, _slider.maxValue);
        _slider.SetValueWithoutNotify(_value);
        _valueText.text = Format(_value);
    }

    public void ReadSlider()
    {
        Value = _slider.value;
    }


    private void Start()
    {
        if (_label == null)
            FitValueBox();
    }

    [HideFromIl2Cpp]
    private void FitValueBox()
    {
        float neededWidth = Mathf.Max(MeasureValue(_slider.minValue), MeasureValue(_slider.maxValue)) + ValuePadding;
        _valueText.text = Format(_value);

        RectTransform valueBox = _valueText.transform.parent.GetComponent<RectTransform>();
        valueBox.sizeDelta = new(Mathf.Clamp(neededWidth, valueBox.sizeDelta.x, MaximumValueWidth), valueBox.sizeDelta.y);
    }

    [HideFromIl2Cpp]
    private float SnapToStep(float value)
    {
        if (_step == 0f)
            return value;

        float minimum = _slider.minValue;
        float lastStep = MathF.Floor((_slider.maxValue - minimum) / _step + StepTolerance);
        float nearestStep = MathF.Round((Mathf.Clamp(value, minimum, _slider.maxValue) - minimum) / _step);
        return minimum + MathF.Min(nearestStep, lastStep) * _step;
    }

    [HideFromIl2Cpp]
    private float MeasureValue(float value)
    {
        _valueText.text = Format(value);
        return _valueText.preferredWidth;
    }

    [HideFromIl2Cpp]
    private string Format(float value)
    {
        string valueText = value.ToString($"F{_decimals}", CultureInfo.InvariantCulture) + _unit;
        if (_label == null)
            return valueText;

        return $"{_label} {valueText}";
    }
}



[InjectSerializedFields]
public sealed class CrabScroll(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private TextMeshProUGUI _optionText;
    [InjectedSerializeField]
    private RawImage _previousArrow;
    [InjectedSerializeField]
    private RawImage _nextArrow;

    private int _value;
    private IReadOnlyList<string> _options;


    [HideFromIl2Cpp]
    public event Action<int> Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public int Value
    {
        get => _value;
        set
        {
            int previousValue = _value;
            Show(_options, value);
            if (_value != previousValue)
                Changed?.Invoke(_value);
        }
    }

    [HideFromIl2Cpp]
    public IReadOnlyList<string> Options
        => _options;


    [HideFromIl2Cpp]
    public void SetOptions(IReadOnlyList<string> options, int value)
    {
        Show(CrabOptions.Copy(options), value);
    }

    [HideFromIl2Cpp]
    private void Show(IReadOnlyList<string> options, int value)
    {
        _options = options;
        _value = Mathf.Clamp(value, 0, options.Count - 1);
        _optionText.text = options[_value];
        _previousArrow.enabled = _value > 0;
        _nextArrow.enabled = _value < options.Count - 1;
    }

    public void ScrollToPrevious()
    {
        Value--;
    }

    public void ScrollToNext()
    {
        Value++;
    }
}



[InjectSerializedFields]
public sealed class CrabKeybind(IntPtr pointer) : MonoBehaviour(pointer)
{
    public const KeyCode ScrollDown = (KeyCode)(-1);
    public const KeyCode ScrollUp = (KeyCode)(-2);


    [InjectedSerializeField]
    private ControlSetting _listener;
    [InjectedSerializeField]
    private GameObject _unbindButton;

    private KeyCode _value;
    private bool _canUnbind;


    [HideFromIl2Cpp]
    public event Action<KeyCode> Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public KeyCode Value
    {
        get => _value;
        set
        {
            if (value == _value)
                return;

            Show(value);
            Changed?.Invoke(value);
        }
    }

    [HideFromIl2Cpp]
    public bool CanUnbind
    {
        get => _canUnbind;
        set
        {
            _canUnbind = value;
            Show(_value);
        }
    }


    [HideFromIl2Cpp]
    internal void Connect(string actionName)
    {
        _listener.set_actionName(actionName);
        _listener.m_OnClick = new();
        _listener.m_OnClick.AddListener(this, GetIl2CppType().GetMethod(nameof(ReadListener)));
    }

    [HideFromIl2Cpp]
    internal void Show(KeyCode value)
    {
        _value = value;
        _listener.currentKey = (int)value;
        _listener.UpdateSetting();
        _unbindButton.SetActive(_canUnbind && value != KeyCode.None);
    }

    public void Listen()
    {
        _listener.StartListening();
    }

    public void Unbind()
    {
        Value = KeyCode.None;
    }

    public void ReadListener()
    {
        Value = (KeyCode)_listener.currentKey;
    }
}



[InjectSerializedFields]
public sealed class CrabButton(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const float MaximumWidth = 350f;
    private const float TextPadding = 20f;


    [InjectedSerializeField]
    private Button _button;
    [InjectedSerializeField]
    private TextMeshProUGUI _text;

    private bool _hasStarted;
    private bool _keepsWidth;
    private float _minimumWidth;


    [HideFromIl2Cpp]
    public event Action Pressed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public Button Button
        => _button;

    [HideFromIl2Cpp]
    public Color Color
    {
        get => _button.targetGraphic.color;
        set => _button.targetGraphic.color = value;
    }

    [HideFromIl2Cpp]
    public string Text
    {
        get => _text.text;
        set
        {
            _text.text = value;
            if (_hasStarted)
                FitText();
        }
    }


    [HideFromIl2Cpp]
    internal void KeepWidth()
    {
        _keepsWidth = true;
    }

    public void Press()
    {
        Pressed?.Invoke();
    }


    private void Start()
    {
        _hasStarted = true;
        _minimumWidth = _button.GetComponent<RectTransform>().sizeDelta.x;
        FitText();
    }

    [HideFromIl2Cpp]
    private void FitText()
    {
        if (_keepsWidth)
            return;

        RectTransform button = _button.GetComponent<RectTransform>();
        button.sizeDelta = new(Mathf.Clamp(_text.preferredWidth + TextPadding, _minimumWidth, MaximumWidth), button.sizeDelta.y);
    }
}



[InjectSerializedFields]
public sealed class CrabDropdown(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private TMP_Dropdown _dropdown;
    [InjectedSerializeField]
    private GameObject _applyButton;
    [InjectedSerializeField]
    private TextMeshProUGUI _applyText;

    private int _value;
    private IReadOnlyList<string> _options;


    /// <summary>The list is about to open, so options set now are the ones it shows.</summary>
    [HideFromIl2Cpp]
    public event Action Opening;

    [HideFromIl2Cpp]
    public event Action<int> Changed;

    [HideFromIl2Cpp]
    public event Action<int> Applied;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public TMP_Dropdown Dropdown
        => _dropdown;

    [HideFromIl2Cpp]
    public bool HasApplyButton
    {
        get => _applyButton.activeSelf;
        set => _applyButton.SetActive(value);
    }

    [HideFromIl2Cpp]
    public string ApplyText
    {
        get => _applyText.text;
        set => _applyText.text = value;
    }

    [HideFromIl2Cpp]
    public int Value
    {
        get => _value;
        set
        {
            int previousValue = _value;
            Show(value);
            if (_value != previousValue)
                Changed?.Invoke(_value);
        }
    }

    [HideFromIl2Cpp]
    public IReadOnlyList<string> Options
        => _options;


    [HideFromIl2Cpp]
    public void SetOptions(IReadOnlyList<string> options, int value)
    {
        _options = CrabOptions.Copy(options);
        _dropdown.options.Clear();
        foreach (string option in _options)
            _dropdown.options.Add(new TMP_Dropdown.OptionData(option));

        Show(value);
    }

    [HideFromIl2Cpp]
    private void Show(int value)
    {
        _value = Mathf.Clamp(value, 0, _options.Count - 1);
        _dropdown.SetValueWithoutNotify(_value);
        _dropdown.RefreshShownValue();
    }

    internal static bool TryCloseListIn(Transform menu)
    {
        foreach (CrabDropdown dropdown in menu.GetComponentsInChildren<CrabDropdown>())
            if (dropdown._dropdown.IsExpanded)
            {
                dropdown._dropdown.Hide();
                return true;
            }

        return false;
    }

    [HideFromIl2Cpp]
    internal void PrepareToOpen()
    {
        if (_dropdown.IsActive() && _dropdown.IsInteractable() && !_dropdown.IsExpanded)
            Opening?.Invoke();
    }

    public void ReadDropdown()
    {
        Value = _dropdown.value;
    }

    public void Apply()
    {
        Applied?.Invoke(_value);
    }
}

[InjectSerializedFields]
internal sealed class CrabDropdownList(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private TMP_Dropdown _dropdown;
    [InjectedSerializeField]
    private ScrollRect _scrollRect;


    private void Start()
    {
        float listHeight = GetComponent<RectTransform>().rect.height;
        float contentHeight = _scrollRect.content.rect.height;
        float selectedOptionPosition = (_dropdown.value + 0.5f) / _dropdown.options.Count * contentHeight;

        float scrolledHeight = Mathf.Clamp(selectedOptionPosition - listHeight / 2f, 0f, Mathf.Max(0f, contentHeight - listHeight));
        _scrollRect.content.anchoredPosition = new(_scrollRect.content.anchoredPosition.x, scrolledHeight);
    }
}



[InjectSerializedFields]
public sealed class CrabTextbox(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const float LineHeight = 28.2f;
    private const float VerticalPadding = 12f;


    private static int _lastFocusedFrame = -1;


    [InjectedSerializeField]
    private TMP_InputField _inputField;
    [InjectedSerializeField]
    private TextMeshProUGUI _placeholder;
    [InjectedSerializeField]
    private Scrollbar _scrollBar;

    private string _value;
    private bool _wasFocused;


    internal static bool IsTyping
        => _lastFocusedFrame >= Time.frameCount - 1;

    [HideFromIl2Cpp]
    public event Action<string> Changed;

    [HideFromIl2Cpp]
    public CrabSetting Setting
        => CrabSetting.Of(this);

    [HideFromIl2Cpp]
    public TMP_InputField InputField
        => _inputField;

    [HideFromIl2Cpp]
    public int CharacterLimit
    {
        get => _inputField.characterLimit;
        set => _inputField.characterLimit = value;
    }

    [HideFromIl2Cpp]
    public TMP_InputField.ContentType ContentType
    {
        get => _inputField.contentType;
        set => _inputField.contentType = value;
    }

    [HideFromIl2Cpp]
    public string Placeholder
    {
        get => _placeholder.text;
        set => _placeholder.text = value;
    }

    [HideFromIl2Cpp]
    public string Value
    {
        get => _value;
        set
        {
            if (value == _value)
                return;

            Show(value);
            Changed?.Invoke(value);
        }
    }


    internal static void CheckLines(int lines)
    {
        if (lines < 1)
            throw new ArgumentOutOfRangeException(nameof(lines), lines, "The textbox needs at least one line.");
    }


    [HideFromIl2Cpp]
    internal void Show(string value)
    {
        _value = value ?? string.Empty;
        _inputField.SetTextWithoutNotify(_value);
    }

    [HideFromIl2Cpp]
    internal void AllowLines(int lines)
    {
        if (lines == 1)
            return;

        _inputField.lineType = TMP_InputField.LineType.MultiLineNewline;
        _inputField.verticalScrollbar = _scrollBar;
        _inputField.textComponent.alignment = TextAlignmentOptions.TopLeft;
        _placeholder.alignment = TextAlignmentOptions.TopLeft;
        _placeholder.enableWordWrapping = true;

        float scrollBarWidth = _scrollBar.GetComponent<RectTransform>().sizeDelta.x;
        _inputField.textViewport.offsetMax -= new Vector2(scrollBarWidth, 0f);

        RectTransform control = GetComponent<RectTransform>();
        control.sizeDelta = new(control.sizeDelta.x, lines * LineHeight + VerticalPadding);
    }

    public void ReadInputField()
    {
        Value = _inputField.text;
    }


    private void LateUpdate()
    {
        if (_inputField.isFocused)
            _lastFocusedFrame = Time.frameCount;
        else if (_wasFocused)
            EndEdit();

        _wasFocused = _inputField.isFocused;

        if (_inputField.multiLine)
            _scrollBar.gameObject.SetActive(_scrollBar.size < 1f);
    }

    private void OnDisable()
    {
        if (_wasFocused)
            EndEdit();

        _wasFocused = false;
    }

    private void EndEdit()
    {
        if (_inputField.multiLine)
            _inputField.ReleaseSelection();
    }
}



[InjectSerializedFields]
public sealed class CrabText(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const float HeadingFontSize = 36f;
    private const float HorizontalPadding = 30f;
    private const float VerticalPadding = 10f;


    [InjectedSerializeField]
    private TextMeshProUGUI _text;

    private bool _hasStarted;
    private float _fittedWidth;


    [HideFromIl2Cpp]
    public CrabSetting Setting
        => new(gameObject);

    [HideFromIl2Cpp]
    public string Text
    {
        get => _text.text;
        set
        {
            _text.text = value ?? string.Empty;
            if (_hasStarted)
                FitHeight();
        }
    }


    [HideFromIl2Cpp]
    internal void ShowAsHeading()
    {
        _text.fontSize = HeadingFontSize;
        _text.color = Color.white;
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

        float textHeight = _text.GetPreferredValues(_text.text, _fittedWidth - HorizontalPadding, Mathf.Infinity).y;
        row.sizeDelta = new(row.sizeDelta.x, Mathf.Ceil(textHeight) + VerticalPadding);
        LayoutRebuilder.MarkLayoutForRebuild(transform.parent.GetComponent<RectTransform>());
    }
}



internal static class CrabOptions
{
    public static void Check(IReadOnlyList<string> options)
    {
        if (options == null || options.Count == 0)
            throw new ArgumentException("The options can't be null or empty.", nameof(options));
    }

    public static IReadOnlyList<string> Copy(IReadOnlyList<string> options)
    {
        Check(options);
        return [.. options];
    }
}