using System;
using TMPro;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities;

public sealed class CrabWindow : CrabMenu
{
    private static CrabWindow _openWindow;
    private static CrabWindow _waitingWindow;
    private static int _lastClosedFrame = -1;


    private readonly CrabWindowFrame _frame;

    private bool _wasPaused;
    private bool _wasCursorVisible;
    private CursorLockMode _previousCursorLock;


    internal static bool IsAnyOpen
        => _openWindow != null;

    /// <summary>Includes one that closed this frame, as the game would otherwise react to the same key press.</summary>
    internal static bool IsHoldingInput
        => IsAnyOpen || _lastClosedFrame == Time.frameCount;

    public event Action Opened;
    public event Action Closed;

    public bool IsOpen
        => _openWindow == this;

    public string Title
    {
        get => _frame.Title;
        set => _frame.Title = value;
    }


    internal CrabWindow(CrabWindowFrame frame, string title) : base(frame.Tabs.transform.parent.parent, frame.Tabs)
    {
        _frame = frame;
        _frame.CloseRequested += Close;
        Title = title;
    }


    public void Open()
    {
        if (IsOpen)
            return;

        if (Prompt.Instance == null)
        {
            _waitingWindow = this;
            return;
        }

        _waitingWindow = null;
        CrabWindow previousWindow = _openWindow;
        previousWindow?.ReleaseInput();
        previousWindow?.Hide();

        _openWindow = this;
        TakeInput();

        _frame.transform.SetParent(Prompt.Instance.transform, false);
        _frame.transform.SetAsFirstSibling();
        _frame.gameObject.SetActive(true);

        previousWindow?.Closed?.Invoke();
        if (IsOpen)
            Opened?.Invoke();
    }

    public void Close()
    {
        if (_waitingWindow == this)
            _waitingWindow = null;

        if (!IsOpen)
            return;

        ReleaseInput();
        Hide();
        Closed?.Invoke();
    }


    internal static void HideForNewScene()
    {
        CrabWindow openWindow = _openWindow;
        openWindow?.Hide();
        openWindow?.Closed?.Invoke();
    }

    internal static void OpenWaiting()
    {
        _waitingWindow?.Open();
    }

    internal static bool IsInOpenWindow(Transform transform)
        => _openWindow != null && transform.IsChildOf(_openWindow._frame.transform);

    private void Hide()
    {
        _openWindow = null;
        _lastClosedFrame = Time.frameCount;
        _frame.gameObject.SetActive(false);
    }

    private void TakeInput()
    {
        _wasPaused = PauseUI.paused;
        _wasCursorVisible = Cursor.visible;
        _previousCursorLock = Cursor.lockState;

        PauseUI.paused = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        CrabButtonMenu.Current?.Hide();
        StopMoving();
    }

    private void ReleaseInput()
    {
        CrabButtonMenu.Current?.Restore();
        PauseUI.paused = _wasPaused;
        Cursor.visible = _wasCursorVisible;
        Cursor.lockState = _previousCursorLock;
    }

    private static void StopMoving()
    {
        PlayerInput input = PlayerInput.Instance;
        if (input == null || input.playerMovement == null)
            return;

        input.x = 0f;
        input.y = 0f;
        input.playerMovement.SetInput(Vector2.zero, input.crouching, false, false);
    }
}



[InjectSerializedFields]
internal sealed class CrabWindowFrame(IntPtr pointer) : MonoBehaviour(pointer)
{
    [InjectedSerializeField]
    private TopNavigate _tabs;
    [InjectedSerializeField]
    private TextMeshProUGUI _titleText;


    [HideFromIl2Cpp]
    public event Action CloseRequested;

    [HideFromIl2Cpp]
    public TopNavigate Tabs
        => _tabs;

    [HideFromIl2Cpp]
    public string Title
    {
        get => _titleText.text;
        set
        {
            _titleText.text = value;
            ShowTitle(!string.IsNullOrWhiteSpace(value));
        }
    }


    public void Close()
    {
        CloseRequested?.Invoke();
    }


    [HideFromIl2Cpp]
    private void ShowTitle(bool isVisible)
    {
        if (isVisible == _titleText.gameObject.activeSelf)
            return;

        _titleText.gameObject.SetActive(isVisible);

        Transform panel = _titleText.transform.parent;
        float titleHeight = _titleText.GetComponent<LayoutElement>().preferredHeight + panel.GetComponent<VerticalLayoutGroup>().spacing;
        if (!isVisible)
            titleHeight = -titleHeight;

        panel.GetComponent<RectTransform>().sizeDelta += new Vector2(0f, titleHeight);
    }
}