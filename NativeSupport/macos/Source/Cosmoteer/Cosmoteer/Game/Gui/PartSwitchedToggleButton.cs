using System;
using Cosmoteer.Gui;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to switch a part mode on or off.
/// </summary>
internal class PartSwitchedToggleButton : BasePartToggleButton
{
	/// <summary>
	/// Creates a new PartSwitchedToggleButton.
	/// </summary>
	public PartSwitchedToggleButton(BaseCommandCard commandCard, PartToggleGuiRules rules)
		: base(commandCard, rules, ShipGui.SHIP_POPOUT_BUTTON)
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
			PartToggleGuiStyle.Switch => WidgetRules.Instance.FlatSwitchButton, 
			PartToggleGuiStyle.OffAlertSwitch => WidgetRules.Instance.FlatOffAlertSwitchButton, 
			PartToggleGuiStyle.OnAlertSwitch => WidgetRules.Instance.FlatOnAlertSwitchButton, 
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
