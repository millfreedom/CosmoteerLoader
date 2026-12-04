using Cosmoteer.Data;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Rules for an additional <see cref="T:Cosmoteer.Game.Gui.Build.Stats.StatBarRules" /> value, shown on the tooltip and optionally as a marker in the style of <see cref="F:Cosmoteer.Game.Gui.Build.Stats.StatBarRules.RecommendedStat" />.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StatBarMarkerRules
{
	/// <summary>
	/// The localization string key providing the marker format in tooltips.
	/// </summary>
	[Serialize]
	public string TooltipKey;

	/// <summary>
	/// The stat that the value is derived from.
	/// </summary>
	[Serialize]
	public ID<PartStatRules> Stat;

	/// <summary>
	/// The color to use for the marker and
	/// </summary>
	[Serialize]
	public Color StatColor;

	/// <summary>
	/// Whether to hide the marker
	/// </summary>
	[Serialize(Optional = true)]
	public bool ShowOnTooltipOnly;
}
