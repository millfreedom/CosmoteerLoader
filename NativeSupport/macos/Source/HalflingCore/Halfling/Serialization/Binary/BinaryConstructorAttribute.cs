using System;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.Binary;

/// <summary>
/// When applied to a constructor, indicates that the constructor can be used to deserialize from binary.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method)]
public class BinaryConstructorAttribute : BaseConstructorAttribute
{
}
