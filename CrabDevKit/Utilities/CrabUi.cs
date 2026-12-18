using CrabDevKit.Intermediary;
using HarmonyLib;
using System;
using System.Linq;
using TMPro;
using UnhollowerRuntimeLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace CrabDevKit.Utilities;

public static class CrabUi
{
    private const string TabsPath = "Header/Tabs";
    private const string PauseMenuPath = "Menu";


    private static CrabUiTemplates _templates;
    private static bool _hasFirstSceneLoaded;


    internal static CrabUiTemplates Templates
        => _templates ??= CrabUiTemplates.Load();

    public static bool IsCapturingInput
        => CrabTextbox.IsTyping || IsTypingInGame() || IsRebinding();

    public static event Action<CrabMenu> SettingsCreated;
    public static event Action<CrabMenu> LobbySettingsCreated;
    public static event Action<CrabButtonMenu> MainMenuCreated;

    /// <summary>Raised in every map, since each has its own.</summary>
    public static event Action<CrabButtonMenu> PauseMenuCreated;

    /// <summary>Raised in every map, since each has its own.</summary>
    public static event Action<CrabPlayerWindow> PlayerWindowCreated;

    /// <summary>Raised for each player the first time they show up in a map's player list.</summary>
    public static event Action<CrabPlayerRow> PlayerRowCreated;


    internal static void Init()
    {
        ClassInjector.RegisterTypeInIl2Cpp<CrabToggle>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabSlider>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabScroll>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabKeybind>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabButton>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabDropdown>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabDropdownList>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabTextbox>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabText>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabDescription>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabGrid>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabGridItem>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabMenuButton>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabPlayerRowLink>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabPlayerListLink>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabTab>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabTabsLink>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabAddedRow>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabWindowFrame>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabTooltip>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabTooltipArea>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabRowTooltip>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabGameTexture>();
        ClassInjector.RegisterTypeInIl2Cpp<CrabUiTemplates>();

        UnityAction<Scene, Scene> protectTemplates = new Action<Scene, Scene>((_, _) => ProtectTemplates());
        SceneManager.activeSceneChanged = Il2CppSystem.Delegate.Combine(SceneManager.activeSceneChanged, protectTemplates).Cast<UnityAction<Scene, Scene>>();

        Harmony harmony = new($"{MyPluginInfo.PLUGIN_NAME}.{nameof(CrabUi)}");
        harmony.PatchAll(typeof(Patches));
    }


    public static CrabWindow CreateWindow(string title = null)
    {
        CrabUiTemplates templates = Templates;
        return new(CrabUiTemplates.Copy(templates.Window, templates.transform), title);
    }


    private static bool IsTypingInGame()
    {
        if (Chatbox.Instance != null && Chatbox.Instance.get_typing())
            return true;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
            return false;

        TMP_InputField inputField = eventSystem.currentSelectedGameObject.GetComponent<TMP_InputField>();
        return inputField != null && inputField.isFocused;
    }

    private static bool IsRebinding()
    {
        KeyListener listener = KeyListener.Instance;
        return listener != null && (listener.overlay.activeInHierarchy || listener.get_justClosed());
    }

    private static void ProtectTemplates()
    {
        if (!_hasFirstSceneLoaded)
            _templates?.ProtectFromFirstSceneLoad();
    }

    /// <summary>The templates borrow textures from the first scene, which every map also has.</summary>
    private static void LoadTemplatesWithGameTextures()
    {
        CrabUiTemplates templates = Templates;
        templates.MoveToPersistentCanvas(Prompt.Instance.transform);
        templates.UseGameTextures();
    }

    private static void AnnounceMenu(Action<CrabMenu> created, Transform panel)
    {
        if (created != null)
            Announce(created, new(panel, panel.Find(TabsPath).GetComponent<TopNavigate>()));
    }

    private static void AnnounceButtonMenu(Action<CrabButtonMenu> created, GameObject menu)
    {
        CrabButtonMenu buttonMenu = new(menu);
        if (created != null)
            Announce(created, buttonMenu);

        if (CrabWindow.IsAnyOpen)
            buttonMenu.Hide();
    }

    private static void Announce<T>(Action<T> created, T part)
    {
        foreach (Action<T> handler in created.GetInvocationList().Cast<Action<T>>())
        {
            try
            {
                handler(part);
            }
            catch (Exception exception)
            {
                CrabDevKit.Instance.Log.LogError($"{handler.Method.DeclaringType?.Assembly.GetName().Name} failed to add to the game's UI: {exception}");
            }
        }
    }


    internal static class Patches
    {
        [HarmonyPatch(typeof(MainManager), nameof(MainManager.Awake))]
        [HarmonyPostfix]
        internal static void PostMainManagerAwake()
        {
            TMP_Settings.instance.m_warningsDisabled = true;
        }

