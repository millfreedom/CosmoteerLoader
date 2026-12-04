using System;

namespace Halfling.Serialization.Base;

/// <summary>
/// The base class for attributes that, when applied to a constructor, indicates that the constructor
/// can be used for deserialization from a particular type as indicated by the derived class.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method)]
public abstract class BaseConstructorAttribute : Attribute
{
}
