using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Stores rules for a single editor group.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class EditorGroupRules
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public KeyString? IconTextKey;

	[Serialize(Optional = true)]
	public int SortOrder = int.MaxValue;

	public static ID<EditorGroupRules> GetFavoritesID(int group)
	{
		return new ID<EditorGroupRules>($"__favorites{group}");
	}
}
