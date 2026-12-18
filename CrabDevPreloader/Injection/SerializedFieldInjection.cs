using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using UnhollowerBaseLib;
using UnhollowerBaseLib.Attributes;
using UnhollowerBaseLib.Runtime;
using UnhollowerBaseLib.Runtime.VersionSpecific.Class;
using UnhollowerBaseLib.Runtime.VersionSpecific.MethodInfo;
using UnhollowerRuntimeLib;
using Il2CppException = UnhollowerBaseLib.Il2CppException;
using ISerializationCallbackReceiver = UnityEngine.ISerializationCallbackReceiver;
using static CrabDevPreloader.CrabDevPreloader;

namespace CrabDevPreloader.Injection;

internal enum SerializedFieldKind
{
    Value,
    Enum,
    String,
    Reference
}



internal sealed class SerializedField
{
    private readonly Func<IntPtr, object> _readValue;
    private readonly Action<IntPtr, object> _writeValue;
    private readonly MethodInfo _wrapReference;


    public FieldInfo Field { get; }
    public SerializedFieldKind Kind { get; }
    public InjectedField Native { get; }


    public SerializedField(FieldInfo field, SerializedFieldKind kind, IntPtr nativeClass, Type nativeValueType)
    {
        Field = field;
        Kind = kind;
        Native = new(field.Name, nativeClass, InjectedClassLayout.FieldType(nativeClass, SerializedFieldInjection.PublicFieldAttributes));

        if (nativeValueType != null)
        {
            _readValue = (Func<IntPtr, object>)GenericHelper(nameof(ReadValue), nativeValueType).CreateDelegate(typeof(Func<IntPtr, object>));
            _writeValue = (Action<IntPtr, object>)GenericHelper(nameof(WriteValue), nativeValueType).CreateDelegate(typeof(Action<IntPtr, object>));
        }

        if (kind == SerializedFieldKind.Reference)
            _wrapReference = typeof(Il2CppObjectBase).GetMethod(nameof(Il2CppObjectBase.TryCast)).MakeGenericMethod(field.FieldType);
    }


    public void CopyToManaged(IntPtr objectPointer, object managed)
    {
        IntPtr address = objectPointer + Native.Offset;
        Field.SetValue(managed, ReadNative(address));
    }

    public void CopyToNative(IntPtr objectPointer, object managed)
    {
        IntPtr address = objectPointer + Native.Offset;
        object value = Field.GetValue(managed);
        switch (Kind)
        {
            case SerializedFieldKind.Value:
            case SerializedFieldKind.Enum:
                _writeValue(address, value);
                break;

            case SerializedFieldKind.String:
                IL2CPP.il2cpp_gc_wbarrier_set_field(objectPointer, address, IL2CPP.ManagedStringToIl2Cpp((string)value));
                break;

            case SerializedFieldKind.Reference:
                IL2CPP.il2cpp_gc_wbarrier_set_field(objectPointer, address, IL2CPP.Il2CppObjectBaseToPtr((Il2CppObjectBase)value));
                break;
        }
    }


    private object ReadNative(IntPtr address)
        => Kind switch
        {
            SerializedFieldKind.Value => _readValue(address),
            SerializedFieldKind.Enum => Enum.ToObject(Field.FieldType, _readValue(address)),
            SerializedFieldKind.String => IL2CPP.Il2CppStringToManaged(Marshal.ReadIntPtr(address)),
            SerializedFieldKind.Reference => WrapReference(Marshal.ReadIntPtr(address)),
            _ => throw new InvalidOperationException($"Unknown serialized field kind {Kind}.")
        };

    private object WrapReference(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero)
            return null;

        return _wrapReference.Invoke(new Il2CppObjectBase(pointer), null);
    }


    public static int ManagedSize(Type valueType)
        => (int)GenericHelper(nameof(SizeOf), valueType).Invoke(null, null);

    private static MethodInfo GenericHelper(string name, Type valueType)
        => typeof(SerializedField).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(valueType);

    private static object ReadValue<T>(IntPtr address) where T : struct
    {
        byte[] bytes = new byte[SizeOf<T>()];
        Marshal.Copy(address, bytes, 0, bytes.Length);
        return MemoryMarshal.Read<T>(bytes);
    }

    private static void WriteValue<T>(IntPtr address, object value) where T : struct
    {
        T typedValue = (T)value;
        byte[] bytes = new byte[SizeOf<T>()];
        MemoryMarshal.Write(bytes, ref typedValue);
        Marshal.Copy(bytes, 0, address, bytes.Length);
    }

    private static int SizeOf<T>() where T : struct
        => MemoryMarshal.AsBytes(new Span<T>(new T[1])).Length;
}



