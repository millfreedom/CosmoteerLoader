using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Pooling;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for HashSet objects.
/// </summary>
[DefaultPortableHasher]
public class GenericHashSetHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher hasher, Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(HashSet<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(TempHashSet<>);
			}
			return true;
		}
		return false;
	}

	public int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member = null)
	{
		MethodInfo method = typeof(GenericHashSetHasher).GetMethod("GetPortableHashGeneric", BindingFlags.Static | BindingFlags.NonPublic);
		method = method.MakeGenericMethod(type.GetGenericArguments());
		return (int)method.Invoke(null, new object[3] { hasher, obj, member });
	}

	private static int GetPortableHashGeneric<T>(PortableHasher hasher, HashSet<T> set, MemberInfo member)
	{
		int hash = 0;
		hasher.StartedNondeterministicSection();
		foreach (T value in set)
		{
			hash ^= hasher.GetPortableHash(value, member);
		}
		hasher.FinishedNondeterministicSection();
		return hash;
	}
}
