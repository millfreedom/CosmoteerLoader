using System;
using Halfling.Serialization.Base;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// When applied to a constructor, indicates that the constructor can be used to deserialize from ObjectText.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Method)]
public class ObjectTextConstructorAttribute : BaseConstructorAttribute
{
}
