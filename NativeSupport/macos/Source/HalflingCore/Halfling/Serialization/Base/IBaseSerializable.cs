using System.Reflection;

namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes a method that enables an object to serialize itself.
/// </summary>
/// <typeparam name="TSerializer">The type deriving from BaseSerializer.</typeparam>
/// <typeparam name="TDest">The type to which objects will be serialized.</typeparam>
public interface IBaseSerializable<in TSerializer, in TDest>
{
	/// <summary>
	/// Writes this object to the specified destination object.
	/// </summary>
	void WriteTo(TSerializer s, TDest dest, ProgressTracker? progressTracker, MemberInfo? member);
}
