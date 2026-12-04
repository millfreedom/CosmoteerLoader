using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// When applied to a method of an automatically edited type, a button that invokes the method will be created.
/// The method must have either 0 arguments. The return value, if any, will be discarded.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class InvokableAttribute : Attribute
{
	/// <summary>
	/// Gets the user-friendly name to display in the editor gui.
	/// </summary>
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the tool tip, if any, to be displayed when the user hovers over the button..
	/// </summary>
	public string? ToolTip { get; set; }
}
