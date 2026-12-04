using System;
using System.Collections.Generic;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for KeyValuePair objects.
/// </summary>
[DefaultPortableHasher]
public class KeyValuePairHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			return type.GetGenericTypeDefinition() == typeof(KeyValuePair<, >);
		}
		return false;
	}

	public int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		object key = type.GetProperty("Key").GetValue(obj, null);
		object value = type.GetProperty("Value").GetValue(obj, null);
		int hash = 17;
		hash = hash * 23 + h.GetPortableHash(key, member);
		return hash * 23 + h.GetPortableHash(value, member);
	}
}