internal sealed class SerializedClass(IReadOnlyList<SerializedField> fields, MethodInfo beforeSerialize, MethodInfo afterDeserialize, IntPtr nativeBeforeSerialize, IntPtr nativeAfterDeserialize)
{
    public IReadOnlyList<SerializedField> Fields { get; } = fields;
    public MethodInfo BeforeSerialize { get; } = beforeSerialize;
    public MethodInfo AfterDeserialize { get; } = afterDeserialize;
    public IntPtr NativeBeforeSerialize { get; } = nativeBeforeSerialize;
    public IntPtr NativeAfterDeserialize { get; } = nativeAfterDeserialize;


    public void CopyToManaged(IntPtr objectPointer, object managed)
    {
        foreach (SerializedField field in Fields)
            field.CopyToManaged(objectPointer, managed);
    }

    public void CopyToNative(IntPtr objectPointer, object managed)
    {
        foreach (SerializedField field in Fields)
            field.CopyToNative(objectPointer, managed);
    }
}



internal static class SerializedFieldInjection
{
    public const ushort PublicFieldAttributes = (ushort)FieldAttributes.Public;

    private const string InjectSerializedFieldsAttributeName = "CrabDevKit.Utilities.InjectSerializedFieldsAttribute";
    private const string InjectedSerializeFieldAttributeName = "CrabDevKit.Utilities.InjectedSerializeFieldAttribute";
    private const string BeforeSerializeName = nameof(ISerializationCallbackReceiver.OnBeforeSerialize);
    private const string AfterDeserializeName = nameof(ISerializationCallbackReceiver.OnAfterDeserialize);
    private const BindingFlags DeclaredInstanceMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;


    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ObjectCallback(IntPtr objectPointer);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr CallbackInvoker(IntPtr methodPointer, IntPtr methodInfo, IntPtr objectPointer, IntPtr arguments);


    private static readonly ConcurrentDictionary<IntPtr, SerializedClass> _serializedClasses = new();

    private static readonly ObjectCallback _beforeSerializeCallback = BeforeSerialize;
    private static readonly ObjectCallback _afterDeserializeCallback = AfterDeserialize;
    private static readonly CallbackInvoker _beforeSerializeInvoker = InvokeBeforeSerialize;
    private static readonly CallbackInvoker _afterDeserializeInvoker = InvokeAfterDeserialize;


    private static IntPtr ReceiverClass
        => Il2CppClassPointerStore<ISerializationCallbackReceiver>.NativeClassPtr;


    public static bool IsOptedIn(Type type)
    {
        for (Type declaringType = type; declaringType != null; declaringType = declaringType.BaseType)
            if (HasAttribute(declaringType, InjectSerializedFieldsAttributeName))
                return true;

        return false;
    }

    public static List<SerializedField> SelectFields(Type type)
        => [.. type.GetFields(DeclaredInstanceMembers)
            .Where(IsSerializedByUnity)
            .Select(field => CreateSerializedField(type, field))
            .Where(field => field != null)];

    public static void RegisterBaseType(Type type, RegisterTypeOptions options)
    {
        if (Il2CppClassPointerStore.GetNativeClassPointer(type.BaseType) == IntPtr.Zero)
            ClassInjector.RegisterTypeInIl2Cpp(type.BaseType, new RegisterTypeOptions { LogSuccess = options.LogSuccess });
    }

