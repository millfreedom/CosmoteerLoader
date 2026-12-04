using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs that serializer that it shouldn't handle null serialization and that the attributed type will handle it itself if necessary.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class DisableNullSerializationAttribute : SerializerSpecificAttribute
{
}
