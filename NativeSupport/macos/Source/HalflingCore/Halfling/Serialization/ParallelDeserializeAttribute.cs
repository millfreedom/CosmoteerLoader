using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs the serializer that, if possible, the attributed collection should be deserialized in parallel.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class ParallelDeserializeAttribute : SerializerSpecificAttribute
{
	/// <summary>
	/// Gets or sets whether parallel deserialization is enabled for fields and properties marked with ParallelDeserializeAttribute.
	/// The default is enabled.
	/// </summary>
	public static bool EnableParallelDeserialization { get; set; } = true;

	/// <summary>
	/// Returns whether this attribute applies to a serializer of the specified type.
	/// </summary>
	public override bool AppliesToSerializer(Type serializerType)
	{
		if (EnableParallelDeserialization)
		{
			return base.AppliesToSerializer(serializerType);
		}
		return false;
	}
}