    public static unsafe RegisterTypeOptions WithCallbackReceiver(Type type, RegisterTypeOptions options)
    {
        Type baseType = type.BaseType;
        if (IL2CPP.il2cpp_class_is_assignable_from(ReceiverClass, Il2CppClassPointerStore.GetNativeClassPointer(baseType)))
            return options;

        Il2CppInterfaceCollection interfaces = options.Interfaces ?? new Il2CppInterfaceCollection(type.GetCustomAttribute<Il2CppImplementsAttribute>()?.Interfaces ?? options.InterfacesResolver?.Invoke(type) ?? Type.EmptyTypes);
        if (interfaces.Any(@interface => (IntPtr)@interface.ClassPointer == ReceiverClass))
            return options;

        return new RegisterTypeOptions
        {
            LogSuccess = options.LogSuccess,
            Interfaces = new Il2CppInterfaceCollection(interfaces.Append(UnityVersionHandler.Wrap((Il2CppClass*)ReceiverClass)))
        };
    }

    public static unsafe void Register(Type type, IntPtr classPointer, IReadOnlyList<SerializedField> ownFields)
    {
        INativeClassStruct injectedClass = UnityVersionHandler.Wrap((Il2CppClass*)classPointer);
        INativeClassStruct parentClass = UnityVersionHandler.Wrap(injectedClass.Parent);
        _serializedClasses.TryGetValue(parentClass.Pointer, out SerializedClass parent);

        int beforeSerializeSlot = CallbackSlot(injectedClass, BeforeSerializeName);
        int afterDeserializeSlot = CallbackSlot(injectedClass, AfterDeserializeName);

        _serializedClasses[classPointer] = new(
            [.. (parent?.Fields ?? []).Concat(ownFields)],
            FindCallback(type, BeforeSerializeName),
            FindCallback(type, AfterDeserializeName),
            NativeCallback(ParentImplementation(parentClass, beforeSerializeSlot), parent?.NativeBeforeSerialize ?? IntPtr.Zero),
            NativeCallback(ParentImplementation(parentClass, afterDeserializeSlot), parent?.NativeAfterDeserialize ?? IntPtr.Zero));

        WriteCallbackSlot(injectedClass, beforeSerializeSlot, BeforeSerializeName, _beforeSerializeInvoker, _beforeSerializeCallback);
        WriteCallbackSlot(injectedClass, afterDeserializeSlot, AfterDeserializeName, _afterDeserializeInvoker, _afterDeserializeCallback);
    }

    public static void CopyDefaultsToNative(Il2CppObjectBase managed)
    {
        if (_serializedClasses.TryGetValue(managed.ObjectClass, out SerializedClass serializedClass))
            serializedClass.CopyToNative(managed.Pointer, managed);
    }



    private static bool IsSerializedByUnity(FieldInfo field)
        => !field.IsInitOnly &&
            !field.IsLiteral &&
            !field.IsNotSerialized &&
            !field.Name.Contains('.') &&
            !IsUnhollowerField(field.FieldType) &&
            (field.IsPublic || HasAttribute(field, InjectedSerializeFieldAttributeName));

