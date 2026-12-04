using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Enum objects.
/// </summary>
[DefaultPortableHasher]
public class EnumHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type.IsSubclassOf(typeof(Enum));
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		object underlying = Convert.ChangeType(obj, Enum.GetUnderlyingType(type));
		return h.GetPortableHash(underlying, member);
	}
}
