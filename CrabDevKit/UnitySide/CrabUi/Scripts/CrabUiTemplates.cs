#pragma warning disable CS0169, CS0414
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabUiTemplates : MonoBehaviour
    {
        [SerializeField] private GameObject _setting;
        [SerializeField] private GameObject _category;
        [SerializeField] private CrabTab _tab;
        [SerializeField] private ScrollRect _tabScroll;
        [SerializeField] private CrabWindowFrame _window;
        [SerializeField] private CrabTooltip _tooltip;
        [SerializeField] private CrabToggle _toggle;
        [SerializeField] private CrabSlider _slider;
        [SerializeField] private CrabScroll _scroll;
        [SerializeField] private CrabKeybind _keybind;
        [SerializeField] private CrabButton _button;
        [SerializeField] private CrabDropdown _dropdown;
        [SerializeField] private CrabTextbox _textbox;
        [SerializeField] private CrabText _text;
        [SerializeField] private CrabButton _panelButton;
        [SerializeField] private CrabSlider _panelSlider;
        [SerializeField] private GameObject _footer;
        [SerializeField] private CrabGrid _grid;
        [SerializeField] private CrabGridItem _pictureItem;
        [SerializeField] private CrabGridItem _checkboxItem;
    }
}