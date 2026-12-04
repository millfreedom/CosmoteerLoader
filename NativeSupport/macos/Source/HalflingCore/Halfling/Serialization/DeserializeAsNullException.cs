using System;

namespace Halfling.Serialization;

/// <summary>
/// Can be thrown from a deserialization constructor to cause the object to be deserialized as a null reference.
/// </summary>
public class DeserializeAsNullException : Exception
{
}