        [HarmonyPatch(typeof(Settings), nameof(Settings.Start))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void PostSettingsStart(Settings __instance)
        {
            AnnounceMenu(SettingsCreated, __instance.transform);
        }

        [HarmonyPatch(typeof(LobbySettings), nameof(LobbySettings.Start))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void PostLobbySettingsStart(LobbySettings __instance)
        {
            AnnounceMenu(LobbySettingsCreated, __instance.transform.parent);
        }

        [HarmonyPatch(typeof(TopNavigate), nameof(TopNavigate.Select))]
        [HarmonyPostfix]
        internal static void PostTabSelect(TopNavigate __instance)
        {
            __instance.GetComponent<CrabTabsLink>()?.AnnounceSelected();
        }

        [HarmonyPatch(typeof(MenuUI), nameof(MenuUI.Start))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void PostMainMenuStart(MenuUI __instance)
        {
            AnnounceButtonMenu(MainMenuCreated, __instance.menuUi);
        }

        [HarmonyPatch(typeof(PauseUI), nameof(PauseUI.Start))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void PostPauseMenuStart(PauseUI __instance)
        {
            AnnounceButtonMenu(PauseMenuCreated, __instance.pauseOverlay.Find(PauseMenuPath).gameObject);
        }

        [HarmonyPatch(typeof(PlayerList), nameof(PlayerList.Awake))]
        [HarmonyPostfix]
        internal static void PostPlayerListAwake(PlayerList __instance)
        {
            CrabScrollArea.KeepPosition(__instance.contentParent.parent);
            __instance.gameObject.AddComponent<CrabTooltipArea>();
            __instance.gameObject.AddComponent<CrabPlayerListLink>();
        }

        [HarmonyPatch(typeof(PlayerListingPrefab), nameof(PlayerListingPrefab.SetPlayer))]
        [HarmonyPatch(typeof(PlayerListingPrefab), nameof(PlayerListingPrefab.SetSpectator))]
        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        internal static void PostPlayerRowUpdate(PlayerListingPrefab __instance)
        {
            if (PlayerRowCreated != null)
                CrabPlayerRow.Update(__instance, row => Announce(PlayerRowCreated, row));
        }

        [HarmonyPatch(typeof(ManagePlayerListing), nameof(ManagePlayerListing.Awake))]
        [HarmonyPostfix]
        internal static void PostPlayerWindowAwake(ManagePlayerListing __instance)
        {
            if (PlayerWindowCreated != null && ManagePlayerListing.Instance == __instance)
                Announce(PlayerWindowCreated, new(__instance));
        }

        [HarmonyPatch(typeof(ManagePlayerListing), nameof(ManagePlayerListing.SetPlayer))]
        [HarmonyPostfix]
        internal static void PostPlayerWindowSetPlayer(Vector3 param_3)
        {
            CrabPlayerWindow.Current?.ShowFor(param_3);
        }

        [HarmonyPatch(typeof(ManagePlayerListing), nameof(ManagePlayerListing.Update))]
        [HarmonyPrefix]
        internal static bool PrePlayerWindowUpdate()
        {
            CrabPlayerWindow.Current?.FitHeight();
            return CrabPlayerWindow.Current?.IsHeldFromInside() != true;
        }

        [HarmonyPatch(typeof(SceneManager), nameof(SceneManager.Internal_SceneLoaded))]
        [HarmonyPrefix]
        internal static void PreSceneLoaded(LoadSceneMode mode)
        {
            if (!_hasFirstSceneLoaded)
                LoadTemplatesWithGameTextures();
            _hasFirstSceneLoaded = true;

            if (mode == LoadSceneMode.Single)
            {
                CrabButtonMenu.ForgetOldScene();
                CrabWindow.HideForNewScene();
            }

            CrabWindow.OpenWaiting();
        }

        [HarmonyPatch(typeof(TMP_Dropdown), nameof(TMP_Dropdown.Show))]
        [HarmonyPrefix]
        internal static void PreDropdownShow(TMP_Dropdown __instance)
        {
            __instance.GetComponentInParent<CrabDropdown>()?.PrepareToOpen();
        }

        [HarmonyPatch(typeof(EscapeUI), nameof(EscapeUI.Update))]
        [HarmonyPrefix]
        internal static bool PreEscapeUiUpdate(EscapeUI __instance)
        {
            if (!Input.GetKeyDown(KeyCode.Escape))
                return true;

            if (CrabTextbox.IsTyping || CrabDropdown.TryCloseListIn(__instance.transform))
                return false;

            return !CrabWindow.IsHoldingInput || CrabWindow.IsInOpenWindow(__instance.transform);
        }

        [HarmonyPatch(typeof(PauseUI), nameof(PauseUI.TogglePause))]
        [HarmonyPrefix]
        internal static bool PreTogglePause()
            => !CrabWindow.IsHoldingInput;

        [HarmonyPatch(typeof(MoveCamera), nameof(MoveCamera.Method_Private_Void_1))]
        [HarmonyPrefix]
        internal static bool PreMoveCameraFreeCam()
            => !CrabWindow.IsHoldingInput && !CrabTextbox.IsTyping;

        [HarmonyPatch(typeof(Chatbox), nameof(Chatbox.Update))]
        [HarmonyPrefix]
        internal static bool PreChatboxUpdate()
            => !CrabTextbox.IsTyping;
    }
}