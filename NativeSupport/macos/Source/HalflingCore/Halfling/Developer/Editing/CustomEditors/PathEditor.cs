using System.Reflection;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.IO;

namespace Halfling.Developer.Editing.CustomEditors;

/// <summary>
/// Allows a Path object to be edited.
/// </summary>
[DefaultEditor]
public class PathEditor : EditorBase<FilePath>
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
	protected override FilePath? OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, FilePath? curValue, string curPath, EditorFlags flags)
	{
		FilePath filePath = curValue;
		string newPathStr = gui.TextEditField(TextEditField.Style.SingleLine, ((object)filePath != null) ? ((string?)filePath) : "", EditorHelpers.ReadOnly(flags));
		try
		{
			return string.IsNullOrEmpty(newPathStr) ? null : ((FilePath?)newPathStr);
		}
		catch
		{
			return curValue;
		}
	}
}
