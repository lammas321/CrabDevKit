using System;
using System.Runtime.InteropServices;
using UnhollowerBaseLib;

namespace CrabDevKit.Utilities;

public static class DimensionalArrayUtil
{
    private const uint Rank = 2;


    public static T[,] ToManagedValues2D<T>(Il2CppObjectBase il2CppArray) where T : struct
        => ReadArray(il2CppArray, ValueClass<T>(), Unbox<T>);

    public static T[,] ToManagedObjects2D<T>(Il2CppObjectBase il2CppArray) where T : Il2CppObjectBase
        => ReadArray(il2CppArray, Il2CppClassPointerStore<T>.NativeClassPtr, element => element?.Cast<T>());

    public static string[,] ToManagedStrings2D(Il2CppObjectBase il2CppArray)
        => ReadArray(il2CppArray, Il2CppClassPointerStore<string>.NativeClassPtr, element => IL2CPP.Il2CppStringToManaged(element?.Pointer ?? IntPtr.Zero));

    public static Il2CppObjectBase FromManagedValues2D<T>(T[,] managed) where T : struct
    {
        IntPtr elementClass = ValueClass<T>();
        return CreateArray(managed, elementClass, value => Box(elementClass, value));
    }

    public static Il2CppObjectBase FromManagedObjects2D<T>(T[,] managed) where T : Il2CppObjectBase
        => CreateArray(managed, Il2CppClassPointerStore<T>.NativeClassPtr, value => value?.Cast<Il2CppSystem.Object>());

    public static Il2CppObjectBase FromManagedStrings2D(string[,] managed)
        => CreateArray(managed, Il2CppClassPointerStore<string>.NativeClassPtr, value => value == null ? null : new Il2CppSystem.String(IL2CPP.ManagedStringToIl2Cpp(value)));


    private static T[,] ReadArray<T>(Il2CppObjectBase il2CppArray, IntPtr elementClass, Func<Il2CppSystem.Object, T> convert)
    {
        if (il2CppArray == null || il2CppArray.Pointer == IntPtr.Zero)
            throw new ArgumentNullException(nameof(il2CppArray));

        if (elementClass == IntPtr.Zero)
            throw new InvalidOperationException($"{typeof(T)} has no Il2Cpp class.");

        Il2CppSystem.Array array = new(il2CppArray.Pointer);
        IntPtr arrayElementClass = IL2CPP.il2cpp_class_get_element_class(IL2CPP.il2cpp_object_get_class(array.Pointer));
        if (array.Rank != Rank || !IL2CPP.il2cpp_class_is_assignable_from(elementClass, arrayElementClass))
            throw new InvalidCastException($"The array isn't a two-dimensional array of {ClassName(elementClass)}.");

        T[,] managed = new T[array.GetLength(0), array.GetLength(1)];
        for (int row = 0; row < managed.GetLength(0); row++)
            for (int column = 0; column < managed.GetLength(1); column++)
                managed[row, column] = convert(array.GetValue(row, column));

        return managed;
    }

    private static Il2CppObjectBase CreateArray<T>(T[,] managed, IntPtr elementClass, Func<T, Il2CppSystem.Object> convert)
    {
        if (managed == null)
            throw new ArgumentNullException(nameof(managed));

        if (elementClass == IntPtr.Zero)
            throw new InvalidOperationException($"{typeof(T)} has no Il2Cpp class.");

        ulong[] lengths = [(ulong)managed.GetLength(0), (ulong)managed.GetLength(1)];
        ulong[] lowerBounds = [0, 0];
        IntPtr arrayClass = IL2CPP.il2cpp_array_class_get(elementClass, Rank);
        IntPtr arrayPointer = IL2CPP.il2cpp_array_new_full(arrayClass, ref lengths[0], ref lowerBounds[0]);

        Il2CppSystem.Array array = new(arrayPointer);
        for (int row = 0; row < managed.GetLength(0); row++)
            for (int column = 0; column < managed.GetLength(1); column++)
                array.SetValue(convert(managed[row, column]), row, column);

        return new Il2CppObjectBase(arrayPointer);
    }

    private static IntPtr ValueClass<T>() where T : struct
    {
        IntPtr valueClass = Il2CppClassPointerStore<T>.NativeClassPtr;
        if (valueClass == IntPtr.Zero)
            throw new InvalidOperationException($"{typeof(T)} has no Il2Cpp class.");

        uint alignment = 0;
        int il2CppSize = IL2CPP.il2cpp_class_value_size(valueClass, ref alignment);
        if (il2CppSize != SizeOf<T>())
            throw new InvalidOperationException($"{typeof(T)} is {SizeOf<T>()} bytes managed but {il2CppSize} bytes in Il2Cpp.");

        return valueClass;
    }

    private static T Unbox<T>(Il2CppSystem.Object boxed) where T : struct
    {
        byte[] bytes = new byte[SizeOf<T>()];
        Marshal.Copy(IL2CPP.il2cpp_object_unbox(boxed.Pointer), bytes, 0, bytes.Length);
        return MemoryMarshal.Read<T>(bytes);
    }

    private static Il2CppSystem.Object Box<T>(IntPtr elementClass, T value) where T : struct
    {
        byte[] bytes = new byte[SizeOf<T>()];
        MemoryMarshal.Write(bytes, ref value);

        GCHandle pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            return new Il2CppSystem.Object(IL2CPP.il2cpp_value_box(elementClass, pinned.AddrOfPinnedObject()));
        }
        finally
        {
            pinned.Free();
        }
    }

    private static int SizeOf<T>() where T : struct
        => MemoryMarshal.AsBytes(new ReadOnlySpan<T>(new T[1])).Length;

    private static string ClassName(IntPtr classPointer)
        => Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(classPointer));
}