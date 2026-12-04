namespace Halfling.Gui.Components.ToolTips;

/// <summary>
/// Exposes methods for setting and clearing the tool tip source of a tool tip display.
/// </summary>
public interface IToolTipDisplay
{
	/// <summary>
	/// Sets the source of the tool tip text and position to the specified object.
	/// </summary>
	void SetToolTipSource(IToolTipSource source);

	/// <summary>
	/// Clears the tool tip source, but only if the current source matches the specified object.
	/// </summary>
	void ClearToolTipSource(IToolTipSource currentSource);
}
