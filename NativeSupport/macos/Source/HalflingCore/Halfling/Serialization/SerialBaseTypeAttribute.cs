using System;

namespace Halfling.Serialization;

/// <summary>
/// Informs the serializer that, when reading or writing the attributed type, additional information
/// should be written about which derived type is actually being serialized or deserialized.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface)]
public class SerialBaseTypeAttribute : Attribute
{
	/// <summary>
	/// If true, derived types must be tagged with the SerialDerivedType attribute in order to be serialized or deserialized.
	/// </summary>
	public bool Explicit { get; set; }

	/// <summary>
	/// The name of the field to which type information will be read and written.
	/// The default is "Type".
	/// </summary>
	public string TypeFieldName { get; set; } = "Type";

	/// <summary>
	/// The name of the field to which the value of the actual derived type will be read and written.
	/// The default is "Value".
	/// </summary>
	public string ValueFieldName { get; set; } = "Value";
}
