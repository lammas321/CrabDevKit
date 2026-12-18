using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using UnhollowerBaseLib;
using UnhollowerBaseLib.Runtime;
using UnhollowerBaseLib.Runtime.VersionSpecific.Class;
using UnhollowerBaseLib.Runtime.VersionSpecific.FieldInfo;
using UnhollowerBaseLib.Runtime.VersionSpecific.Type;

namespace CrabDevPreloader.Injection;

internal sealed class InjectedField(string name, IntPtr fieldClass, IntPtr fieldType)
{
    public string Name { get; } = name;
    public IntPtr FieldClass { get; } = fieldClass;
    public IntPtr FieldType { get; } = fieldType;
    public int Offset { get; set; }
}



internal static class InjectedClassLayout
{
    private const byte HasReferencesMask = 0x20;
    private const int MaximumAlignment = 8;
    private const BindingFlags DeclaredInstanceFields = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;


    private static readonly int _injectedClassDataSize = IntPtr.Size;
    private static readonly ConcurrentDictionary<(IntPtr FieldClass, ushort Attributes), IntPtr> _fieldTypes = new();

    private static int _hasReferencesByteOffset = -1;


    public static unsafe void Rebuild(Type type, IntPtr classPointer, IReadOnlyList<InjectedField> addedFields)
    {
        INativeClassStruct injectedClass = UnityVersionHandler.Wrap((Il2CppClass*)classPointer);
        IntPtr parentPointer = (IntPtr)injectedClass.Parent;
        List<InjectedField> fields = OrderFields(type, injectedClass, addedFields);

        int offset = (int)UnityVersionHandler.Wrap(injectedClass.Parent).InstanceSize;
        bool hasReferences = IL2CPP.il2cpp_class_has_references(parentPointer);
        foreach (InjectedField field in fields)
        {
            (int size, int alignment, bool fieldHasReferences) = Measure(field.FieldClass);
            offset = Align(offset, alignment);
            field.Offset = offset;
            offset += size;
            hasReferences |= fieldHasReferences;
        }

        WriteFields(injectedClass, fields);

        uint instanceSize = (uint)(Align(offset, IntPtr.Size) + _injectedClassDataSize);
        injectedClass.InstanceSize = instanceSize;
        injectedClass.ActualSize = instanceSize;

        if (hasReferences)
            SetHasReferences(classPointer);
    }


    private static List<InjectedField> OrderFields(Type type, INativeClassStruct injectedClass, IReadOnlyList<InjectedField> addedFields)
    {
        Dictionary<string, InjectedField> fieldsByName = ReadFields(injectedClass).Concat(addedFields).ToDictionary(field => field.Name);
        List<InjectedField> ordered = [.. type.GetFields(DeclaredInstanceFields)
            .Where(field => fieldsByName.ContainsKey(field.Name))
            .Select(field => fieldsByName[field.Name])];

        if (ordered.Count != fieldsByName.Count)
            throw new InvalidOperationException($"Il2Cpp fields of {type.FullName} don't match its managed fields.");

        return ordered;
    }

    private static unsafe List<InjectedField> ReadFields(INativeClassStruct injectedClass)
    {
        List<InjectedField> fields = [];
        for (int index = 0; index < injectedClass.FieldCount; index++)
        {
            INativeFieldInfoStruct field = FieldAt(injectedClass.Fields, index);
            IntPtr fieldClass = IL2CPP.il2cpp_class_from_type((IntPtr)field.Type);
            if (!RuntimeSpecificsStore.IsInjected(fieldClass))
            {
                fields.Add(new(Marshal.PtrToStringAnsi(field.Name), fieldClass, (IntPtr)field.Type));
                continue;
            }

            IntPtr nativeClass = NearestNativeClass(fieldClass);
            fields.Add(new(Marshal.PtrToStringAnsi(field.Name), nativeClass, FieldType(nativeClass, UnityVersionHandler.Wrap(field.Type).Attrs)));
        }

        return fields;
    }

    public static IntPtr FieldType(IntPtr fieldClass, ushort attributes)
        => _fieldTypes.GetOrAdd((fieldClass, attributes), key => CreateFieldType(key.FieldClass, key.Attributes));

    private static unsafe IntPtr CreateFieldType(IntPtr fieldClass, ushort attributes)
    {
        INativeTypeStruct classType = UnityVersionHandler.Wrap((Il2CppTypeStruct*)IL2CPP.il2cpp_class_get_type(fieldClass));
        INativeTypeStruct fieldType = UnityVersionHandler.NewType();
        fieldType.Data = classType.Data;
        fieldType.Attrs = attributes;
        fieldType.Type = classType.Type;
        fieldType.ByRef = classType.ByRef;
        fieldType.Pinned = classType.Pinned;
        fieldType.ValueType = classType.ValueType;
        return fieldType.Pointer;
    }

