using BepInEx.Preloader.Core.Patching;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;

namespace CrabDevKit;

internal static class PreloaderCheck
{
    private const string PreloaderAssemblyName = "lammas123.CrabDevPreloader";
    private const string PreloaderTypeName = "CrabDevPreloader.CrabDevPreloader";


    private static string _problem;


    internal static void Init()
    {
        _problem = FindProblem();
        if (_problem == null)
            return;

        CrabDevKit.Instance.Log.LogError(_problem);

        Harmony harmony = new($"{MyPluginInfo.PLUGIN_NAME}.{nameof(PreloaderCheck)}");
        harmony.PatchAll(typeof(Patches));
    }


    private static string FindProblem()
    {
        Assembly preloader = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == PreloaderAssemblyName);
        if (preloader == null)
            return $"CrabDevKit's preloader is missing, so mods that use CrabDevKit may not work. Reinstall CrabDevKit, and make sure {PreloaderAssemblyName}.dll is in BepInEx's patchers folder.";

        string preloaderVersion = preloader.GetType(PreloaderTypeName, throwOnError: true).GetCustomAttribute<PatcherPluginInfoAttribute>().Version.ToString();
        if (preloaderVersion != MyPluginInfo.PLUGIN_VERSION)
            return $"CrabDevKit is version {MyPluginInfo.PLUGIN_VERSION}, but its preloader is version {preloaderVersion}, so mods that use CrabDevKit may not work. Remove every {PreloaderAssemblyName}.dll from BepInEx's patchers folder, then reinstall CrabDevKit.";

        return null;
    }


    internal static class Patches
    {
        [HarmonyPatch(typeof(MenuUI), nameof(MenuUI.Start))]
        [HarmonyPostfix]
        internal static void PostMainMenuStart()
        {
            Prompt.Instance.NewPrompt(MyPluginInfo.PLUGIN_NAME, $"<size=26>{_problem}</size>");
        }
    }
}