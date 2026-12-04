using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for UInt64 objects.
/// </summary>
[DefaultPortableHasher]
public class UInt64Hasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(ulong);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		ulong val = (ulong)obj;
		return (int)val ^ (int)(val >> 32);
	}
}
