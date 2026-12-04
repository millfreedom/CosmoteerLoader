using System.Collections.ObjectModel;
using System.Reflection;
using Cosmoteer.Data;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Allows an effect bucket ID to be selected from the list of available effect buckets.
/// </summary>
[DefaultEditor]
internal class MediaEffectBucketIDEditor : EditorBase<ID<MediaEffectBucketsRules>>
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
	protected override ID<MediaEffectBucketsRules> OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, ID<MediaEffectBucketsRules> curValue, string curPath, EditorFlags flags)
	{
		ReadOnlyCollection<string> options = GameApp.Rules.EffectBuckets.BucketNamesInOrder;
		int selectedIndex = options.IndexOf(curValue.ToString());
		gui.DropList(options, ref selectedIndex, EditorHelpers.ReadOnly(flags));
		if (selectedIndex < 0)
		{
			return curValue;
		}
		return GameApp.Rules.EffectBuckets.BucketsInOrder[selectedIndex];
	}
}
