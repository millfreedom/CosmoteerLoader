using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Exposes a property that provides container-relative bounds around the contents of a widget and an event that is fired when the bounds change.
/// </summary>
public interface IContentsBoundsProvider
{
	/// <summary>
	/// Gets the container-relative bounds around the contents of the widget.
	/// </summary>
	Rect ContentsBounds { get; }

	/// <summary>
	/// Invoked when the ContentsBounds property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs> ContentsBoundsPotentiallyChanged;
}
