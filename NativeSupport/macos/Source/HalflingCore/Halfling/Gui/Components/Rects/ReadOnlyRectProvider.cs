using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Implements the IRectProvider interface by wrapping another IRectProvider such the wrapped IRectProvider cannot be modified.
/// </summary>
public class ReadOnlyRectProvider : IRectProvider
{
	private readonly IRectProvider _rectProvider;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect => _rectProvider.ScreenRect;

	public Vector2 MaxScreenSize => _rectProvider.MaxScreenSize;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectChanged
	{
		add
		{
			_rectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_rectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_rectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_rectProvider.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs> IRectProvider.MaxScreenSizeChanged
	{
		add
		{
			_rectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_rectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new ReadOnlyRectProvider that wraps the specified IRectProvider.
	/// </summary>
	public ReadOnlyRectProvider(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_rectProvider = rectProvider;
	}
}
