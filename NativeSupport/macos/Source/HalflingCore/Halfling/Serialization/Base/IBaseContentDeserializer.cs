using System;
using System.Reflection;

namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes methods that enable an object to deserialize the content of other objects.
/// </summary>
public interface IBaseContentDeserializer<in TSerializer, in TSource>
{
	/// <summary>
	/// Returns whether this object can read the content of an object of the specified type.
	/// </summary>
	bool CanReadContent(Type type);

	/// <summary>
	/// Reads the content of the specified object from the specified source object.
	/// </summary>
	void ReadContent(TSerializer s, TSource source, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
