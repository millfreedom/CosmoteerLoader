using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Gui.Components.DataBinding;
using Halfling.Pooling;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Provides portable hash values for List objects.
/// </summary>
[DefaultPortableHasher]
public class GenericListHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher hasher, Type type)
	{
		if (type.IsGenericType && !type.ContainsGenericParameters && !type.IsGenericTypeDefinition)
		{
			if (!(type.GetGenericTypeDefinition() == typeof(List<>)) && !(type.GetGenericTypeDefinition() == typeof(TempList<>)) && !(type.GetGenericTypeDefinition() == typeof(ListDataSource<>)) && !(type.GetGenericTypeDefinition() == typeof(IList<>)))
			{
				return type.GetGenericTypeDefinition() == typeof(ICollection<>);
			}
			return true;
		}
		return false;
	}

	public int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member = null)
	{
		MethodInfo method = typeof(GenericListHasher).GetMethod("GetPortableHashGeneric", BindingFlags.Static | BindingFlags.NonPublic);
		method = method.MakeGenericMethod(type.GetGenericArguments());
		return (int)method.Invoke(null, new object[3] { hasher, obj, member });
	}

	private static int GetPortableHashGeneric<T>(PortableHasher hasher, IList<T> list, MemberInfo member)
	{
		int hash = 17;
		for (int i = 0; i < list.Count; i++)
		{
			hash = hash * 17 + hasher.GetPortableHash(list[i], member);
		}
		return hash;
	}
}
