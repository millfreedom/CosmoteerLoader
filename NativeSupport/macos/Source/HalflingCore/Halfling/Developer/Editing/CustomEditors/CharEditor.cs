using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows a char value to be edited.
/// </summary>
[DefaultEditor]
public class CharEditor : EditorBase<char>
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
	protected override char OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, char curValue, string curPath, EditorFlags flags)
	{
		QuickVar<bool> isAscii = gui.GetVariable<bool>(curPath + ".isAscii");
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasAscii = isAscii;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "C-Style", !wasAscii) & wasAscii)
				{
					isAscii.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Ascii", wasAscii) && !wasAscii)
				{
					isAscii.Value = true;
				}
			}
		}
		if ((bool)isAscii)
		{
			return (char)gui.UInt32EditField(curValue, EditorHelpers.ReadOnly(flags), contextMenu, EditorHelpers.ContextMenuTooltip);
		}
		string cStyle = StringTools.FormatString(new string(curValue, 1), forceFormat: true, includeQuotes: false);
		gui.TextEditField(TextEditField.Style.SingleLine, ref cStyle, EditorHelpers.ReadOnly(flags), contextMenu, EditorHelpers.ContextMenuTooltip);
		string charStr = StringTools.DeformatString("\"" + cStyle + "\"");
		if (charStr.Length > 0)
		{
			return charStr[0];
		}
		return curValue;
	}
}
