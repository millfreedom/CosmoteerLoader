using Cosmoteer.Ships.Blueprints;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Build.Stats;

internal interface IShipStatWidget
{
	Widget StatWidget { get; }

	/// <summary>
	/// Updates the displayed stats.
	/// </summary>
	/// <param name="autoHide">Whether the widget should hide itself when not relevant.</param>
	/// <returns>Whether the widget's updated stats are relevant (eg. &gt;0).</returns>
	bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide);
}
