using System;

namespace Halfling.Serialization;

/// <summary>
/// Bitwise-combinable flags that can be used to customize serialization of an object.
/// </summary>
[Flags]
public enum WriteFlags
{
	None = 0,
	/// <summary>
	/// If specified, any registered custom serializer for the object's type will not be used.
	/// </summary>
	SkipCustomSerializer = 1,
	/// <summary>
	/// If specified, any WriteTo method defined on the object will not be used.
	/// </summary>
	SkipSelfSerializer = 2,
	/// <summary>
	/// If specified, reflection will not be used to serialize the object's fields and properties.
	/// </summary>
	SkipReflectionSerializer = 4,
	/// <summary>
	/// If specified, writing a type with a SerialBaseType attribute will not cause it to be written as its actual derived type.
	/// </summary>
	DisablePolymorphism = 8,
	/// <summary>
	/// If specified, the object saver field of the serialized object will not be set.
	/// </summary>
	DontSetObjectSaver = 0x10,
	/// <summary>
	/// If specified, multiple references to the same object will not be handled, causing the object to be deserialized multiple times.
	/// </summary>
	DontTrackMultipleReferences = 0x20
}
