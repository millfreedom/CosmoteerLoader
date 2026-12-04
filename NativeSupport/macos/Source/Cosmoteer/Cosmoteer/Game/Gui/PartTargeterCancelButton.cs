using System;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to cancel a part's target.
/// </summary>
internal class PartTargeterCancelButton : ImageButton
{
	/// <summary>
	/// Gets the GameRoot that owns this PartTargeterCancelButton.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this PartTargeterButton.
	/// </summary>
	public PartTargeterGuiRules Rules { get; }

	/// <summary>
	/// Creates a new PartTargeterCancelButton.
	/// </summary>
	public PartTargeterCancelButton(BaseCommandCard commandCard, PartTargeterGuiRules rules)
		: base(rules.CancelButtonSprite, ShipGui.SHIP_COMMAND_BUTTON)
	{
		if (commandCard == null)
		{
			throw new ArgumentNullException("commandCard");
		}
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Game = commandCard.Game;
		Rules = rules;
		TextProvider = rules.CancelButtonTextKey;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		ToolTips.TextProvider = rules.CancelButtonToolTipKey;
		UserData = rules.SortOrder;
		ClickController.HotkeyMode = ClickMode.OnPress;
		Clicked += OnClicked;
		commandCard.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called when this PartTriggerButton is clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUITargeter uiTargeter = PartUITargeter.GetOnPart(part, Rules.TargeterID);
				if (uiTargeter != null)
				{
					uiTargeters.Add(uiTargeter);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITargeter.GetAllOnShip(ship, Rules.TargeterID, uiTargeters);
			}
		}
		MPClearTargetsInput mpInput = new MPClearTargetsInput();
		foreach (PartUITargeter uiTargeter2 in uiTargeters)
		{
			if (!uiTargeter2.Ship.Commands.IsCommandableByLocalPlayer || !uiTargeter2.IsOperational || (uiTargeter2.Rules.RequiresCommand && !uiTargeter2.Ship.Commands.CanExecuteCommandsFromLocalPlayer))
			{
				continue;
			}
			foreach (ID<PartComponentRules> id in uiTargeter2.Rules.Weapons)
			{
				Weapon w = uiTargeter2.Part.GetComponent<Weapon>(id);
				if (w.ExplicitTargets.DisplayedCount > 0)
				{
					mpInput.Weapons.Add(w);
				}
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Called every frame to update the state of this PartTriggerButton.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		bool hasTargeter = false;
		bool hasOperationalWithTarget = false;
		using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUITargeter uiTargeter = PartUITargeter.GetOnPart(part, Rules.TargeterID);
				if (uiTargeter != null)
				{
					uiTargeters.Add(uiTargeter);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITargeter.GetAllOnShip(ship, Rules.TargeterID, uiTargeters);
			}
		}
		foreach (PartUITargeter uiTargeter2 in uiTargeters)
		{
			if (uiTargeter2.Ship.Commands.IsCommandableByLocalPlayer)
			{
				hasTargeter = true;
				if (uiTargeter2.IsOperational && (!uiTargeter2.Rules.RequiresCommand || uiTargeter2.Ship.Commands.CanExecuteCommandsFromLocalPlayer) && uiTargeter2.Rules.Weapons.Any((ID<PartComponentRules> id) => uiTargeter2.Part.GetComponent<Weapon>(id).ExplicitTargets.DisplayedCount > 0))
				{
					hasOperationalWithTarget = true;
					break;
				}
			}
		}
		if ((hasTargeter & hasOperationalWithTarget) && Inputs.GetPartTargeterCancelHotkey(Rules).WasPressed)
		{
			ClickController.InvokeClicked();
		}
		SelfActive = hasTargeter;
		SelfInputActive = hasOperationalWithTarget;
	}
}
