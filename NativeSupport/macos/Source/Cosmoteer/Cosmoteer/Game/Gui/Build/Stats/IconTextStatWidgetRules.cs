using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Game.Gui.Build.Stats.IconTextStatWidget" /> widgets.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Game.Gui.Build.Stats.IconTextStatWidget" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "IconText")]
internal class IconTextStatWidgetRules : IShipStatWidgetRules
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;

	[Serialize]
	public ID<PartStatRules> Stat;

	[Serialize(Optional = true)]
	public string? NumberFormat;

	[Serialize(Optional = true)]
	public string? CustomValueTextKey;

	[Serialize(Optional = true)]
	public string? CustomTooltipTextKey;

	[Serialize(Optional = true)]
	public Label? CustomValueLabel;

	[Serialize(Optional = true)]
	public float MinWidth;

	[Serialize(Optional = true)]
	public float MinHeight;

	/// <summary>
	/// The mode to use when collecting stat values. See <see cref="T:Cosmoteer.Game.Gui.Build.Stats.StatCollectionMode" /> values for semantics.
	/// </summary>
	[Serialize(Optional = true)]
	public StatCollectionMode StatMode;

	public IShipStatWidget CreateGui(object? defaultRulesProvider, IToggle? requiredToggle)
	{
		return new IconTextStatWidget(this, defaultRulesProvider as ICommonStatGuiDefaults, requiredToggle);
	}
}
