using System;

namespace Cosmoteer.Input;

/// <summary>
/// Indicates that the attributed property is an enumerable that yields KeyValuePairs of CustomInput objects
/// and KeyString names of those objects.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
internal class DynamicCustomInputsAttribute : Attribute
{
}
