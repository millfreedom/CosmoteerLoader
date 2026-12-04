using System;
using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// Exposes methods that enable an object to deserialize other objects from GenericSerialReaders.
/// </summary>
public interface IGenericDeserializer
{
	/// <summary>
	/// Returns whether this object can deserialize an object of the specified type.
	/// </summary>
	bool CanRead(Type type);

	/// <summary>
	/// Reads an object of the specified type from the specified GenericSerialReader.
	/// </summary>
	object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
