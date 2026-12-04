using System;
using System.Reflection;

namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes methods that enable an object to deserialize other objects.
/// </summary>
/// <typeparam name="TSerializer">The type deriving from BaseSerializer.</typeparam>
/// <typeparam name="TSource">The type from which objects will be deserialized.</typeparam>
public interface IBaseDeserializer<in TSerializer, in TSource>
{
	/// <summary>
	/// Returns whether this object can read an object of the specified type.
	/// </summary>
	bool CanRead(Type type);

	/// <summary>
	/// Reads an object of the specified type from the specified ObjectBits node.
	/// </summary>
	object? Read(TSerializer s, TSource source, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
