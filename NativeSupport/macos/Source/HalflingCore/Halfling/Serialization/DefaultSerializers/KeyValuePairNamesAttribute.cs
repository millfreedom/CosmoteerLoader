using System;

namespace Halfling.Serialization.DefaultSerializers;

/// <summary>
/// Allows the names of a KeyValuePair's Key and Value properties to be customized for the purposes of serialization and deserialization.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class KeyValuePairNamesAttribute : Attribute
{
	/// <summary>
	/// Gets the name to use for the KeyValuePair's Key property.
	/// </summary>
	public string Key { get; set; } = "Key";

	/// <summary>
	/// Gets the name to use for the KeyValuePair's Value property.
	/// </summary>
	public string Value { get; set; } = "Value";
}
