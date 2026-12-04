using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs the serializer that, when reading or writing a type with the SerialBaseType attribute,
/// that the attributed type is a valid derived type to actually serialize or deserialize.
/// This attribute is only required if the SerialBaseType's Explicit property is true.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
public class SerialDerivedTypeAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the string used to uniquely identify the derived type when serializing or deserializing the base type.
	/// By default (if null), the derived type's short name (that is, it's name without namespace or assembly qualifications) will be used.
	/// </summary>
	public string? TypeName { get; set; }

	/// <summary>
	/// Gets or sets the array of types to use as the derived type's generic arguments when serializing or deserializing the base type.
	/// </summary>
	public Type[]? GenericTypeArguments { get; set; }
}
