using System.Reflection;

namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes a method that enables an object to deserialize its own content.
/// </summary>
/// <typeparam name="TSerializer">The type deriving from BaseSerializer.</typeparam>
/// <typeparam name="TSource">The type from which objects will be deserialized.</typeparam>
public interface IBaseContentDeserializable<in TSerializer, in TSource>
{
	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void ReadContentFrom(TSerializer s, TSource source, ProgressTracker? progressTracker, MemberInfo? member);
}
