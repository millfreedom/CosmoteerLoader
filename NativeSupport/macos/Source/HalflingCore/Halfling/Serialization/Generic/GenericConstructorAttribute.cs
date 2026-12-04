using System;

namespace Halfling.Serialization.Generic;

/// <summary>
/// When applied to a constructor, indicates that the constructor can be used to deserialize from generic serial streams.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method)]
public class GenericConstructorAttribute : Attribute
{
}
