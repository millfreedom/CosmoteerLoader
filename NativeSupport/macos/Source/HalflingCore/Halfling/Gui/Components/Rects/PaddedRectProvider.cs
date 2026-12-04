using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Provides a rectangle based on another IRectProvider but with additional padding.
/// </summary>
public class PaddedRectProvider : IRectProvider
{
	private Rect _screenRect;

	private Vector2 _maxScreenSize;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider that provides the base rect for this PaddedRectProvider.
	/// </summary>
	public IRectProvider RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		[MemberNotNull("p_rectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (p_rectProvider != value)
			{
				if (p_rectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
					WeakEventHandler.Unsubscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxSizeChanged);
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
				WeakEventHandler.Subscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxSizeChanged);
				Refresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the padding applied to the rect provided by RectProvider.
	/// </summary>
	public Borders Padding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				Refresh();
			}
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect
	{
		get
		{
			return _screenRect;
		}
		private set
		{
			if (!value.Equals(in _screenRect))
			{
				Rect oldRect = _screenRect;
				_screenRect = value;
				OnScreenRectChanged(oldRect);
			}
		}
	}

	public Vector2 MaxScreenSize
	{
		get
		{
			return _maxScreenSize;
		}
		private set
		{
			if (!value.Equals(in _maxScreenSize))
			{
				_maxScreenSize = value;
				MaxScreenSizeChanged?.Invoke(this, EventArgs.Empty);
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

	public event EventHandler<EventArgs>? MaxScreenSizeChanged;

	/// <summary>
	/// Creates a new PaddedRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider that provides the base rect for this PaddedRectProvider.</param>
	/// <param name="padding">The padding applied to the rect provided by rectProvider.</param>
	public PaddedRectProvider(IRectProvider rectProvider, Borders padding)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		RectProvider = rectProvider;
		Padding = padding;
	}

	/// <summary>
	/// Recomputes the rect provided by this PaddedRectProvider.
	/// </summary>
	private void Refresh()
	{
		Rect oldRect = _screenRect;
		_screenRect = Padding.ShrinkRect(RectProvider.ScreenRect);
		_maxScreenSize = Padding.ShrinkVector(RectProvider.MaxScreenSize);
		MaxScreenSizeChanged?.Invoke(this, EventArgs.Empty);
		OnScreenRectChanged(oldRect);
	}

	/// <summary>
	/// Called when the rect provided by RectProvider has changed.
	/// </summary>
	private void OnProvidedRectChanged(object? sender, RectEventArgs e)
	{
		Refresh();
	}

	private void OnProvidedMaxSizeChanged(object? sender, EventArgs e)
	{
		Refresh();
	}

	private void OnScreenRectChanged(Rect oldRect)
	{
		ScreenRectChanged?.Invoke(this, new RectEventArgs(_screenRect, oldRect));
		if (!oldRect.Location.Equals(_screenRect.Location))
		{
			ScreenRectLocationChanged?.Invoke(this, new RectEventArgs(_screenRect, oldRect));
		}
		if (!oldRect.Size.Equals(_screenRect.Size))
		{
			ScreenRectSizeChanged?.Invoke(this, new RectEventArgs(_screenRect, oldRect));
		}
	}
}
