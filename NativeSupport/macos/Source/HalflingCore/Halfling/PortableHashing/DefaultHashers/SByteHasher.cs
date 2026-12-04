using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for SByte objects.
/// </summary>
[DefaultPortableHasher]
public class SByteHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(sbyte);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		return (sbyte)obj;
	}
}
