namespace Halfling.Developer.Editing;

/// <summary>
/// Specifies how an editor GUI control should be inserted into its parent GUI.
/// </summary>
public enum EditorFormFactor
{
	/// <summary>
	/// The gui should be inserted inline next to its label.
	/// </summary>
	Inline,
	/// <summary>
	/// The gui should be inserted inline next to its label, and the label should be very small.
	/// </summary>
	InlineSmallLabel,
	/// <summary>
	/// The gui should be inserted below its label without an indent.
	/// </summary>
	Below,
	/// <summary>
	/// The gui should be inserted below its label but only shown when expanded by the user.
	/// </summary>
	ExpandableBelow,
	/// <summary>
	/// The gui should be inserted below its label but only shown when expanded by the user or popped out into its own window.
	/// </summary>
	ExpandableBelowOrPopout
}
