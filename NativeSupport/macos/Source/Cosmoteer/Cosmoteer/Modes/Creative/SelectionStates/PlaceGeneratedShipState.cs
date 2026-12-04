using System;
using Cosmoteer.Game;
using Cosmoteer.Generators.Ships;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// The state active when a place generated ship button is selected.
/// </summary>
internal class PlaceGeneratedShipState : PlaceShipState
{
	private readonly ShipGenerator _generator;

	/// <summary>
	/// Creates a new PlaceGeneratedShipState.
	/// </summary>
	public PlaceGeneratedShipState(GameRoot game, ShipGenerator generator, ITextProvider? shipName = null)
		: base(game, null, shipName)
	{
		if (generator == null)
		{
			throw new ArgumentNullException("generator");
		}
		_generator = generator;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		base.OnSelected();
		Randomize();
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		base.OnDeselected();
		SetShipPrototype(null, disposeOld: true);
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public override void NoInput()
	{
		base.NoInput();
		HandleHotkeys();
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		base.Input();
		HandleHotkeys();
	}

	/// <summary>
	/// Handles any hotkeys.
	/// </summary>
	private void HandleHotkeys()
	{
		if (Inputs.CreativeMode.Randomize.WasPressed)
		{
			Randomize();
		}
	}

	/// <summary>
	/// Randomizes the current ship.
	/// </summary>
	private void Randomize()
	{
		Ship blueprints;
		using (Ship ship = new Ship(_generator.ShipRules, "", 0))
		{
			_generator.GenerateShipInstantly(ship, App.Rand, createPhysical: false);
			blueprints = Ship.CloneFromBlueprints(ship, 0, cloneAesthetics: true, blueprintsOnly: true);
		}
		SetShipPrototype(blueprints, disposeOld: true);
	}

	/// <summary>
	/// Called when the specified ship is placed.
	/// </summary>
	protected override void OnShipPlaced()
	{
		Randomize();
	}
}
