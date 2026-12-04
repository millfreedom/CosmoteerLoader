using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs the serializer that, when serializing, it should only serialize each unique instance of the attributed object once and reference
/// back to the already-serialized object when it is referenced multiple times. When deserializing, the serializer will return the same
/// instance when a reference is read.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface)]
public class TrackMultipleReferencesAttribute : SerializerSpecificAttribute
{
}
