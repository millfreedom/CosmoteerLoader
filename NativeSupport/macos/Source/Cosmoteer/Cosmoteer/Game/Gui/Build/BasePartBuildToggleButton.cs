using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Input;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The base class for part toggle buttons that are displayed in build mode.
/// </summary>
internal abstract class BasePartBuildToggleButton : ImageButton
{
	protected readonly HashSet<int> _availableChoices = new HashSet<int>();

	/// <summary>
	/// Gets the rules for this part build-mode toggle button.
	/// </summary>
	public PartToggleGuiRules Rules { get; }

	/// <summary>
	/// Gets or sets the mode displayed on this PartCycledToggleButton.
	/// </summary>
	public int Mode
	{
		get;
		set
		{
			if (value != field)
			{
				if (field >= 0)
				{
					PrevMode = field;
				}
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
				ModeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	} = -1;

	/// <summary>
	/// Gets the previously-selected mode.
	/// </summary>
	public int PrevMode { get; private set; } = 1;

	/// <summary>
	/// Invoked when the mode has been changed.
	/// </summary>
	public event EventHandler<EventArgs>? ModeChanged;

	/// <summary>
	/// Creates a new BasePartBuildToggleButton.
	/// </summary>
	protected BasePartBuildToggleButton(PartToggleGuiRules rules, ImageButton copySettingsFrom)
		: base(copySettingsFrom)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Size = new Vector2(50f, 50f);
		ClickController.HotkeyMode = ClickMode.OnPress;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		ToolTips.InputDisabledTextProvider = rules.NoChoicesToolTipKey;
		_availableChoices.AddRange(rules.Choices.Select((PartToggleChoice c) => c.ModeNum));
		Mode = rules.Choices[0].ModeNum;
		this.BeforeInputWhileActive(OnHandleHotkeys);
	}

	/// <summary>
	/// Creates a new part toggle button.
	/// </summary>
	public static BasePartBuildToggleButton Create(GameGui gameGui, PartToggleGuiRules rules)
	{
		switch (rules.Style)
		{
		case PartToggleGuiStyle.CycledButton:
			return new PartCycledBuildToggleButton(rules);
		case PartToggleGuiStyle.Switch:
		case PartToggleGuiStyle.OffAlertSwitch:
		case PartToggleGuiStyle.OnAlertSwitch:
			return new PartSwitchedBuildToggleButton(rules);
		case PartToggleGuiStyle.Popout:
			return new PartPopoutBuildToggleButton(gameGui, rules);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Sets multiple modes as selected.
	/// </summary>
	public virtual void SetMultipleSelected(HashSet<int> modes)
	{
		if (modes == null)
		{
			throw new ArgumentNullException("modes");
		}
		switch (Rules.MultipleModesDisplayOrder)
		{
		case PartToggleDisplayOrder.First:
		{
			for (int j = 0; j < Rules.Choices.Length; j++)
			{
				int m2 = Rules.Choices[j].ModeNum;
				if (modes.Contains(m2))
				{
					Mode = m2;
					break;
				}
			}
			break;
		}
		case PartToggleDisplayOrder.Last:
		{
			for (int i = Rules.Choices.Length - 1; i >= 0; i--)
			{
				int m = Rules.Choices[i].ModeNum;
				if (modes.Contains(m))
				{
					Mode = m;
					break;
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Sets the currently-available mode choices.
	/// </summary>
	public virtual void SetAvailableChoices(HashSet<int> modes)
	{
		if (modes == null)
		{
			throw new ArgumentNullException("modes");
		}
		_availableChoices.Clear();
		_availableChoices.AddRange(modes);
	}

	/// <summary>
	/// Called when hotkeys should be handled.
	/// </summary>
	private void OnHandleHotkeys(object? sender, EventArgs e)
	{
		using TempHashSet<int> modeHotkeysPressed = TempHashSet<int>.Alloc();
		for (int i = 0; i < Rules.Choices.Length; i++)
		{
			PartToggleChoice choice = Rules.Choices[i];
			if (choice.CreateHotkey && _availableChoices.Contains(choice.ModeNum) && Inputs.GetPartToggleHotkey(choice).WasPressed)
			{
				modeHotkeysPressed.Add(choice.ModeNum);
			}
		}
		if (modeHotkeysPressed.Count > 0 && !CycleMode(modeHotkeysPressed))
		{
			Mode = PrevMode;
		}
	}

	/// <summary>
	/// Sets the mode to the next mode in the list of modes.
	/// In multiplayer games, this will not instantly change the mode and will instead queue the change.
	/// </summary>
	protected void CycleMode()
	{
		CycleMode(_availableChoices);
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
				Mode = candidateMode;
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Invoked the ModeChanged event.
	/// </summary>
	protected void InvokeModeChanged()
	{
		ModeChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the toggle mode displayed on this button has been changed.
	/// </summary>
	protected virtual void OnModeChanged()
	{
	}
}
