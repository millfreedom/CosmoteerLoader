using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs the serializer that the attributed type should be deserialized as a different type
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class DeserializeAsAttribute : Attribute
{
	/// <summary>
	/// Gets the type that the Serializer should actually return.
	/// </summary>
	public Type Type { get; }

	/// <summary>
	/// Creates a new SerializeAsAttribute.
	/// </summary>
	/// <param name="type">The type that the Serializer should actually return.</param>
	public DeserializeAsAttribute(Type type)
	{
		Type = type;
	}
}
