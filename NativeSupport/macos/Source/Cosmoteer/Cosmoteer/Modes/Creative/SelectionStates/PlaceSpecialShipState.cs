using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when the player is placing a ship with special components.
/// </summary>
internal class PlaceSpecialShipState : PlaceSavedShipState
{
	private readonly Action<List<SpecialShipComponent>> _specialComponentFactory;

	/// <summary>
	/// Creates a new PlaceLandmarkState.
	/// </summary>
	public PlaceSpecialShipState(GameRoot game, ShipFile shipFile, ITextProvider? shipName, Action<List<SpecialShipComponent>> specialComponentFactory)
		: base(game, shipFile, shipName)
	{
		if (specialComponentFactory == null)
		{
			throw new ArgumentNullException("specialComponentFactory");
		}
		_specialComponentFactory = specialComponentFactory;
	}

	/// <summary>
	/// Creates any special components that should be added to the ship and adds them to the specified list.
	/// </summary>
	protected override void CreateSpecialComponents(List<SpecialShipComponent> specialComponents)
	{
		_specialComponentFactory(specialComponents);
	}
}
