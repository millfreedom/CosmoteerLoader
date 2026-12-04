using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Double objects.
/// </summary>
[DefaultPortableHasher]
public class DoubleHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(double);
	}

	public unsafe int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		double val = (double)obj;
		if (val.Equals(0.0))
		{
			return 0;
		}
		long num2 = *(long*)(&val);
		return (int)num2 ^ (int)(num2 >> 32);
	}
}
