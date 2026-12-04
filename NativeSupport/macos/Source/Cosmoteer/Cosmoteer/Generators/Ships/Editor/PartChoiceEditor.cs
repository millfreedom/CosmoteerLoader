using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;

namespace Cosmoteer.Generators.Ships.Editor;

/// <summary>
/// Allows a single part type to be selected from among all possible part types.
/// </summary>
[DefaultEditor]
internal class PartChoiceEditor : EditorBase<ID<PartRules>>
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
	protected override ID<PartRules> OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, ID<PartRules> curValue, string curPath, EditorFlags flags)
	{
		ShipRules shipRules = DataStack.Get<ShipRules>();
		shipRules.PartsByID.TryGetValue(curValue, out PartRules partRules);
		List<string> options = new List<string>(shipRules.Parts.Select((PartRules p) => p.NameKey.Text));
		int selectedIndex = Array.IndexOf(shipRules.Parts, partRules);
		gui.DropList(options, ref selectedIndex, EditorHelpers.ReadOnly(flags));
		if (selectedIndex < 0)
		{
			return shipRules.Parts[0].ID;
		}
		return shipRules.Parts[selectedIndex].ID;
	}
}
