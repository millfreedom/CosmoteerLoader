using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Int32 objects.
/// </summary>
[DefaultPortableHasher]
public class Int32Hasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(int);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		return (int)obj;
	}
}
