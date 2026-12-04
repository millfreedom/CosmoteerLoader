using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Implements the IRectProvider interface by offsetting relative to another IRectProvider.
/// </summary>
public class OffsetRectProvider : IRectProvider
{
	private readonly SimpleRectProvider _outputRectProvider;

	private float _leftOffset;

	private float _topOffset;

	private float _rightOffset;

	private float _bottomOffset;

	private IRectProvider p_relativeTo;

	/// <summary>
	/// Gets or sets the IRectProvider whose rect will be offset.
	/// </summary>
	public IRectProvider RelativeTo
	{
		get
		{
			return p_relativeTo;
		}
		[MemberNotNull("p_relativeTo")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_relativeTo)
			{
				if (p_relativeTo != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_relativeTo, "ScreenRectChanged", OnRelativeRectChanged);
				}
				p_relativeTo = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_relativeTo, "ScreenRectChanged", OnRelativeRectChanged);
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the offset relative to the left edge of the RelativeTo rect provider.
	/// </summary>
	public float LeftOffset
	{
		get
		{
			return _leftOffset;
		}
		set
		{
			if (!value.Equals(_leftOffset))
			{
				_leftOffset = value;
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the offset relative to the top edge of the RelativeTo rect provider.
	/// </summary>
	public float TopOffset
	{
		get
		{
			return _topOffset;
		}
		set
		{
			if (!value.Equals(_topOffset))
			{
				_topOffset = value;
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the offset relative to the right edge of the RelativeTo rect provider.
	/// </summary>
	public float RightOffset
	{
		get
		{
			return _rightOffset;
		}
		set
		{
			if (!value.Equals(_rightOffset))
			{
				_rightOffset = value;
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the offset relative to the bottom edge of the RelativeTo rect provider.
	/// </summary>
	public float BottomOffset
	{
		get
		{
			return _bottomOffset;
		}
		set
		{
			if (!value.Equals(_bottomOffset))
			{
				_bottomOffset = value;
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle in UI coordinates.
	/// </summary>
	public Rect ScreenRect => _outputRectProvider.ScreenRect;

	public Vector2 MaxScreenSize => RelativeTo.MaxScreenSize;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectChanged
	{
		add
		{
			_outputRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_outputRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectLocationChanged
	{
		add
		{
			_outputRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_outputRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> ScreenRectSizeChanged
	{
		add
		{
			_outputRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_outputRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	public event EventHandler<EventArgs> MaxScreenSizeChanged
	{
		add
		{
			RelativeTo.MaxScreenSizeChanged += value;
		}
		remove
		{
			RelativeTo.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new OffsetRectProvider.
	/// </summary>
	/// <param name="relativeTo">The IRectProvider whose rect will be offset.</param>
	/// <param name="leftOffset">The amount by which the left edge should be offset.</param>
	/// <param name="topOffset">The amount by which the top edge should be offset.</param>
	/// <param name="rightOffset">The amount by which the right edge should be offset.</param>
	/// <param name="bottomOffset">The amount by which the bottom edge should be offset.</param>
	public OffsetRectProvider(IRectProvider relativeTo, float leftOffset = 0f, float topOffset = 0f, float rightOffset = 0f, float bottomOffset = 0f)
	{
		if (relativeTo == null)
		{
			throw new ArgumentNullException("relativeTo");
		}
		_outputRectProvider = new SimpleRectProvider(Rect.Zero, this);
		_leftOffset = leftOffset;
		_topOffset = topOffset;
		_rightOffset = rightOffset;
		_bottomOffset = bottomOffset;
		RelativeTo = relativeTo;
	}

	/// <summary>
	/// Updates the provided rect based on the current RelativeTo rect provider and offsets.
	/// </summary>
	private void RefreshProvidedRect()
	{
		Rect relRect = RelativeTo.ScreenRect;
		_outputRectProvider.ScreenRect = Rect.FromEdges(relRect.Left + _leftOffset, relRect.Top + _topOffset, relRect.Right + RightOffset, relRect.Bottom + _bottomOffset);
	}

	/// <summary>
	/// Called when the rect that we are offsetting has changed.
	/// </summary>
	private void OnRelativeRectChanged(object? sender, RectEventArgs e)
	{
		RefreshProvidedRect();
	}
}
