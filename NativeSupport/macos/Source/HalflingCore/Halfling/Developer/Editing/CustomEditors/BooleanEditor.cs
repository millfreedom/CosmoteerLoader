using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows a boolean value to be edited.
/// </summary>
[DefaultEditor]
public class BooleanEditor : EditorBase<bool>
{
	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	protected override bool OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, bool curValue, string curPath, EditorFlags flags)
	{
		return gui.ToggleButton(ToggleButton.Style.Check, curValue.ToString(), curValue, EditorHelpers.ReadOnly(flags));
	}
}
