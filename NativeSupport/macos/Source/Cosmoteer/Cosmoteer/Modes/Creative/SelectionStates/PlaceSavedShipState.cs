using System;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when a saved ship has been selected for placement.
/// </summary>
internal class PlaceSavedShipState : PlaceShipState
{
	private Task<Ship>? _loadShipTask;

	/// <summary>
	/// Gets the ShipFile that this state will place.
	/// </summary>
	public ShipFile ShipFile { get; }

	/// <summary>
	/// Creates a new PlaceSavedShipState for the specified ShipFile.
	/// </summary>
	public PlaceSavedShipState(GameRoot game, ShipFile shipFile, ITextProvider? shipName = null)
		: base(game, null, shipName)
	{
		if (shipFile == null)
		{
			throw new ArgumentNullException("shipFile");
		}
		ShipFile = shipFile;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override async void OnSelected()
	{
		Task<Ship> task;
		Ship ship;
		try
		{
			task = (_loadShipTask = ShipFile.LoadShipBlueprintsAsync());
			ship = await task;
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(ex.Message);
			return;
		}
		if (_loadShipTask == task)
		{
			SetShipPrototype(ship, disposeOld: true);
			_loadShipTask = null;
		}
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		base.OnDeselected();
		_loadShipTask = null;
		SetShipPrototype(null, disposeOld: true);
	}
}
