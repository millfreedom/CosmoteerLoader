using System;
using System.Reflection;

namespace Halfling.Serialization.Generic;

/// <summary>
/// Exposes methods that enable an object to deserialize the content of other objects from GenericSerialReaders
/// </summary>
public interface IGenericContentDeserializer
{
	/// <summary>
	/// Returns whether this object can read the content of an object of the specified type.
	/// </summary>
	bool CanReadContent(Type type);

	/// <summary>
	/// Reads the content of the specified object from the specified GenericSerialReader.
	/// </summary>
	void ReadContent(GenericSerialReader reader, object obj, Type type, ProgressTracker? progressTracker, MemberInfo? member);
}
