using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The base class for part toggle buttons.
/// </summary>
internal abstract class BasePartToggleButton : ImageButton
{
	/// <summary>
	/// Gets the GameRoot that owns this part toggle button.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this part toggle button.
	/// </summary>
	public PartToggleGuiRules Rules { get; }

	/// <summary>
	/// Gets or sets the mode displayed on this PartCycledToggleButton.
	/// </summary>
	public int Mode
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				PartToggleChoice choice = Rules.Choices.First((PartToggleChoice c) => c.ModeNum == value);
				ImageSprite.CopySpriteFrom(choice.ButtonSprite);
				TextProvider = choice.ButtonTextKey;
				if (TextProvider == null)
				{
					Text = "";
				}
				ToolTips.TextProvider = choice.ButtonToolTipKey;
				if (ToolTips.TextProvider == null)
				{
					Text = "";
				}
				OnModeChanged();
			}
		}
	} = int.MinValue;

	/// <summary>
	/// Creates a new BasePartToggleButton.
	/// </summary>
	protected BasePartToggleButton(BaseCommandCard commandCard, PartToggleGuiRules rules, ImageButton copySettingsFrom)
		: base(copySettingsFrom)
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
		UserData = rules.SortOrder;
		ClickController.HotkeyMode = ClickMode.OnPress;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		ToolTips.InputDisabledTextProvider = rules.NoChoicesToolTipKey;
		Mode = rules.Choices[0].ModeNum;
		commandCard.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Creates a new part toggle button.
	/// </summary>
	public static BasePartToggleButton Create(BaseCommandCard commandCard, GameGui gameGui, PartToggleGuiRules rules)
	{
		switch (rules.Style)
		{
		case PartToggleGuiStyle.CycledButton:
			return new PartCycledToggleButton(commandCard, rules);
		case PartToggleGuiStyle.Switch:
		case PartToggleGuiStyle.OffAlertSwitch:
		case PartToggleGuiStyle.OnAlertSwitch:
			return new PartSwitchedToggleButton(commandCard, rules);
		case PartToggleGuiStyle.Popout:
			return new PartPopoutToggleButton(commandCard, gameGui, rules);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called ever frame to update the state of this PartCycledToggleButton.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		bool hasToggle = false;
		bool hasOperational = false;
		bool hasChoices = false;
		using TempList<PartUIToggle> uiToggles = TempList<PartUIToggle>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUIToggle uiToggle = PartUIToggle.GetOnPart(part, Rules.ToggleID);
				if (uiToggle != null)
				{
					uiToggles.Add(uiToggle);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUIToggle.GetAllOnShip(ship, Rules.ToggleID, uiToggles);
			}
		}
		if (uiToggles.Count > 0)
		{
			using TempHashSet<int> activeModes = TempHashSet<int>.Alloc();
			using TempHashSet<int> inactiveModes = TempHashSet<int>.Alloc();
			using TempHashSet<int> availableModes = TempHashSet<int>.Alloc();
			using TempHashSet<int> availableOrActiveModes = TempHashSet<int>.Alloc();
			foreach (PartUIToggle uiToggle2 in uiToggles)
			{
				if (!uiToggle2.Ship.Commands.IsCommandableByLocalPlayer || !uiToggle2.IsVisible)
				{
					continue;
				}
				hasToggle = true;
				if (uiToggle2.IsOperational && (!uiToggle2.Rules.RequiresCommand || uiToggle2.Ship.Commands.CanExecuteCommandsFromLocalPlayer))
				{
					hasOperational = true;
					activeModes.Add(uiToggle2.Mode);
					availableOrActiveModes.Add(uiToggle2.Mode);
				}
				else
				{
					inactiveModes.Add(uiToggle2.Mode);
				}
				if (uiToggle2.Rules.AvailableChoices != null)
				{
					for (int i = 0; i < uiToggle2.Rules.AvailableChoices.Count; i++)
					{
						int choice = uiToggle2.Rules.AvailableChoices[i];
						if (!Game.Mode.IsToggleChoiceLocked(uiToggle2.Part.Rules, Rules.ToggleID, choice, uiToggle2.Ship))
						{
							availableModes.Add(choice);
							availableOrActiveModes.Add(choice);
						}
					}
					continue;
				}
				for (int j = 0; j < Rules.Choices.Length; j++)
				{
					int choice2 = Rules.Choices[j].ModeNum;
					if (!Game.Mode.IsToggleChoiceLocked(uiToggle2.Part.Rules, Rules.ToggleID, choice2, uiToggle2.Ship))
					{
						availableModes.Add(choice2);
						availableOrActiveModes.Add(choice2);
					}
				}
			}
			if (activeModes.Count == 0)
			{
				foreach (int m in inactiveModes)
				{
					activeModes.Add(m);
				}
			}
			if (hasToggle)
			{
				switch (Rules.MultipleModesDisplayOrder)
				{
				case PartToggleDisplayOrder.First:
				{
					for (int k = 0; k < Rules.Choices.Length; k++)
					{
						int m3 = Rules.Choices[k].ModeNum;
						if (activeModes.Contains(m3))
						{
							Mode = m3;
							break;
						}
					}
					break;
				}
				case PartToggleDisplayOrder.Last:
				{
					for (int i2 = Rules.Choices.Length - 1; i2 >= 0; i2--)
					{
						int m2 = Rules.Choices[i2].ModeNum;
						if (activeModes.Contains(m2))
						{
							Mode = m2;
							break;
						}
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				}
				if (hasOperational)
				{
					using TempHashSet<int> modeHotkeysPressed = TempHashSet<int>.Alloc();
					for (int l = 0; l < Rules.Choices.Length; l++)
					{
						PartToggleChoice choice3 = Rules.Choices[l];
						if (choice3.CreateHotkey && Inputs.GetPartToggleHotkey(choice3).WasPressed && availableModes.Contains(choice3.ModeNum))
						{
							modeHotkeysPressed.Add(choice3.ModeNum);
						}
					}
					if (modeHotkeysPressed.Count > 0 && !CycleMode(modeHotkeysPressed))
					{
						if (Rules.Choices.First((PartToggleChoice c) => c.ModeNum == Mode).AllowHotkeyRevert)
						{
							RevertMode(Mode);
						}
						else
						{
							SetMode(Mode);
						}
					}
				}
				hasChoices = availableOrActiveModes.Count > 1;
				if (!hasChoices)
				{
					ToolTips.InputDisabledTextProvider = Rules.NoChoicesToolTipKey;
					ToolTips.InputDisabledText = Rules.NoChoicesToolTipKey?.Text;
				}
				else if (!hasOperational)
				{
					ToolTips.InputDisabledTextProvider = Rules.NonOperationalToolTipKey;
					ToolTips.InputDisabledText = Rules.NonOperationalToolTipKey?.Text;
				}
			}
			else
			{
				Mode = Rules.Choices[0].ModeNum;
			}
			UpdateDisplayedToggleValues(activeModes, availableModes);
		}
		SelfActive = hasToggle;
		SelfInputActive = hasOperational & hasChoices;
	}

	/// <summary>
	/// Called to display the values of the currently-selected toggles.
	/// </summary>
	protected virtual void UpdateDisplayedToggleValues(HashSet<int> activeModes, HashSet<int> availableModes)
	{
	}

	/// <summary>
	/// Sets the mode to the next mode in the list of modes.
	/// In multiplayer games, this will not instantly change the mode and will instead queue the change.
	/// </summary>
	protected void CycleMode()
	{
		using TempList<PartUIToggle> uiToggles = TempList<PartUIToggle>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUIToggle uiToggle = PartUIToggle.GetOnPart(part, Rules.ToggleID);
				if (uiToggle != null)
				{
					uiToggles.Add(uiToggle);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUIToggle.GetAllOnShip(ship, Rules.ToggleID, uiToggles);
			}
		}
		using TempHashSet<int> availableModes = TempHashSet<int>.Alloc();
		foreach (PartUIToggle uiToggle2 in uiToggles)
		{
			if (!(uiToggle2.Rules.RequiresCommand ? uiToggle2.Ship.Commands.CanExecuteCommandsFromLocalPlayer : uiToggle2.Ship.Commands.IsCommandableByLocalPlayer))
			{
				continue;
			}
			if (uiToggle2.Rules.AvailableChoices != null)
			{
				for (int i = 0; i < uiToggle2.Rules.AvailableChoices.Count; i++)
				{
					int choice = uiToggle2.Rules.AvailableChoices[i];
					if (!Game.Mode.IsToggleChoiceLocked(uiToggle2.Part.Rules, uiToggle2.Rules.ToggleID, choice, uiToggle2.Ship))
					{
						availableModes.Add(choice);
					}
				}
				continue;
			}
			for (int j = 0; j < Rules.Choices.Length; j++)
			{
				int choice2 = Rules.Choices[j].ModeNum;
				if (!Game.Mode.IsToggleChoiceLocked(uiToggle2.Part.Rules, uiToggle2.Rules.ToggleID, choice2, uiToggle2.Ship))
				{
					availableModes.Add(choice2);
				}
			}
		}
		CycleMode(availableModes);
	}

	/// <summary>
	/// Sets the mode to the next mode in the specified list of modes.
	/// In multiplayer games, this will not instantly change the mode and will instead queue the change.
	/// </summary>
	/// <returns>True if the mode was cycled to a different mode, otherwise false.</returns>
	protected bool CycleMode(ICollection<int> legalModes)
	{
		if (legalModes == null)
		{
			throw new ArgumentNullException("legalModes");
		}
		int index = Rules.Choices.FindIndex((PartToggleChoice c) => c.ModeNum == Mode);
		for (int i = 1; i < Rules.Choices.Length; i++)
		{
			int candidateIndex = (index + i) % Rules.Choices.Length;
			int candidateMode = Rules.Choices[candidateIndex].ModeNum;
			if (legalModes.Contains(candidateMode))
			{
				SetMode(candidateMode);
				TryPlayChoiceSound(Rules.Choices[candidateIndex]);
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Sets the mode of all toggles matching the specified mode to their previous mode.
	/// </summary>
	protected void RevertMode(int modeToRevert)
	{
		using TempList<PartUIToggle> uiToggles = TempList<PartUIToggle>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUIToggle uiToggle = PartUIToggle.GetOnPart(part, Rules.ToggleID);
				if (uiToggle != null)
				{
					uiToggles.Add(uiToggle);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUIToggle.GetAllOnShip(ship, Rules.ToggleID, uiToggles);
			}
		}
		if (uiToggles.Count <= 0)
		{
			return;
		}
		MPSetUITogglesInput mpInput = new MPSetUITogglesInput();
		foreach (PartUIToggle uiToggle2 in uiToggles)
		{
			if (uiToggle2.Mode == modeToRevert && uiToggle2.PrevMode != uiToggle2.Mode && (!uiToggle2.Rules.RequiresCommand || uiToggle2.Ship.Commands.CanExecuteCommandsFromLocalPlayer))
			{
				mpInput.ToggleValues.Add((uiToggle2, uiToggle2.PrevMode));
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Sets the mode of this toggle button.
	/// In multiplayer games, this will not instantly change the mode and will instead queue the change.
	/// </summary>
	protected void SetMode(int mode)
	{
		using TempList<PartUIToggle> uiToggles = TempList<PartUIToggle>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUIToggle uiToggle = PartUIToggle.GetOnPart(part, Rules.ToggleID);
				if (uiToggle != null)
				{
					uiToggles.Add(uiToggle);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUIToggle.GetAllOnShip(ship, Rules.ToggleID, uiToggles);
			}
		}
		if (uiToggles.Count <= 0)
		{
			return;
		}
		MPSetUITogglesInput mpInput = new MPSetUITogglesInput();
		foreach (PartUIToggle uiToggle2 in uiToggles)
		{
			if ((!uiToggle2.Rules.RequiresCommand || uiToggle2.Ship.Commands.CanExecuteCommandsFromLocalPlayer) && (uiToggle2.Rules.AvailableChoices == null || uiToggle2.Rules.AvailableChoices.Contains(mode)) && !Game.Mode.IsToggleChoiceLocked(uiToggle2.Part.Rules, uiToggle2.Rules.ToggleID, mode, uiToggle2.Ship))
			{
				mpInput.ToggleValues.Add((uiToggle2, mode));
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Called when the toggle mode displayed on this button has been changed.
	/// </summary>
	protected virtual void OnModeChanged()
	{
	}

	protected void TryPlayChoiceSound(PartToggleChoice choice)
	{
		if (choice.SelectedSound != null)
		{
			App.Audio.Play(choice.SelectedSound, InputStateAudio.AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
