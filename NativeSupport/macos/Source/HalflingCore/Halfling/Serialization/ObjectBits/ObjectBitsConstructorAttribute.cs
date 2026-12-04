using System;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectBits;

/// <summary>
/// When applied to a constructor, indicates that the constructor can be used to deserialize from ObjectBits.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method)]
public class ObjectBitsConstructorAttribute : BaseConstructorAttribute
{
}
