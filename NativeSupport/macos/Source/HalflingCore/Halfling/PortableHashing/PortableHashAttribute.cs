using System;

namespace Halfling.PortableHashing;

/// <summary>
/// Informs the PortableHasher that the specified field or property should be used to compute a hash value.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class PortableHashAttribute : Attribute
{
}
