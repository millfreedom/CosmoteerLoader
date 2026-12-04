using System;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to cycle through different part modes.
/// </summary>
internal class PartCycledToggleButton : BasePartToggleButton
{
	/// <summary>
	/// Creates a new PartCycledToggleButton.
	/// </summary>
	public PartCycledToggleButton(BaseCommandCard commandCard, PartToggleGuiRules rules)
		: base(commandCard, rules, ShipGui.SHIP_COMMAND_BUTTON)
	{
		Clicked += OnClicked;
	}

	/// <summary>
	/// Called when this PartCycledToggleButton is clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		CycleMode();
	}
}
