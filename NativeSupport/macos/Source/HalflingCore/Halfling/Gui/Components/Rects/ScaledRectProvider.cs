using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Wraps another IRectProvider and scales its rect by a specified scale.
/// </summary>
public class ScaledRectProvider : IRectProvider
{
	private readonly SimpleMaxRectProvider _srp;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect => _srp.ScreenRect;

	public Vector2 MaxScreenSize => _srp.MaxScreenSize;

	/// <summary>
	/// Gets or sets the IRectProvider that will be scaled according to the Scale property.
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
			if (value != p_rectProvider)
			{
				if (p_rectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
					WeakEventHandler.Unsubscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxSizeChanged);
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
				WeakEventHandler.Subscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnProvidedMaxSizeChanged);
				RefreshScreenRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount by which the rect provided by the RectProvider property will be scaled.
	/// </summary>
	public Vector2 Scale
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				RefreshScreenRect();
			}
		}
	}

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectChanged
	{
		add
		{
			_srp.ScreenRectChanged += value;
		}
		remove
		{
			_srp.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectLocationChanged
	{
		add
		{
			_srp.ScreenRectLocationChanged += value;
		}
		remove
		{
			_srp.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectSizeChanged
	{
		add
		{
			_srp.ScreenRectSizeChanged += value;
		}
		remove
		{
			_srp.ScreenRectSizeChanged -= value;
		}
	}

	public event EventHandler<EventArgs> MaxScreenSizeChanged
	{
		add
		{
			_srp.MaxScreenSizeChanged += value;
		}
		remove
		{
			_srp.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new ScaledRectProvider that scales the specified IRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider that will be scaled according to the scale parameter.</param>
	/// <param name="scale">The amount by which the rect provided by the rectProvider parameter will be scaled.</param>
	public ScaledRectProvider(IRectProvider rectProvider, Vector2 scale)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_srp = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		RectProvider = rectProvider;
		Scale = scale;
	}

	/// <summary>
	/// Called when the screen rect provided by the RectProvided has changed.
	/// </summary>
	private void OnProvidedRectChanged(object? sender, RectEventArgs e)
	{
		RefreshScreenRect();
	}

	private void OnProvidedMaxSizeChanged(object? sender, EventArgs e)
	{
		_srp.MaxScreenSize = RectProvider.MaxScreenSize * Scale;
	}

	/// <summary>
	/// Refreshes the currently-stored screen rect.
	/// </summary>
	private void RefreshScreenRect()
	{
		Rect r = RectProvider.ScreenRect;
		r = new Rect(r.X * Scale.X, r.Y * Scale.Y, r.Width * Scale.X, r.Height * Scale.Y);
		_srp.SetData(r, RectProvider.MaxScreenSize * Scale);
	}
}
