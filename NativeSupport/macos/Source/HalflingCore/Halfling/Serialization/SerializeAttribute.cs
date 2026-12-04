using System;

namespace Halfling.Serialization;

/// <summary>
/// When attributed to a field or property, allows the serialization and deserialization behavior of that field or property to be customized.
/// If the SerializeContent attribute is defined on a class and the Explicit property is true, then only fields and properties
/// with a Serialize attribute will be serialized and deserialized.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true)]
public class SerializeAttribute : SerializerSpecificAttribute
{
	/// <summary>
	/// Set to false to prevent deserialization.
	/// </summary>
	public bool Read { get; set; } = true;

	/// <summary>
	/// Set to false to prevent serialization.
	/// </summary>
	public bool Write { get; set; } = true;

	/// <summary>
	/// Gets or sets the ReadFlags used when deserializing the attributed field or property.
	/// </summary>
	public ReadFlags ReadFlags { get; set; }

	/// <summary>
	/// Gets or sets the WriteFlags used when deserializing the attributed field or property.
	/// </summary>
	public WriteFlags WriteFlags { get; set; }

	/// <summary>
	/// Gets or sets whether the attributed field or property is optional when deserializing.
	/// </summary>
	public bool Optional { get; set; }

	/// <summary>
	/// Gets or sets whether, when deserialize the attributed field or property, it is assumed to already
	/// exist and only its content will be deserialized instead of creating a whole new instance.
	/// The attributed field or property is assumed to be non-null when deserializing.
	/// </summary>
	public bool ReadContentOnly { get; set; }

	/// <summary>
	/// Gets or sets the alias to use when serializing and deserializing the attributed field or property.
	/// If null, the name of the attributed property will be used.
	/// </summary>
	public string? Alias { get; set; }

	/// <summary>
	/// Gets or sets the alternate aliases that can be used to deserialize this field if the main alias isn't found.
	/// </summary>
	public string[]? AlternateAliases { get; set; }

	/// <summary>
	/// If not null and Optional is true, stores the default value to be placed in the attributed field or property.
	/// </summary>
	public object? DefaultValue { get; set; }

	/// <summary>
	/// Gets or sets the relative progress weight to use when serializing or deserializing the attributed field or property.
	/// </summary>
	public float ProgressWeight { get; set; } = 1f;

	/// <summary>
	/// Gets or sets a type of custom serializer to use for the attributed field or property in place of the normal serialization process.
	/// </summary>
	public Type? OverrideSerializer { get; set; }

	/// <summary>
	/// Gets or sets a type of custom deserializer to use for the attributed field or property in place of the normal deserialization process.
	/// </summary>
	public Type? OverrideDeserializer { get; set; }

	/// <summary>
	/// Gets or sets a type of custom content deserializer to use for the attributed field or property in place of the normal content deserialization process.
	/// </summary>
	public Type? OverrideContentDeserializer { get; set; }

	/// <summary>
	/// Gets or sets whether the MemberInfo passed when deserializing the attributed field or property will be the MemberInfo passed when deserializing the containing object,
	/// as opposed to the MemberInfo of the attributed field or property itself.
	/// </summary>
	public bool InheritMember { get; set; }
}
