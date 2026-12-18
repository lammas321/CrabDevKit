using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnhollowerBaseLib;
using UnhollowerBaseLib.Attributes;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CrabDevKit.Utilities;

[InjectSerializedFields]
internal sealed class CrabUiTemplates(IntPtr pointer) : MonoBehaviour(pointer)
{
    private const string BundleName = "CrabDevKit.crabui.bundle";
    private const string PrefabName = "CrabUi";


    [InjectedSerializeField]
    private GameObject _setting;
    [InjectedSerializeField]
    private GameObject _category;
    [InjectedSerializeField]
    private CrabTab _tab;
    [InjectedSerializeField]
    private ScrollRect _tabScroll;
    [InjectedSerializeField]
    private CrabWindowFrame _window;
    [InjectedSerializeField]
    private CrabTooltip _tooltip;

    [InjectedSerializeField]
    private CrabToggle _toggle;
    [InjectedSerializeField]
    private CrabSlider _slider;
    [InjectedSerializeField]
    private CrabScroll _scroll;
    [InjectedSerializeField]
    private CrabKeybind _keybind;
    [InjectedSerializeField]
    private CrabButton _button;
    [InjectedSerializeField]
    private CrabDropdown _dropdown;
    [InjectedSerializeField]
    private CrabTextbox _textbox;
    [InjectedSerializeField]
    private CrabText _text;

    [InjectedSerializeField]
    private CrabButton _panelButton;
    [InjectedSerializeField]
    private CrabSlider _panelSlider;
    [InjectedSerializeField]
    private GameObject _footer;

    [InjectedSerializeField]
    private CrabGrid _grid;
    [InjectedSerializeField]
    private CrabGridItem _pictureItem;
    [InjectedSerializeField]
    private CrabGridItem _checkboxItem;


    [HideFromIl2Cpp] public GameObject Setting => _setting;
    [HideFromIl2Cpp] public GameObject Category => _category;
    [HideFromIl2Cpp] public CrabTab Tab => _tab;
    [HideFromIl2Cpp] public ScrollRect TabScroll => _tabScroll;
    [HideFromIl2Cpp] public CrabWindowFrame Window => _window;
    [HideFromIl2Cpp] public CrabTooltip Tooltip => _tooltip;

    [HideFromIl2Cpp] public CrabToggle Toggle => _toggle;
    [HideFromIl2Cpp] public CrabSlider Slider => _slider;
    [HideFromIl2Cpp] public CrabScroll Scroll => _scroll;
    [HideFromIl2Cpp] public CrabKeybind Keybind => _keybind;
    [HideFromIl2Cpp] public CrabButton Button => _button;
    [HideFromIl2Cpp] public CrabDropdown Dropdown => _dropdown;
    [HideFromIl2Cpp] public CrabTextbox Textbox => _textbox;
    [HideFromIl2Cpp] public CrabText Text => _text;

    [HideFromIl2Cpp] public CrabButton PanelButton => _panelButton;
    [HideFromIl2Cpp] public CrabSlider PanelSlider => _panelSlider;
    [HideFromIl2Cpp] public GameObject Footer => _footer;

    [HideFromIl2Cpp] public CrabGrid Grid => _grid;
    [HideFromIl2Cpp] public CrabGridItem PictureItem => _pictureItem;
    [HideFromIl2Cpp] public CrabGridItem CheckboxItem => _checkboxItem;


    public static CrabUiTemplates Load()
    {
        AssetBundle bundle = AssetBundle.LoadFromMemory(new Il2CppStructArray<byte>(ReadBundle())) ??
            throw new InvalidOperationException("Unity couldn't load CrabUi's asset bundle.");

        Object prefab = bundle.LoadAsset(PrefabName, UnhollowerRuntimeLib.Il2CppType.Of<GameObject>());
        GameObject templates = Instantiate(prefab).Cast<GameObject>();
        bundle.Unload(false);

        DontDestroyOnLoad(templates);
        return templates.GetComponent<CrabUiTemplates>();
    }

    public static T Copy<T>(T template, Transform parent) where T : Component
        => Instantiate(template.gameObject, parent).GetComponent<T>();


    [HideFromIl2Cpp]
    public void ProtectFromFirstSceneLoad()
    {
        SetHideFlags(HideFlags.HideAndDontSave);
    }

    [HideFromIl2Cpp]
    public void MoveToPersistentCanvas(Transform canvas)
    {
        SetHideFlags(HideFlags.None);
        transform.SetParent(canvas, false);
    }

    /// <summary>Only once a scene has loaded, as the game's textures aren't loaded before.</summary>
    [HideFromIl2Cpp]
    public void UseGameTextures()
    {
        CrabGameTexture[] images = [.. GetComponentsInChildren<CrabGameTexture>(true)];
        Dictionary<string, Texture2D> textures = FindByName<Texture2D>(images.Where(image => !image.IsSprite));
        Dictionary<string, Sprite> sprites = FindByName<Sprite>(images.Where(image => image.IsSprite));
        foreach (CrabGameTexture image in images)
            image.Use(textures, sprites);
    }

    [HideFromIl2Cpp]
    private void SetHideFlags(HideFlags flags)
    {
        foreach (Transform part in GetComponentsInChildren<Transform>(true))
            part.gameObject.hideFlags = flags;
    }


    private static Dictionary<string, T> FindByName<T>(IEnumerable<CrabGameTexture> images) where T : Object
    {
        HashSet<string> names = [.. images.Select(image => image.TextureName)];
        Dictionary<string, T> found = [];
        foreach (Object asset in Resources.FindObjectsOfTypeAll(UnhollowerRuntimeLib.Il2CppType.Of<T>()))
            if (names.Contains(asset.name))
                found.TryAdd(asset.name, asset.Cast<T>());

        foreach (string missing in names.Except(found.Keys))
            CrabDevKit.Instance.Log.LogError($"CrabUi couldn't find the game's {missing} {typeof(T).Name}, so it shows blank.");
        return found;
    }

    private static byte[] ReadBundle()
    {
        using Stream resource = typeof(CrabUiTemplates).Assembly.GetManifestResourceStream(BundleName);
        using MemoryStream bundle = new();
        resource.CopyTo(bundle);
        return bundle.ToArray();
    }
}