using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to trigger an action on a part.
/// </summary>
internal class PartTriggerButton : ImageButton
{
	/// <summary>
	/// Gets the GameRoot that owns this PartTriggerButton.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this PartTriggerButton.
	/// </summary>
	public PartTriggerGuiRules Rules { get; }

	/// <summary>
	/// Creates a new PartTriggerButton.
	/// </summary>
	public PartTriggerButton(BaseCommandCard commandCard, PartTriggerGuiRules rules)
		: base(rules.ButtonSprite, ShipGui.SHIP_COMMAND_BUTTON)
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
		TextProvider = rules.ButtonTextKey;
		ToolTips.TextProvider = rules.ButtonToolTipKey;
		UserData = rules.SortOrder;
		ClickController.HotkeyMode = ClickMode.OnPress;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		Clicked += OnClicked;
		commandCard.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called when this PartTriggerButton is clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		using TempList<PartUITrigger> uiTriggers = TempList<PartUITrigger>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUITrigger uiTrigger = PartUITrigger.GetOnPart(part, Rules.TriggerID);
				if (uiTrigger != null)
				{
					uiTriggers.Add(uiTrigger);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITrigger.GetAllOnShip(ship, Rules.TriggerID, uiTriggers);
			}
		}
		if (uiTriggers.Count <= 0)
		{
			return;
		}
		if (Rules.OnlyOne)
		{
			App.Rand.RandomizeOrder(uiTriggers);
		}
		MPUITriggersInput mpInput = new MPUITriggersInput();
		foreach (PartUITrigger uiTrigger2 in uiTriggers)
		{
			if ((!uiTrigger2.Rules.RequiresCommand || uiTrigger2.Ship.Commands.CanExecuteCommandsFromLocalPlayer) && uiTrigger2.IsOperational)
			{
				mpInput.Triggers.Add(uiTrigger2);
				if (Rules.OnlyOne)
				{
					break;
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
		bool hasTrigger = false;
		bool hasOperational = false;
		using TempList<PartUITrigger> uiTriggers = TempList<PartUITrigger>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUITrigger uiTrigger = PartUITrigger.GetOnPart(part, Rules.TriggerID);
				if (uiTrigger != null)
				{
					uiTriggers.Add(uiTrigger);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITrigger.GetAllOnShip(ship, Rules.TriggerID, uiTriggers);
			}
		}
		foreach (PartUITrigger uiTrigger2 in uiTriggers)
		{
			if (uiTrigger2.Ship.Commands.IsCommandableByLocalPlayer)
			{
				hasTrigger = true;
				if (uiTrigger2.IsOperational && (!uiTrigger2.Rules.RequiresCommand || uiTrigger2.Ship.Commands.CanExecuteCommandsFromLocalPlayer))
				{
					hasOperational = true;
					break;
				}
			}
		}
		if ((hasTrigger & hasOperational) && Inputs.GetPartTriggerHotkey(Rules).WasPressed)
		{
			ClickController.InvokeClicked();
		}
		SelfActive = hasTrigger;
		SelfInputActive = hasOperational;
	}
}
