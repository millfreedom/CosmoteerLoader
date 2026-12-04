using System;

namespace Halfling.Serialization;

/// <summary>
/// Bitwise-combinable flags that can be used to customize deserialization of an object.
/// </summary>
[Flags]
public enum ReadFlags
{
	None = 0,
	/// <summary>
	/// If specified, any registered custom deserializer for the object's type will not be used.
	/// </summary>
	SkipCustomDeserializer = 1,
	/// <summary>
	/// If specified, any deserialization constructor defined on the object will not be used.
	/// </summary>
	SkipConstructorDeserializer = 2,
	/// <summary>
	/// If specified, any registered custom content deserializer for the object's tyhpe will not be used.
	/// </summary>
	SkipCustomContentDeserializer = 4,
	/// <summary>
	/// If specified, any ReadContentFrom method on the object will not be used.
	/// </summary>
	SkipSelfContentDeserializer = 8,
	/// <summary>
	/// If specified, reflection will not be used to deserialize the object's fields and properties.
	/// </summary>
	SkipReflectionDeserializer = 0x10,
	/// <summary>
	/// If specified, an exception will still be thrown when data isn't found even for optional fields and properties.
	/// </summary>
	ForceNoOption = 0x20,
	/// <summary>
	/// If specified, reading a type with a SerialBaseType attribute will not cause it to be read as a one of its derived types.
	/// </summary>
	DisablePolymorphism = 0x40,
	/// <summary>
	/// If specified, the object saver field of the deserialized object will not be set.
	/// </summary>
	DontSetObjectSaver = 0x80,
	/// <summary>
	/// If specified, multiple references to the same object will not be recorded, causing the object to be serialized multiple times.
	/// </summary>
	DontTrackMultipleReferences = 0x100
}
