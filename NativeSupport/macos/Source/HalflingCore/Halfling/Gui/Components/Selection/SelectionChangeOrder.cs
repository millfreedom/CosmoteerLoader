namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Specifies the order in which widgets are selected and deselected when calling SelectionManager.AttemptToSelect().
/// </summary>
public enum SelectionChangeOrder
{
	/// <summary>
	/// If necessary, a selected widget will first be deselected and then the new widget will be selected.
	/// </summary>
	DeselectThenSelect,
	/// <summary>
	/// The new widget will first be selected and then, if necessary, a selected widget will be deselected.
	/// </summary>
	SelectThenDeselect
}
