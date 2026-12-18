using HarmonyLib;
using System;
using System.Collections.Generic;
using UnhollowerRuntimeLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CrabDevKit.Utilities;

/// <summary>Gives materials from asset bundles the game's own shaders, as Unity can't bundle the compiled copies in a CrabProjectGenerator project.</summary>
public static class BundleShaders
{
    /// <summary>What CrabProjectGenerator puts in front of the name of a shader that only exists compiled.</summary>
    public const string GameShaderPrefix = "Crab Game/";


    internal static void Init()
    {
        Harmony harmony = new($"{MyPluginInfo.PLUGIN_NAME}.{nameof(BundleShaders)}");
        harmony.PatchAll(typeof(Patches));
    }


    /// <summary>Runs by itself after an asset or scene loads. Only needed for assets loaded without UnityEngine.AssetBundle's own methods.</summary>
    public static void Relink()
    {
        Dictionary<int, Shader> gameShaders = FindGameShaders();
        if (gameShaders.Count == 0)
            return;

        foreach (Object loaded in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Material>()))
        {
            Material material = loaded.Cast<Material>();
            Shader shader = material.shader;
            if (shader != null && gameShaders.TryGetValue(shader.GetInstanceID(), out Shader gameShader))
                Relink(material, gameShader);
        }
    }


    private static Dictionary<int, Shader> FindGameShaders()
    {
        Dictionary<int, Shader> gameShaders = [];
        foreach (Object bundled in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Shader>()))
        {
            string name = bundled.name;
            if (!name.StartsWith(GameShaderPrefix, StringComparison.Ordinal))
                continue;

            Shader gameShader = Shader.Find(name[GameShaderPrefix.Length..]);
            if (gameShader == null)
                CrabDevKit.Instance.Log.LogError($"A bundle uses the shader {name}, which this build of the game doesn't have.");
            else
                gameShaders.Add(bundled.GetInstanceID(), gameShader);
        }

        return gameShaders;
    }

    /// <summary>Changing the shader resets the render queue, but keeps every other setting.</summary>
    private static void Relink(Material material, Shader gameShader)
    {
        int renderQueue = material.renderQueue;
        material.shader = gameShader;
        material.renderQueue = renderQueue;
    }


    internal static class Patches
    {
        [HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadAsset_Internal))]
        [HarmonyPatch(typeof(AssetBundle), nameof(AssetBundle.LoadAssetWithSubAssets_Internal))]
        [HarmonyPatch(typeof(AssetBundleRequest), nameof(AssetBundleRequest.GetResult))]
        [HarmonyPatch(typeof(AssetBundleRequest), nameof(AssetBundleRequest.allAssets), MethodType.Getter)]
        [HarmonyPostfix]
        internal static void PostAssetLoad()
        {
            Relink();
        }

        [HarmonyPatch(typeof(SceneManager), nameof(SceneManager.Internal_SceneLoaded))]
        [HarmonyPrefix]
        internal static void PreSceneLoaded()
        {
            Relink();
        }
    }
}