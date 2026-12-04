namespace Cosmoteer.Game;

/// <summary>
/// Specifies the style to use when creating a part toggle UI.
/// </summary>
internal enum PartToggleGuiStyle
{
	/// <summary>
	/// A single button will be shown that cycles between toggle choices.
	/// </summary>
	CycledButton,
	/// <summary>
	/// A single button that will show an on/off switch.
	/// </summary>
	Switch,
	/// <summary>
	/// Like 'Switch', but the off state uses the alert color.
	/// </summary>
	OffAlertSwitch,
	/// <summary>
	/// Like 'Switch', but the on state uses the alert color.
	/// </summary>
	OnAlertSwitch,
	/// <summary>
	/// Clicking the button will popout a list of all the possible choices.
	/// </summary>
	Popout
}
