using System;
using System.Reflection;

namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes methods that enable an object to serialize other objects.
/// </summary>
/// <typeparam name="TSerializer">The type deriving from BaseSerializer.</typeparam>
/// <typeparam name="TDest">The type to which objects will be serialized.</typeparam>
public interface IBaseSerializer<in TSerializer, in TDest>
{
	/// <summary>
	/// Returns whether this object can serialize an object of the specified type.
	/// </summary>
	bool CanWrite(Type type);

	/// <summary>
	/// Serializes the specified object to the specified destination object.
	/// </summary>
	void Write(TSerializer s, TDest dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
