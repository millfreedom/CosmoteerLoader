using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for Single objects.
/// </summary>
[DefaultPortableHasher]
public class SingleHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(float);
	}

	public unsafe int GetPortableHash(PortableHasher h, object? obj, Type type, MemberInfo? member = null)
	{
		float val = (float)obj;
		if (val.Equals(0f))
		{
			return 0;
		}
		return *(int*)(&val);
	}
}