    private static bool HasAttribute(MemberInfo member, string attributeName)
        => member.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == attributeName);

    private static bool IsUnhollowerField(Type fieldType)
        => fieldType.IsGenericType &&
            (fieldType.GetGenericTypeDefinition() == typeof(Il2CppValueField<>) || fieldType.GetGenericTypeDefinition() == typeof(Il2CppReferenceField<>));

    private static SerializedField CreateSerializedField(Type type, FieldInfo field)
    {
        Type fieldType = field.FieldType;
        if (fieldType.IsEnum)
        {
            Type underlyingType = Enum.GetUnderlyingType(fieldType);
            return new(field, SerializedFieldKind.Enum, Il2CppClassPointerStore.GetNativeClassPointer(underlyingType), underlyingType);
        }

        if (fieldType == typeof(IntPtr) || fieldType == typeof(UIntPtr))
            return null;

        if (fieldType.IsPrimitive)
            return new(field, SerializedFieldKind.Value, Il2CppClassPointerStore.GetNativeClassPointer(fieldType), fieldType);

        if (fieldType == typeof(string))
            return new(field, SerializedFieldKind.String, Il2CppClassPointerStore.GetNativeClassPointer(fieldType), null);

        IntPtr nativeClass = Il2CppClassPointerStore.GetNativeClassPointer(fieldType);
        if (fieldType.IsValueType && nativeClass != IntPtr.Zero)
            return CreateValueField(type, field, nativeClass);

        if (IsInjectedSerializableClass(fieldType))
            throw new InvalidOperationException($"{type.FullName}.{field.Name} is a {fieldType} field, which Unity would serialize but can't be injected. Use a UnityEngine.Object or mark it [NonSerialized].");

        if (typeof(Il2CppObjectBase).IsAssignableFrom(fieldType))
            return new(field, SerializedFieldKind.Reference, NearestNativeClass(type, field), null);

        if (IsSerializableManagedType(fieldType))
            throw new InvalidOperationException($"{type.FullName}.{field.Name} is a {fieldType} field, which Unity would serialize but can't be injected. Use an Il2Cpp type or mark it [NonSerialized].");

        return null;
    }

    private static SerializedField CreateValueField(Type type, FieldInfo field, IntPtr nativeClass)
    {
        uint alignment = 0;
        int nativeSize = IL2CPP.il2cpp_class_value_size(nativeClass, ref alignment);
        int managedSize = SerializedField.ManagedSize(field.FieldType);
        if (nativeSize != managedSize)
            throw new InvalidOperationException($"{type.FullName}.{field.Name} is a {field.FieldType} field, which is {managedSize} bytes managed but {nativeSize} bytes in Il2Cpp.");

        return new(field, SerializedFieldKind.Value, nativeClass, field.FieldType);
    }

    private static IntPtr NearestNativeClass(Type type, FieldInfo field)
    {
        for (Type nativeType = field.FieldType; typeof(Il2CppObjectBase).IsAssignableFrom(nativeType); nativeType = nativeType.BaseType)
        {
            IntPtr nativeClass = Il2CppClassPointerStore.GetNativeClassPointer(nativeType);
            if (nativeClass != IntPtr.Zero && !RuntimeSpecificsStore.IsInjected(nativeClass))
                return nativeClass;
        }

        throw new InvalidOperationException($"{type.FullName}.{field.Name} is a {field.FieldType} field, which has no Il2Cpp base class.");
    }

    private static bool IsInjectedSerializableClass(Type fieldType)
        => fieldType.IsSerializable &&
            typeof(Il2CppObjectBase).IsAssignableFrom(fieldType) &&
            !typeof(UnityEngine.Object).IsAssignableFrom(fieldType) &&
            IsModClass(Il2CppClassPointerStore.GetNativeClassPointer(fieldType));

    private static bool IsModClass(IntPtr nativeClass)
        => nativeClass == IntPtr.Zero || RuntimeSpecificsStore.IsInjected(nativeClass);

    private static bool IsSerializableManagedType(Type fieldType)
        => fieldType.IsArray ||
            (fieldType.IsGenericType && fieldType.GetGenericTypeDefinition() == typeof(List<>)) ||
            (fieldType.IsSerializable && fieldType.Assembly != typeof(object).Assembly);



    private static MethodInfo FindCallback(Type type, string name)
    {
        for (Type declaringType = type; RuntimeSpecificsStore.IsInjected(Il2CppClassPointerStore.GetNativeClassPointer(declaringType)); declaringType = declaringType.BaseType)
        {
            MethodInfo callback = declaringType.GetMethod(name, DeclaredInstanceMembers, null, Type.EmptyTypes, null);
            if (callback != null)
                return callback;
        }

        return null;
    }

    private static unsafe int CallbackSlot(INativeClassStruct injectedClass, string name)
        => ReceiverVtableOffset(injectedClass) + UnityVersionHandler.Wrap((Il2CppMethodInfo*)IL2CPP.il2cpp_class_get_method_from_name(ReceiverClass, name, 0)).Slot;

    private static unsafe IntPtr ParentImplementation(INativeClassStruct parentClass, int slot)
        => slot < parentClass.VtableCount ? (IntPtr)((VirtualInvokeData*)parentClass.VTable)[slot].method : IntPtr.Zero;

    private static unsafe IntPtr NativeCallback(IntPtr parentImplementation, IntPtr inheritedCallback)
        => parentImplementation == IntPtr.Zero || RuntimeSpecificsStore.IsInjected((IntPtr)UnityVersionHandler.Wrap((Il2CppMethodInfo*)parentImplementation).Class)
            ? inheritedCallback
            : parentImplementation;

    private static unsafe void WriteCallbackSlot(INativeClassStruct injectedClass, int slot, string name, CallbackInvoker invoker, ObjectCallback callback)
    {
        INativeMethodInfoStruct method = UnityVersionHandler.NewMethod();
        method.Name = Marshal.StringToHGlobalAnsi(name);
        method.Class = injectedClass.ClassPointer;
        method.InvokerMethod = Marshal.GetFunctionPointerForDelegate(invoker);
        method.MethodPointer = Marshal.GetFunctionPointerForDelegate(callback);
        method.Slot = (ushort)slot;
        method.ReturnType = (Il2CppTypeStruct*)IL2CPP.il2cpp_class_get_type(Il2CppClassPointerStore<Il2CppSystem.Void>.NativeClassPtr);
        method.Flags = Il2CppMethodFlags.METHOD_ATTRIBUTE_PUBLIC | Il2CppMethodFlags.METHOD_ATTRIBUTE_VIRTUAL | Il2CppMethodFlags.METHOD_ATTRIBUTE_FINAL | Il2CppMethodFlags.METHOD_ATTRIBUTE_HIDE_BY_SIG;

        VirtualInvokeData* vtable = (VirtualInvokeData*)injectedClass.VTable;
        vtable[slot].methodPtr = method.MethodPointer;
        vtable[slot].method = method.MethodInfoPointer;
    }

    private static unsafe int ReceiverVtableOffset(INativeClassStruct injectedClass)
    {
        for (int index = 0; index < injectedClass.InterfaceOffsetsCount; index++)
            if ((IntPtr)injectedClass.InterfaceOffsets[index].interfaceType == ReceiverClass)
                return injectedClass.InterfaceOffsets[index].offset;

        throw new InvalidOperationException($"{Marshal.PtrToStringAnsi(injectedClass.Name)} doesn't implement ISerializationCallbackReceiver.");
    }



    private static IntPtr InvokeBeforeSerialize(IntPtr methodPointer, IntPtr methodInfo, IntPtr objectPointer, IntPtr arguments)
    {
        BeforeSerialize(objectPointer);
        return IntPtr.Zero;
    }

    private static IntPtr InvokeAfterDeserialize(IntPtr methodPointer, IntPtr methodInfo, IntPtr objectPointer, IntPtr arguments)
    {
        AfterDeserialize(objectPointer);
        return IntPtr.Zero;
    }

    private static void BeforeSerialize(IntPtr objectPointer)
    {
        try
        {
            (SerializedClass serializedClass, object managed) = Resolve(objectPointer);
            InvokeNative(serializedClass.NativeBeforeSerialize, objectPointer);
            serializedClass.BeforeSerialize?.Invoke(managed, null);
            serializedClass.CopyToNative(objectPointer, managed);
        }
        catch (Exception exception)
        {
            Logger.LogError($"OnBeforeSerialize failed for {ClassName(objectPointer)}: {exception}");
        }
    }

    private static void AfterDeserialize(IntPtr objectPointer)
    {
        try
        {
            (SerializedClass serializedClass, object managed) = Resolve(objectPointer);
            InvokeNative(serializedClass.NativeAfterDeserialize, objectPointer);
            serializedClass.CopyToManaged(objectPointer, managed);
            serializedClass.AfterDeserialize?.Invoke(managed, null);
        }
        catch (Exception exception)
        {
            Logger.LogError($"OnAfterDeserialize failed for {ClassName(objectPointer)}: {exception}");
        }
    }

    private static unsafe void InvokeNative(IntPtr method, IntPtr objectPointer)
    {
        if (method == IntPtr.Zero)
            return;

        IntPtr exception = IntPtr.Zero;
        IL2CPP.il2cpp_runtime_invoke(method, objectPointer, null, ref exception);
        Il2CppException.RaiseExceptionIfNecessary(exception);
    }

    private static (SerializedClass SerializedClass, object Managed) Resolve(IntPtr objectPointer)
    {
        IntPtr classPointer = IL2CPP.il2cpp_object_get_class(objectPointer);
        if (!_serializedClasses.TryGetValue(classPointer, out SerializedClass serializedClass))
            throw new InvalidOperationException($"{ClassName(objectPointer)} has no injected serialized fields.");

        return (serializedClass, ClassInjectorBase.GetMonoObjectFromIl2CppPointer(objectPointer));
    }

    private static string ClassName(IntPtr objectPointer)
        => Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(IL2CPP.il2cpp_object_get_class(objectPointer)));
}