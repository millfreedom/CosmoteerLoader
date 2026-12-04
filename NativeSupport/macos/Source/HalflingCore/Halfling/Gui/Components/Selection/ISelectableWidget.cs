namespace Halfling.Gui.Components.Selection;

/// <summary>
/// Exposes a property that allows the selection manager of a Widget to be set.
/// </summary>
public interface ISelectableWidget
{
	/// <summary>
	/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
	/// If null, then the selection state of the Widget will be managed by itself.
	/// </summary>
	ISelectionManager? SelectionManager { set; }
}
