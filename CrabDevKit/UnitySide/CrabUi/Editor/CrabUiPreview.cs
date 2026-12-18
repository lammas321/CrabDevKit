using CrabDevKit.Utilities;
using CrabGame;
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CrabUiPreview
{
    private const string PrefabPath = "Assets/Custom/CrabUi/CrabUi.prefab";
    private const string OutputPath = "AssetBundles/CrabUi/Preview.png";
    private const int Width = 1920;
    private const int Height = 1080;
    private const int UpdatesBeforeStarting = 10;
    private const int LayoutPasses = 3;

    private static int _updates;


    /// <summary>Run with -executeMethod, without -batchmode or -quit. The editor can't open scenes until it has updated a few times.</summary>
    public static void BuildEverythingFromCommandLine()
    {
        EditorApplication.update += BuildOnceReady;
    }

    private static void BuildOnceReady()
    {
        if (++_updates < UpdatesBeforeStarting)
            return;

        EditorApplication.update -= BuildOnceReady;
        try
        {
            CrabUiBuilder.CreatePrefab();
            Render();
            CrabUiBuilder.BuildBundle();
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }


    [MenuItem("Tools/CrabUi/Render preview")]
    public static void Render()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = new GameObject("Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.gray;

        Canvas canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.additionalShaderChannels = (AdditionalCanvasShaderChannels)25;

        RenderTexture target = new RenderTexture(Width, Height, 24);
        camera.targetTexture = target;

        GameObject templates = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        FillWindow(templates.transform, canvas.transform);
        Object.DestroyImmediate(templates);

        for (int pass = 0; pass < LayoutPasses; pass++)
        {
            foreach (TextMeshProUGUI text in canvas.GetComponentsInChildren<TextMeshProUGUI>())
                text.ForceMeshUpdate();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform.GetChild(0).Find("Panel"));
            Canvas.ForceUpdateCanvases();
            camera.Render();
        }

        RenderTexture.active = target;
        Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
        RenderTexture.active = null;

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        File.WriteAllBytes(OutputPath, image.EncodeToPNG());
        Debug.Log($"Rendered {Path.GetFullPath(OutputPath)}");
    }

    private static void FillWindow(Transform templates, Transform canvas)
    {
        GameObject window = Object.Instantiate(templates.Find("Window").gameObject, canvas);
        window.SetActive(true);

        Transform panel = window.transform.Find("Panel");
        TopNavigate tabs = panel.Find("Header/Tabs").GetComponent<TopNavigate>();
        for (int index = 0; index < 3; index++)
            Object.Instantiate(templates.Find("Tab").gameObject, tabs.transform);

        GameObject category = Object.Instantiate(templates.Find("Category").gameObject, panel);
        category.SetActive(true);

        Transform content = category.transform.Find("Container/Content");
        foreach (string control in new[] { "Toggle", "Slider", "Scroll", "Keybind", "Button", "Dropdown", "Textbox" })
            AddControl(templates, AddSetting(templates, content, control), control);

        Transform several = AddSetting(templates, content, "Several in one row");
        for (int index = 0; index < 3; index++)
            AddControl(templates, several, "Toggle");

        AddGrid(templates, content, "Picture Item");
        AddGrid(templates, content, "Checkbox Item");

        Transform footer = Object.Instantiate(templates.Find("Footer").gameObject, panel).transform;
        Object.Instantiate(templates.Find("Panel Button").gameObject, footer.Find("Tabs"));
        Object.Instantiate(templates.Find("Panel Slider").gameObject, footer.Find("Tabs"));
    }

    private static void AddGrid(Transform templates, Transform content, string item)
    {
        Transform grid = Object.Instantiate(templates.Find("Grid").gameObject, content).transform;
        ((RectTransform)grid).sizeDelta = new Vector2(0f, 100f);
        for (int index = 0; index < 4; index++)
            Object.Instantiate(templates.Find(item).gameObject, grid);
    }

    private static Transform AddSetting(Transform templates, Transform content, string label)
    {
        Transform setting = Object.Instantiate(templates.Find("Setting").gameObject, content).transform;
        setting.Find("Text/Text (TMP)").GetComponent<TextMeshProUGUI>().text = label;
        return setting;
    }

    private static void AddControl(Transform templates, Transform setting, string control)
    {
        Object.Instantiate(templates.Find(control).gameObject, setting);
        if (control == "Dropdown")
            ((RectTransform)setting).sizeDelta = new Vector2(0f, 60f);
    }
}