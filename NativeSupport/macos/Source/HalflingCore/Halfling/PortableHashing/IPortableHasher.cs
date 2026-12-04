using System;
using System.Reflection;

namespace Halfling.PortableHashing;

/// <summary>
/// Exposes methods that enable an object to produce cross-platform hash values for other objects.
/// </summary>
public interface IPortableHasher
{
	/// <summary>
	/// Returns whether this object can produce a portable hash value for the specified type.
	/// </summary>
	bool CanPortableHash(PortableHasher hasher, Type type);

	/// <summary>
	/// Returns a hash value of the specified object that is portable across platforms.
	/// </summary>
	int GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member);
}
