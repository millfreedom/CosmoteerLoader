using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Collections;
using Halfling.Pooling;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Dictionary objects.
/// </summary>
[DefaultPortableHasher]
public class GenericDictionaryHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher hasher, Type type)
	{
		if (!type.IsGenericType || type.ContainsGenericParameters || type.IsGenericTypeDefinition)
		{
			return false;
		}
		Type gtd = type.GetGenericTypeDefinition();
		if (!(gtd == typeof(Dictionary<, >)) && !(gtd == typeof(SortedDictionary<, >)) && !(gtd == typeof(TempDictionary<, >)) && !(gtd == typeof(ReversibleDictionary<, >)))
		{
			return gtd == typeof(IDictionary<, >);
		}
		return true;
	}

	public int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member = null)
	{
		MethodInfo method = typeof(GenericDictionaryHasher).GetMethod("GetPortableHashGeneric", BindingFlags.Static | BindingFlags.NonPublic);
		method = method.MakeGenericMethod(type.GetGenericArguments());
		return (int)method.Invoke(null, new object[3] { hasher, obj, member });
	}

	private static int GetPortableHashGeneric<TKey, TValue>(PortableHasher hasher, IDictionary<TKey, TValue> dict, MemberInfo member)
	{
		int hash = 0;
		hasher.StartedNondeterministicSection();
		foreach (KeyValuePair<TKey, TValue> kvp in dict)
		{
			int subHash = 17;
			subHash = subHash * 23 + hasher.GetPortableHash(kvp.Key, member);
			subHash = subHash * 23 + hasher.GetPortableHash(kvp.Value, member);
			hash ^= subHash;
		}
		hasher.FinishedNondeterministicSection();
		return hash;
	}
}
