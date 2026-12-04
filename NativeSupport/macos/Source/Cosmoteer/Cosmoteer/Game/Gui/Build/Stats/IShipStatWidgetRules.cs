using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal interface IShipStatWidgetRules
{
	IShipStatWidget CreateGui(object? defaultRulesProvider, IToggle? requiredToggle);
}
