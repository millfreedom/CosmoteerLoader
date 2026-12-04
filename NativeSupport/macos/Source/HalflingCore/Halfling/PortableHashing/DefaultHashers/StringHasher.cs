using System;
using System.Reflection;

namespace Halfling.PortableHashing.DefaultHashers;

/// <summary>
/// Produces portable hash values for String objects.
/// </summary>
[DefaultPortableHasher]
public class StringHasher : IPortableHasher
{
	public bool CanPortableHash(PortableHasher h, Type type)
	{
		return type == typeof(string);
	}

	public int GetPortableHash(PortableHasher? h, object? obj, Type? type, MemberInfo? member = null)
	{
		string s = (string)obj;
		if (s == null)
		{
			return 0;
		}
		int num = 352654597;
		int num2 = num;
		int curChar = 0;
		for (int i = s.Length; i > 0; i -= 4)
		{
			num = ((num << 5) + num + (num >> 27)) ^ (int)(s[curChar] | ((curChar < s.Length - 1) ? ((uint)s[curChar + 1] << 16) : 0));
			if (i <= 2)
			{
				break;
			}
			curChar += 2;
			num2 = ((num2 << 5) + num2 + (num2 >> 27)) ^ (int)(s[curChar] | ((curChar < s.Length - 1) ? ((uint)s[curChar + 1] << 16) : 0));
			curChar += 2;
		}
		return num + num2 * 1566083941;
	}
}
