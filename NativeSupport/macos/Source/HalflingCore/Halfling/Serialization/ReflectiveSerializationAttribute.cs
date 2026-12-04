using System;

namespace Halfling.Serialization;

/// <summary>
/// Controls how the content of objects are serialized and deserialized. If a type doesn't have a SerializeContent attribute,
/// then it may still be serialized and deserialized using reflection, in which case all public fields and properties
/// will be serialized, in addition to any non-public fields and properties with the Serial attribute.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class ReflectiveSerializationAttribute : Attribute
{
	/// <summary>
	/// Gets or sets whether or not only those fields and properties marked with a Serialize attribute will be serialized and deserialized.
	/// If false, then all public fields and properties will be serialized, in addition to any non-public fields and properties with the Serial attribute.
	/// The default is false.
	/// </summary>
	public bool Explicit { get; set; }

	/// <summary>
	/// Gets or sets whether the default constructor will be invoked to create the object when only content-deserialization is available.
	/// If false, then no constructor will be invoked and the type will be completely uninitialized before its contents are deserialized.
	/// The default is true.
	/// </summary>
	public bool InvokeDefaultConstructor { get; set; } = true;

	/// <summary>
	/// Gets or sets whether interface members should be serialized and deserialized.
	/// If null, then parent interface members will only be serialized if the root type is also an interface.
	/// </summary>
	public bool? IncludeInterfaces { get; set; }
}
