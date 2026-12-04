using Cosmoteer.Data;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Build.Stats;

internal struct ToggledShipStatWidgetRules
{
	[Serialize(Alias = "")]
	public IShipStatWidgetRules Rules;

	[Serialize(Optional = true)]
	public ID<StatToggleButtonRules>? ToggleButtonID;
}
