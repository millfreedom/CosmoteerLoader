using System.Reflection;

namespace Halfling.PortableHashing;

/// <summary>
/// Exposes a method that allows an object to produce its own hash value that is portable across platforms.
/// </summary>
public interface IPortableHashable
{
	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int GetPortableHash(PortableHasher hasher, MemberInfo? member);
}
