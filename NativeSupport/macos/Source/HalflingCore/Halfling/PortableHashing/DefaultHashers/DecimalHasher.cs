using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash valus for Decimal objects.
/// </summary>
[DefaultPortableHasher]
public class DecimalHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(decimal);
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		return h.GetPortableHash((double)(decimal)obj, member);
	}
}
