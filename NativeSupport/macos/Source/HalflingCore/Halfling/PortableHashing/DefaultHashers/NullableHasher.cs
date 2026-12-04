using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for nullable value types.
/// </summary>
[DefaultPortableHasher]
public class NullableHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher hasher, Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(Nullable<>);
		}
		return false;
	}

	public int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member = null)
	{
		if (obj == null)
		{
			return 0;
		}
		return hasher.GetPortableHash(obj, Nullable.GetUnderlyingType(type), member);
	}
}
