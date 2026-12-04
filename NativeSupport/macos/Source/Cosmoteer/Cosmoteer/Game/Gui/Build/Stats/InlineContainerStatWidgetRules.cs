using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Game.Gui.Build.Stats.InlineContainerStatWidget" /> widgets.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Game.Gui.Build.Stats.InlineContainerStatWidget" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "InlineContainer")]
internal class InlineContainerStatWidgetRules : IShipStatWidgetRules
{
	[Serialize(Optional = true)]
	public float Padding = 10f;

	[Serialize]
	public IShipStatWidgetRules[] StatWidgets;

	public IShipStatWidget CreateGui(object? defaultRulesProvider, IToggle? requiredToggle)
	{
		return new InlineContainerStatWidget(this, defaultRulesProvider, requiredToggle);
	}
}
