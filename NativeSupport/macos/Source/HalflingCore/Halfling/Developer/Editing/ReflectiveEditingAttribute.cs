using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// Controls how editor GUIs for objects are created using reflection.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class ReflectiveEditingAttribute : Attribute
{
	/// <summary>
	/// Gets or sets whether only the object's fields and properties marked with an EditableAttribute will be shown in the editing GUI.
	/// </summary>
	public bool Explicit { get; set; }

	/// <summary>
	/// Gets or sets whether the editable fields and properties of the object will be sorted alphabetically.
	/// </summary>
	public bool SortAlphabetically { get; set; }
}
