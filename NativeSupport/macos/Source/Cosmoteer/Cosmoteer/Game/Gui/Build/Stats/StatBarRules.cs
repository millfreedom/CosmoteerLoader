using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Stores rules for a min/recommended stat bar.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "StatBar")]
internal class StatBarRules : IShipStatWidgetRules
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public string? NumberFormat;

	[Serialize(Optional = true)]
	public string? CustomValueTextKey;

	[Serialize(Optional = true)]
	public string? CustomTooltipTextKey;

	[Serialize(Optional = true)]
	public Label? CustomValueLabel;

	[Serialize(Optional = true)]
	public ID<PartStatRules>? RecommendedStat;

	/// <summary>
	/// Additional values to display in the bar tooltip, and optionally as a <see cref="F:Cosmoteer.Game.Gui.Build.Stats.StatBarRules.RecommendedStat" /> style marker.
	/// </summary>
	[Serialize(Optional = true)]
	public StatBarMarkerRules[]? AdditionalStatMarkers;

	[Serialize(Optional = true)]
	public ID<PartStatRules>? ProvidedStat;

	[Serialize(Optional = true)]
	public bool AddCrewToProvidedStat;

	[Serialize(Optional = true)]
	public bool RoundUp;

	[Serialize(Optional = true)]
	public float IdealExtraSpaceFactor = 1.2f;

	[Serialize(Optional = true)]
	public float BlocksPerValue = 1f;

	[Serialize(Optional = true)]
	public ISprite? SegmentSprite;

	[Serialize(Optional = true)]
	public Range<Color>? ColorLerp;

	public IShipStatWidget CreateGui(object? defaultRulesProvider, IToggle? requiredToggle)
	{
		return new ShipStatBar(this, defaultRulesProvider as IStatBarDefaults, requiredToggle);
	}
}
