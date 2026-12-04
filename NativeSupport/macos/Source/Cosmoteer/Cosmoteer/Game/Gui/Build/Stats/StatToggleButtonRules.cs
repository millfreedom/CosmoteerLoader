using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

internal class StatToggleButtonRules
{
	[Serialize]
	public string TooltipKey;

	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public bool EnabledByDefault = true;

	[Serialize(Optional = true)]
	public int SortPriority;
}