    private static unsafe IntPtr NearestNativeClass(IntPtr classPointer)
    {
        while (RuntimeSpecificsStore.IsInjected(classPointer))
        {
            INativeClassStruct injectedClass = UnityVersionHandler.Wrap((Il2CppClass*)classPointer);
            classPointer = (IntPtr)(injectedClass.EnumType ? injectedClass.ElementClass : injectedClass.Parent);
        }

        return classPointer;
    }

    private static (int Size, int Alignment, bool HasReferences) Measure(IntPtr fieldClass)
    {
        if (!IL2CPP.il2cpp_class_is_valuetype(fieldClass))
            return (IntPtr.Size, IntPtr.Size, true);

        uint alignment = 0;
        int size = IL2CPP.il2cpp_class_value_size(fieldClass, ref alignment);
        return (size, Math.Clamp((int)alignment, 1, MaximumAlignment), IL2CPP.il2cpp_class_has_references(fieldClass));
    }

    private static unsafe void WriteFields(INativeClassStruct injectedClass, List<InjectedField> fields)
    {
        int fieldInfoSize = UnityVersionHandler.FieldInfoSize();
        int byteCount = fields.Count * fieldInfoSize;
        Il2CppFieldInfo* fieldInfos = (Il2CppFieldInfo*)Marshal.AllocHGlobal(Math.Max(byteCount, 1));
        new Span<byte>(fieldInfos, byteCount).Clear();

        for (int index = 0; index < fields.Count; index++)
        {
            INativeFieldInfoStruct fieldInfo = FieldAt(fieldInfos, index);
            fieldInfo.Name = Marshal.StringToHGlobalAnsi(fields[index].Name);
            fieldInfo.Type = (Il2CppTypeStruct*)fields[index].FieldType;
            fieldInfo.Parent = injectedClass.ClassPointer;
            fieldInfo.Offset = fields[index].Offset;
        }

        Il2CppFieldInfo* replacedFieldInfos = injectedClass.Fields;
        injectedClass.Fields = fieldInfos;
        injectedClass.FieldCount = (ushort)fields.Count;
        Marshal.FreeHGlobal((IntPtr)replacedFieldInfos);
    }

    private static unsafe INativeFieldInfoStruct FieldAt(Il2CppFieldInfo* fieldInfos, int index)
        => UnityVersionHandler.Wrap((Il2CppFieldInfo*)((byte*)fieldInfos + index * UnityVersionHandler.FieldInfoSize()));

    private static int Align(int offset, int alignment)
        => (offset + alignment - 1) / alignment * alignment;



    private static void SetHasReferences(IntPtr classPointer)
    {
        if (_hasReferencesByteOffset < 0)
            _hasReferencesByteOffset = FindHasReferencesByteOffset();

        byte flags = Marshal.ReadByte(classPointer, _hasReferencesByteOffset);
        Marshal.WriteByte(classPointer, _hasReferencesByteOffset, (byte)(flags | HasReferencesMask));
    }

    private static int FindHasReferencesByteOffset()
    {
        INativeClassStruct probe = UnityVersionHandler.NewClass(0);
        probe.ValueType = true;

        int[] setBytes = [.. Enumerable.Range(0, UnityVersionHandler.ClassSize()).Where(index => Marshal.ReadByte(probe.Pointer, index) != 0)];
        Marshal.FreeHGlobal(probe.Pointer);

        if (setBytes.Length != 1)
            throw new InvalidOperationException($"Setting Il2CppClass.valuetype changed {setBytes.Length} bytes instead of one.");

        int byteOffset = setBytes[0];
        VerifyHasReferencesBit(Il2CppClassPointerStore<Il2CppSystem.Object>.NativeClassPtr, byteOffset);
        VerifyHasReferencesBit(Il2CppClassPointerStore<Il2CppSystem.Exception>.NativeClassPtr, byteOffset);
        return byteOffset;
    }

    private static void VerifyHasReferencesBit(IntPtr classPointer, int byteOffset)
    {
        bool expected = IL2CPP.il2cpp_class_has_references(classPointer);
        bool actual = (Marshal.ReadByte(classPointer, byteOffset) & HasReferencesMask) != 0;
        if (expected != actual)
            throw new InvalidOperationException($"Il2CppClass.has_references isn't at byte {byteOffset}, mask 0x{HasReferencesMask:X2}.");
    }
}