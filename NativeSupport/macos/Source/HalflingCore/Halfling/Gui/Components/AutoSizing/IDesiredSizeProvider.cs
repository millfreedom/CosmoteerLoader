using System;

namespace Halfling.Gui.Components.AutoSizing;

/// <summary>
/// Exposes a property that provides desired screen-relative width and height values and events that are fired when those properties change.
/// </summary>
public interface IDesiredSizeProvider
{
	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float DesiredScreenWidth { get; }

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float DesiredScreenHeight { get; }

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs> DesiredScreenWidthPotentiallyChanged;

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs> DesiredScreenHeightPotentiallyChanged;
}
