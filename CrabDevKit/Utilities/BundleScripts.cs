using System;
using UnhollowerBaseLib;
using UnhollowerRuntimeLib.Injection;

namespace CrabDevKit.Utilities;

public static class BundleScripts
{
    public const string StubNamespace = "CrabGame";

    internal static void Init()
    {
        InjectorHelpers.Setup();
        foreach (var (name, type) in BundleScriptTable.types)
            Register(name, type);
    }


    private static void Register(string name, Type type)
    {
        IntPtr classPointer = Il2CppClassPointerStore.GetNativeClassPointer(type);
        if (classPointer == IntPtr.Zero)
            throw new InvalidOperationException($"{type.FullName} has no Il2Cpp class.");

        IntPtr image = IL2CPP.il2cpp_class_get_image(classPointer);
        if (IL2CPP.il2cpp_class_from_name(image, StubNamespace, name) != IntPtr.Zero)
            throw new InvalidOperationException($"{StubNamespace}.{name} already names an Il2Cpp class.");

        InjectorHelpers.s_ClassNameLookup.Add((StubNamespace, name, image), classPointer);
    }
}