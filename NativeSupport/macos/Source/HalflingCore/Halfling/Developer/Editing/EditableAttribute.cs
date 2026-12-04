using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// Specifies how the attributed field or property may be edited.
/// When the enclosing type is marked with the ExplicitEditable attribute,
/// only those fields and properties marked with the EditableAttribute can be edited.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class EditableAttribute : Attribute
{
	public static readonly EditableAttribute Default = new EditableAttribute();

	/// <summary>
	/// Gets or sets the user-friendly name to display in the editor gui.
	/// </summary>
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets whether the attributed field or property is treated as read-only even if it would otherwise be writable.
	/// </summary>
	public bool ForceReadOnly { get; set; }

	/// <summary>
	/// If the attributed member is a field, it will be writable even if declared as "readonly".
	/// If the attributed member is a property, it will be writable even it its setter is non-public.
	/// A property with no setter can never be writable.
	/// </summary>
	public bool ForceWritable { get; set; }

	/// <summary>
	/// If the attributed member is a string, determines whether it accepts multi-line input.
	/// </summary>
	public bool MultiLine { get; set; } = true;

	/// <summary>
	/// If the attributed member is a string, determines the maximum number of characters in the string.
	/// A value of -1 indicates that there is no maximum.
	/// </summary>
	public int MaxLength { get; set; } = int.MaxValue;

	/// <summary>
	/// Gets or sets whether the field or property may be set to null.
	/// </summary>
	public bool Nullable { get; set; }

	/// <summary>
	/// Gets or sets whether the elements inside the array or collection may be individually set to null.
	/// </summary>
	public bool ElementsNullable { get; set; }

	/// <summary>
	/// Gets or sets whether the field or property should be edited as its actual instance type instead of the declared type.
	/// </summary>
	public bool Polymorphic { get; set; }

	/// <summary>
	/// Gets or sets whether the elements inside the array or collection may be edited as their individual instance types instead of the declared element type.
	/// </summary>
	public bool ElementsPolymorphic { get; set; }

	/// <summary>
	/// Gets or sets the tool tip, if any, to be displayed when the user hovers over the field or property.
	/// </summary>
	public string? ToolTip { get; set; }
}
