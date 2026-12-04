using System;
using Cosmoteer.Simulation;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The base class for ship and part command cards.
/// </summary>
internal abstract class BaseCommandCard : LayoutBox
{
	/// <summary>
	/// Gets the GameRoot that owns this PartsCard.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this ShipGui.
	/// </summary>
	public GameGuiRules Rules => Game.Rules.GameGui;

	/// <summary>
	/// Initializes a new BaseCommandCard.
	/// </summary>
	protected BaseCommandCard(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
	}

	/// <summary>
	/// Creates the command buttons for parts.
	/// </summary>
	protected void CreatePartCommandButtons(GameGui gameGui, LayoutBox commandsBox, bool requireShowWithShipCommands)
	{
		PartTriggerGuiRules[] partTriggers = Rules.PartTriggers;
		foreach (PartTriggerGuiRules trigger in partTriggers)
		{
			if (!requireShowWithShipCommands || trigger.ShowWithShipCommands)
			{
				commandsBox.AddChild(new PartTriggerButton(this, trigger));
			}
		}
		PartTargeterGuiRules[] partTargeters = Rules.PartTargeters;
		foreach (PartTargeterGuiRules targeter in partTargeters)
		{
			if (!requireShowWithShipCommands || targeter.ShowWithShipCommands)
			{
				PartTargeterButton btn = new PartTargeterButton(this, targeter);
				btn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
				commandsBox.AddChild(btn);
				gameGui.SelectionStates.Add(btn, btn.SelectionState);
				if (targeter.HasCancelButton)
				{
					commandsBox.AddChild(new PartTargeterCancelButton(this, targeter));
				}
			}
		}
		PartToggleGuiRules[] partToggles = Rules.PartToggles;
		foreach (PartToggleGuiRules toggle in partToggles)
		{
			if (!requireShowWithShipCommands || toggle.ShowWithShipCommands)
			{
				commandsBox.AddChild(BasePartToggleButton.Create(this, gameGui, toggle));
			}
		}
		PartColorGuiRules[] partColors = Rules.PartColors;
		foreach (PartColorGuiRules color in partColors)
		{
			if (!requireShowWithShipCommands || color.ShowWithShipCommands)
			{
				commandsBox.AddChild(new PartColorPickerButton(this, gameGui, color));
			}
		}
	}
}
