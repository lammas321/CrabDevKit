using CrabDevPreloader.Injection;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using UnhollowerBaseLib;
using UnhollowerBaseLib.Runtime;
using UnhollowerRuntimeLib;
using static CrabDevPreloader.CrabDevPreloader;

namespace CrabDevPreloader.Patches;

internal static class ClassInjectorPatches
{
    internal static void Init()
    {
        Logger.LogInfo("Applying Harmony patches for ClassInjector...");

        Harmony harmony = new(MyPluginInfo.PLUGIN_NAME);
        harmony.PatchAll(typeof(ClassInjectorPatches));
    }



    [HarmonyPatch(typeof(ClassInjector), nameof(ClassInjector.RegisterTypeInIl2Cpp), [typeof(Type), typeof(RegisterTypeOptions)])]
    [HarmonyPrefix]
    private static void RegisterTypeInIl2CppPrefix(Type type, ref RegisterTypeOptions options, out List<SerializedField> __state)
    {
        __state = null;
        if (type == null || type.ContainsGenericParameters || Il2CppClassPointerStore.GetNativeClassPointer(type) != IntPtr.Zero)
            return;

        if (!SerializedFieldInjection.IsOptedIn(type))
        {
            __state = [];
            return;
        }

        SerializedFieldInjection.RegisterBaseType(type, options);
        __state = SerializedFieldInjection.SelectFields(type);
        options = SerializedFieldInjection.WithCallbackReceiver(type, options);
    }

    [HarmonyPatch(typeof(ClassInjector), nameof(ClassInjector.RegisterTypeInIl2Cpp), [typeof(Type), typeof(RegisterTypeOptions)])]
    [HarmonyPostfix]
    private static void RegisterTypeInIl2CppPostfix(Type type, List<SerializedField> __state)
    {
        if (__state == null)
            return;

        IntPtr classPointer = Il2CppClassPointerStore.GetNativeClassPointer(type);
        InjectedClassLayout.Rebuild(type, classPointer, [.. __state.Select(field => field.Native)]);

        if (SerializedFieldInjection.IsOptedIn(type))
            SerializedFieldInjection.Register(type, classPointer, __state);
    }


    [HarmonyPatch(typeof(ClassInjector), nameof(ClassInjector.ProcessNewObject))]
    [HarmonyPostfix]
    private static void ProcessNewObjectPostfix(Il2CppObjectBase obj)
    {
        SerializedFieldInjection.CopyDefaultsToNative(obj);
    }


    [HarmonyPatch(typeof(ClassInjector), nameof(ClassInjector.Finalize), [typeof(IntPtr)])]
    [HarmonyPrefix]
    private static bool FinalizePrefix(IntPtr ptr)
        => ClassInjectorBase.GetGcHandlePtrFromIl2CppObject(ptr) != IntPtr.Zero;
}