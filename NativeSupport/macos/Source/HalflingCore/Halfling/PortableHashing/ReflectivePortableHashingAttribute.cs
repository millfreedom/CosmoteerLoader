using System;

namespace Halfling.PortableHashing;

/// <summary>
/// Allows reflective portable hashing of the attributed type.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class ReflectivePortableHashingAttribute : Attribute
{
	/// <summary>
	/// If true, only those fields and properties explicitly marked with the [PortableHash] attribute will be included in the hash.
	/// </summary>
	public bool Explicit { get; set; }
}
