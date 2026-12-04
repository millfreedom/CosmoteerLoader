using System;
using Cosmoteer.Gui;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to cycle through different part modes.
/// </summary>
internal class PartCycledBuildToggleButton : BasePartBuildToggleButton
{
	/// <summary>
	/// Creates a new PartCycledBuildToggleButton.
	/// </summary>
	public PartCycledBuildToggleButton(PartToggleGuiRules rules)
		: base(rules, WidgetRules.Instance.ImageButton)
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
