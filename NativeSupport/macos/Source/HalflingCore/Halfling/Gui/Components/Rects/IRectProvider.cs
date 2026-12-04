using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Provides screen-relative rectangle and a event that is invoked when it changes.
/// </summary>
public interface IRectProvider
{
	/// <summary>
	/// Gets the screen-relative rectangle in UI coordinates.
	/// </summary>
	Rect ScreenRect { get; }

	/// <summary>
	/// Gets the maximum possible size of the <see cref="P:Halfling.Gui.Components.Rects.IRectProvider.ScreenRect" /> in UI coordinates.
	/// </summary>
	Vector2 MaxScreenSize => ScreenRect.Size;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> ScreenRectChanged;

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> ScreenRectLocationChanged;

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> ScreenRectSizeChanged;

	/// <summary>
	/// Invoked when the maximum allowed size of the <see cref="P:Halfling.Gui.Components.Rects.IRectProvider.ScreenRect" /> has changed
	/// </summary>
	event EventHandler<EventArgs> MaxScreenSizeChanged;
}
