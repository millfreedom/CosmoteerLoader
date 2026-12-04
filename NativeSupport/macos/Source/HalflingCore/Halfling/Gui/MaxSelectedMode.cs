namespace Halfling.Gui;

/// <summary>
/// Specifies the action to take when AttemptToSelect() is called but the maximum number
/// of Widgets are already selected.
/// </summary>
public enum MaxSelectedMode
{
	/// <summary>
	/// The specified Widget will not be selected and the collection of selected Widgets will be unchanged.
	/// </summary>
	DontSelect,
	/// <summary>
	/// The specified Widget will be selected and the least-recently-selected Widget will be deselected.
	/// </summary>
	DeselectPrevious
}
