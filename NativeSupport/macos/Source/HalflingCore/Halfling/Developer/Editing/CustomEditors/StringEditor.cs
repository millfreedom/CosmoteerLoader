using System;
using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows a string value to be edited.
/// </summary>
[DefaultEditor]
public class StringEditor : EditorBase<string>
{
	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	protected override EditorFormFactor GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curValue, string curPath, EditorFlags flags)
	{
		EditableAttribute ea = EditorHelpers.GetAttribute<EditableAttribute>(member) ?? EditableAttribute.Default;
		if (!ea.MultiLine)
		{
			return EditorFormFactor.Inline;
		}
		return EditorFormFactor.Below;
	}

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
	protected override string OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curValue, string curPath, EditorFlags flags)
	{
		if (curValue == null)
		{
			throw new ArgumentNullException("curValue");
		}
		EditableAttribute ea = EditorHelpers.GetAttribute<EditableAttribute>(member) ?? EditableAttribute.Default;
		if (ea.MultiLine)
		{
			return gui.TextEditField(TextEditField.Style.MultiLine, curValue, EditorHelpers.ReadOnly(flags), QuickWidgetModifiers.AutoHeight, QuickWidgetModifiers.HorizontalScrollBar(ScrollBarShowMode.WhenNeeded), QuickWidgetModifiers.VerticalScrollBar(ScrollBarShowMode.Never));
		}
		return gui.TextEditField(TextEditField.Style.SingleLine, curValue, EditorHelpers.ReadOnly(flags));
	}
}
