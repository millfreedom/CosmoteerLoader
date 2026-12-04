using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Stores data for an event about a rectangle.
/// </summary>
public class RectEventArgs : EventArgs
{
	/// <summary>
	/// Gets the new rectangle.
	/// </summary>
	public Rect? NewRect { get; }

	/// <summary>
	/// Gets the old screen-relative rectangle, if one is available.
	/// </summary>
	public Rect? OldRect { get; }

	/// <summary>
	/// Creates a new RectEventArgs.
	/// </summary>
	public RectEventArgs(Rect? newRect, Rect? oldRect)
	{
		NewRect = newRect;
		OldRect = oldRect;
	}
}
