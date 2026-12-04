using System;
using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// Exposes methods than enable an object to serialize other objects to a GenericSerialWriters.
/// </summary>
public interface IGenericSerializer
{
	/// <summary>
	/// Returns whether this object can serialize an object of the specified type.
	/// </summary>
	bool CanWrite(Type type);

	/// <summary>
	/// Writes the specified object to the specified GenericSerialWriter.
	/// </summary>
	void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
