using System;

namespace Halfling.Serialization;

/// <summary>
/// The base class for attributes that can only be applied to specific serializers.
/// </summary>
public abstract class SerializerSpecificAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the serializer types that this attribute will apply to.
	/// If null, this attribute will apply to all serializers except those specified in ExcludeSerializers.
	/// </summary>
	public Type[]? OnlySerializers { get; set; }

	/// <summary>
	/// Gets or sets the serializer types that this attribute will not apply to if OnlySerializers is null.
	/// </summary>
	public Type[]? ExcludeSerializers { get; set; }

	/// <summary>
	/// Returns whether this attribute applies to a serializer of the specified type.
	/// </summary>
	public virtual bool AppliesToSerializer(Type serializerType)
	{
		if (OnlySerializers != null)
		{
			return Array.IndexOf(OnlySerializers, serializerType) >= 0;
		}
		if (ExcludeSerializers != null)
		{
			return Array.IndexOf(ExcludeSerializers, serializerType) < 0;
		}
		return true;
	}
}
