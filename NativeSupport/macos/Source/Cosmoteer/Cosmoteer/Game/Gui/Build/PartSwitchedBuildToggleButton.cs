using System;
using Cosmoteer.Gui;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to switch a part mode on or off
/// </summary>
internal class PartSwitchedBuildToggleButton : BasePartBuildToggleButton
{
	/// <summary>
	/// Creates a new PartSwitchedBuildToggleButton.
	/// </summary>
	public PartSwitchedBuildToggleButton(PartToggleGuiRules rules)
		: base(rules, ShipGui.SHIP_POPOUT_BUTTON)
	{
		Clicked += OnClicked;
		OnModeChanged();
	}

	/// <summary>
	/// Called when this PartCycledToggleButton is clicked.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		CycleMode();
	}

	/// <summary>
	/// Called when the toggle mode displayed on this button has been changed.
	/// </summary>
	protected override void OnModeChanged()
	{
		bool activeNormal = StateNormalNineSlice.SelfActive;
		bool activeHighlighted = StateHighlightedNineSlice.SelfActive;
		bool activePressed = StatePressedNineSlice.SelfActive;
		bool activeDisabled = StateDisabledNineSlice.SelfActive;
		ToggledImageButton template = Rules.Style switch
		{
			PartToggleGuiStyle.Switch => WidgetRules.Instance.SwitchButton, 
			PartToggleGuiStyle.OffAlertSwitch => WidgetRules.Instance.OffAlertSwitchButton, 
			PartToggleGuiStyle.OnAlertSwitch => WidgetRules.Instance.OnAlertSwitchButton, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (Mode == 0)
		{
			StateNormalNineSlice.CopySettingsFrom(template.StateNormalNineSlice);
			StateHighlightedNineSlice.CopySettingsFrom(template.StateHighlightedNineSlice);
			StatePressedNineSlice.CopySettingsFrom(template.StatePressedNineSlice);
			StateDisabledNineSlice.CopySettingsFrom(template.StateDisabledNineSlice);
		}
		else
		{
			StateNormalNineSlice.CopySettingsFrom(template.StateNormalSelectedNineSlice);
			StateHighlightedNineSlice.CopySettingsFrom(template.StateHighlightedSelectedNineSlice);
			StatePressedNineSlice.CopySettingsFrom(template.StatePressedSelectedNineSlice);
			StateDisabledNineSlice.CopySettingsFrom(template.StateDisabledSelectedNineSlice);
		}
		StateNormalNineSlice.SelfActive = activeNormal;
		StateHighlightedNineSlice.SelfActive = activeHighlighted;
		StatePressedNineSlice.SelfActive = activePressed;
		StateDisabledNineSlice.SelfActive = activeDisabled;
	}
}
