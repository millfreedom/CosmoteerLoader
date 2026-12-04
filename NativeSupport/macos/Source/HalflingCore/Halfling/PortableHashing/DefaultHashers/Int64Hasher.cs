using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Int64 objects.
/// </summary>
[DefaultPortableHasher]
public class Int64Hasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(long);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		long val = (long)obj;
		return (int)val ^ (int)(val >> 32);
	}
}
