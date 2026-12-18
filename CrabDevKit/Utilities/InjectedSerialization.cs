using System;

namespace CrabDevKit.Utilities;

[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class InjectSerializedFieldsAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class InjectedSerializeFieldAttribute : Attribute
{
}