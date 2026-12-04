using System.Reflection;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Developer.Editing.CustomEditors;
using Halfling.Gui.Quick;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Ships.Editor;

/// <summary>
/// Allows a single part type to be selected from among all possible part types.
/// </summary>
[DefaultEditor]
internal class PartChoiceArrayEditor : EditorBase<PartRules?[]>
{
	private static readonly ArrayEditor _arrayEditor = new ArrayEditor();

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curValue">The current value of the object being edited.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	protected override EditorFormFactor GetEditorFormFactor(EditorFactory ef, MemberInfo? member, PartRules?[] curValue, string curPath, EditorFlags flags)
	{
		return _arrayEditor.GetEditorFormFactor(ef, typeof(PartRules[]), member, curValue, curPath, flags);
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
	protected override PartRules?[] OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, PartRules?[] curValue, string curPath, EditorFlags flags)
	{
		curValue = (PartRules[])_arrayEditor.OnEditorGui(gui, ef, typeof(PartRules[]), member, curValue, curPath, flags);
		for (int i = 0; i < curValue.Length; i++)
		{
			if (curValue[i] == null)
			{
				ShipRules shipRules = SerialState.CurrentOperation.GetCustomObject<ShipGenerator>().ShipRules;
				curValue[i] = shipRules.Parts[0];
			}
		}
		return curValue;
	}
}
