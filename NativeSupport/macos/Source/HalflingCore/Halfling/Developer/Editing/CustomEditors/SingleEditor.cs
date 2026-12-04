using System.Reflection;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows a Single value to be edited.
/// </summary>
[DefaultEditor]
public class SingleEditor : RangedEditorBase<float>
{
	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for a value of the specified type.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorCreator making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new value as edited by the user.</returns>
	protected override float OnUnrangedEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, float curValue, string curPath, EditorFlags flags)
	{
		return gui.SingleEditField(curValue, EditorHelpers.ReadOnly(flags));
	}
}
