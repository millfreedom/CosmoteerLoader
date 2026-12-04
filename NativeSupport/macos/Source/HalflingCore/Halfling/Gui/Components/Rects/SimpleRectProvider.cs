using System;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Implements the IRectProvider interface given a screen-relative rect.
/// </summary>
public class SimpleRectProvider : IRectProvider
{
	protected readonly object _sender;

	protected Rect _screenRect;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect
	{
		get
		{
			return _screenRect;
		}
		set
		{
			if (!value.Equals(in _screenRect))
			{
				Rect oldRect = _screenRect;
				_screenRect = value;
				OnScreenRectChanged(oldRect);
			}
		}
	}

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectChanged;

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectLocationChanged;

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? ScreenRectSizeChanged;

	public virtual event EventHandler<EventArgs>? MaxScreenSizeChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new SimpleRectProvider that provides the specified screen-relative rect.
	/// </summary>
	/// <param name="sender">The object to pass as the 'sender' parameter to invoked events, or null to pass this SimpleRectProvider.</param>
	public SimpleRectProvider(Rect screenRect, object? sender)
	{
		_sender = sender ?? this;
		_screenRect = screenRect;
	}

	protected void OnScreenRectChanged(Rect oldRect)
	{
		ScreenRectChanged?.Invoke(_sender, new RectEventArgs(_screenRect, oldRect));
		if (!oldRect.Location.Equals(_screenRect.Location))
		{
			ScreenRectLocationChanged?.Invoke(_sender, new RectEventArgs(_screenRect, oldRect));
		}
		if (!oldRect.Size.Equals(_screenRect.Size))
		{
			ScreenRectSizeChanged?.Invoke(_sender, new RectEventArgs(_screenRect, oldRect));
		}
	}
}
