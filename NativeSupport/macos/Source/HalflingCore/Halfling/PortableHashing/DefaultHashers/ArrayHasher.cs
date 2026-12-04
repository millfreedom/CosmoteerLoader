using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Provides portable hash vlaues for arrays.
/// </summary>
[DefaultPortableHasher]
public class ArrayHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher hasher, Type type)
	{
		return type.IsArray;
	}

	public int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member = null)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		Array array = (Array)obj;
		int hash = 17;
		foreach (object value in array)
		{
			hash = hash * 23 + hasher.GetPortableHash(value, member);
		}
		return hash;
	}
}
