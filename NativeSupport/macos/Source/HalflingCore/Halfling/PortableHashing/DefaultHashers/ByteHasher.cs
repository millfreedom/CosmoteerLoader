using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Byte objects.
/// </summary>
[DefaultPortableHasher]
public class ByteHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(byte);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		return (byte)obj;
	}
}
