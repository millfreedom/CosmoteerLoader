using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Provides a rectangle that is located inside another provided rect.
/// </summary>
/// <remarks>
/// Provides a desired size which is the size of the inner rect combined with the desired size of the remainder contents.
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
public class InnerRectProvider : IRectProvider, IDesiredSizeProvider
{
	private readonly SimpleMaxRectProvider _rect;

	private readonly SimpleRectProvider _remainderRect;

	private bool _needsRefreshDesiredWidth = true;

	private bool _needsRefreshDesiredHeight = true;

	private IRectProvider p_outerRectProvider;

	private IDesiredSizeProvider? p_remainderContentsDesiredSizeProvider;

	private EventHandler<EventArgs>? e_desiredScreenWidthPotentiallyChanged;

	private EventHandler<EventArgs>? e_desiredScreenHeightPotentiallyChanged;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	public Rect ScreenRect => _rect.ScreenRect;

	/// <summary>
	/// Gets an IRectProvider that provides a rectangle indicating the remaining area not occupied by the provided inner rect.
	/// </summary>
	public IRectProvider RemainderRectProvider { get; }

	/// <summary>
	/// Gets or sets the IRectProvider that provides the outer rect in which the inner rect will be located.
	/// </summary>
	public IRectProvider OuterRectProvider
	{
		get
		{
			return p_outerRectProvider;
		}
		[MemberNotNull("p_outerRectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_outerRectProvider)
			{
				if (p_outerRectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_outerRectProvider, "ScreenRectChanged", OnOuterRectChanged);
				}
				p_outerRectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_outerRectProvider, "ScreenRectChanged", OnOuterRectChanged);
				RefreshRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets the object that provides the desired size of the contents inside the remainder rect.
	/// The desired size provided by the specified object will be combined with the size of the inner rect
	/// to provide the desired size of this InnerRectProvider.
	/// </summary>
	public IDesiredSizeProvider? RemainderContentsDesiredSizeProvider
	{
		get
		{
			return p_remainderContentsDesiredSizeProvider;
		}
		set
		{
			if (value != p_remainderContentsDesiredSizeProvider)
			{
				if (p_remainderContentsDesiredSizeProvider != null)
				{
					WeakEventHandler.Unsubscribe<IDesiredSizeProvider, EventArgs>(p_remainderContentsDesiredSizeProvider, "DesiredScreenWidthPotentiallyChanged", OnRemainderContentsDesiredWidthPotentiallyChanged);
					WeakEventHandler.Unsubscribe<IDesiredSizeProvider, EventArgs>(p_remainderContentsDesiredSizeProvider, "DesiredScreenHeightPotentiallyChanged", OnRemainderContentsDesiredHeightPotentiallyChanged);
				}
				p_remainderContentsDesiredSizeProvider = value;
				if (p_remainderContentsDesiredSizeProvider != null)
				{
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(p_remainderContentsDesiredSizeProvider, "DesiredScreenWidthPotentiallyChanged", OnRemainderContentsDesiredWidthPotentiallyChanged);
					WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(p_remainderContentsDesiredSizeProvider, "DesiredScreenHeightPotentiallyChanged", OnRemainderContentsDesiredHeightPotentiallyChanged);
				}
				InvalidateDesiredSizes();
			}
		}
	}

	/// <summary>
	/// Gets or sets the size of the provided inner rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 InnerRectSize
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				Vector2 oldSize = field;
				field = value;
				RefreshRect();
				if (!oldSize.X.Equals(value.X))
				{
					InvalidateDesiredWidth();
				}
				if (!oldSize.Y.Equals(value.Y))
				{
					InvalidateDesiredHeight();
				}
			}
		}
	} = new Vector2(32f, 32f);

	/// <summary>
	/// Gets or sets the width of the provided inner rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float InnerRectWidth
	{
		get
		{
			return InnerRectSize.X;
		}
		set
		{
			InnerRectSize = new Vector2(value, InnerRectSize.Y);
		}
	}

	/// <summary>
	/// Gets or sets the height of the provided inner rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, Write = false)]
	public float InnerRectHeight
	{
		get
		{
			return InnerRectSize.Y;
		}
		set
		{
			InnerRectSize = new Vector2(InnerRectSize.X, value);
		}
	}

	/// <summary>
	/// Gets or sets how and where the inner rect will be located inside the provided rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public InnerRectMode InnerRectMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				InvalidateDesiredSizes();
				RefreshRect();
			}
		}
	} = InnerRectMode.Left;

	/// <summary>
	/// Gets or sets the amount of padding to apply to the borders of the outer rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders BorderPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				Borders oldPadding = field;
				field = value;
				RefreshRect();
				if (!(oldPadding.Left + oldPadding.Right).Equals(value.Left + value.Right))
				{
					InvalidateDesiredWidth();
				}
				if (!(oldPadding.Top + oldPadding.Bottom).Equals(value.Top + value.Bottom))
				{
					InvalidateDesiredHeight();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of padding to apply to the borders of the remainder rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders RemainderPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the provided inner rect will be clipped so that it doesn't overhang the outer rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ClipInnerRect
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshRect();
			}
		}
	}

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenWidth
	{
		get
		{
			if (_needsRefreshDesiredWidth)
			{
				field = InnerRectWidth + BorderPadding.Left + BorderPadding.Right;
				if (RemainderContentsDesiredSizeProvider != null)
				{
					float contentsDesiredWidth = RemainderContentsDesiredSizeProvider.DesiredScreenWidth;
					switch (InnerRectMode)
					{
					case InnerRectMode.Fill:
						field = contentsDesiredWidth;
						break;
					case InnerRectMode.TopLeft:
					case InnerRectMode.TopRight:
					case InnerRectMode.BottomLeft:
					case InnerRectMode.BottomRight:
						field += contentsDesiredWidth;
						break;
					case InnerRectMode.Top:
					case InnerRectMode.Bottom:
						field = Mathx.Max(field, contentsDesiredWidth);
						break;
					case InnerRectMode.Left:
					case InnerRectMode.Right:
						field += contentsDesiredWidth;
						break;
					case InnerRectMode.Center:
						field = Mathx.Max(field, contentsDesiredWidth);
						break;
					case InnerRectMode.LeftStretch:
					case InnerRectMode.RightStretch:
						field += contentsDesiredWidth;
						break;
					case InnerRectMode.TopStretch:
					case InnerRectMode.BottomStretch:
						field = contentsDesiredWidth;
						break;
					default:
						throw new NotSupportedException($"Unknown InnerRectMode '{InnerRectMode}'.");
					}
				}
				_needsRefreshDesiredWidth = false;
			}
			return field;
		}
	}

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenHeight
	{
		get
		{
			if (_needsRefreshDesiredHeight)
			{
				field = InnerRectHeight + BorderPadding.Top + BorderPadding.Bottom;
				if (RemainderContentsDesiredSizeProvider != null)
				{
					float contentsDesiredHeight = RemainderContentsDesiredSizeProvider.DesiredScreenHeight;
					switch (InnerRectMode)
					{
					case InnerRectMode.Fill:
						field = contentsDesiredHeight;
						break;
					case InnerRectMode.TopLeft:
					case InnerRectMode.TopRight:
					case InnerRectMode.BottomLeft:
					case InnerRectMode.BottomRight:
						field += contentsDesiredHeight;
						break;
					case InnerRectMode.Top:
					case InnerRectMode.Bottom:
						field += contentsDesiredHeight;
						break;
					case InnerRectMode.Left:
					case InnerRectMode.Right:
						field = Mathx.Max(field, contentsDesiredHeight);
						break;
					case InnerRectMode.Center:
						field = Mathx.Max(field, contentsDesiredHeight);
						break;
					case InnerRectMode.LeftStretch:
					case InnerRectMode.RightStretch:
						field = contentsDesiredHeight;
						break;
					case InnerRectMode.TopStretch:
					case InnerRectMode.BottomStretch:
						field += contentsDesiredHeight;
						break;
					default:
						throw new NotSupportedException($"Unknown InnerRectMode '{InnerRectMode}'.");
					}
				}
				_needsRefreshDesiredHeight = false;
			}
			return field;
		}
	}

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs>? IRectProvider.ScreenRectChanged
	{
		add
		{
			_rect.ScreenRectChanged += value;
		}
		remove
		{
			_rect.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs>? IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_rect.ScreenRectLocationChanged += value;
		}
		remove
		{
			_rect.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs>? IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_rect.ScreenRectSizeChanged += value;
		}
		remove
		{
			_rect.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs>? IRectProvider.MaxScreenSizeChanged
	{
		add
		{
			_rect.MaxScreenSizeChanged += value;
		}
		remove
		{
			_rect.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenWidthPotentiallyChanged
	{
		add
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenWidthPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenWidthPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenHeightPotentiallyChanged
	{
		add
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenHeightPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenHeightPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Creates a new InnerRectProvider.
	/// </summary>
	/// <param name="outerRectProvider">The IRectProvider that provides the outer rect in which the inner rect will be located.</param>
	public InnerRectProvider(IRectProvider outerRectProvider)
	{
		if (outerRectProvider == null)
		{
			throw new ArgumentNullException("outerRectProvider");
		}
		_rect = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		_remainderRect = new SimpleRectProvider(Rect.Zero, this);
		RemainderRectProvider = new ReadOnlyRectProvider(_remainderRect);
		OuterRectProvider = outerRectProvider;
	}

	/// <summary>
	/// Copies settings from the specified InnerRectProvider.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(InnerRectProvider other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		InnerRectSize = other.InnerRectSize;
		InnerRectMode = other.InnerRectMode;
		BorderPadding = other.BorderPadding;
		RemainderPadding = other.RemainderPadding;
		ClipInnerRect = other.ClipInnerRect;
	}

	/// <summary>
	/// Called when the outer rect has changed.
	/// </summary>
	private void OnOuterRectChanged(object? sender, RectEventArgs e)
	{
		RefreshRect();
	}

	/// <summary>
	/// Called when the desired screen width of the remainder contents has changed.
	/// </summary>
	private void OnRemainderContentsDesiredWidthPotentiallyChanged(object? sender, EventArgs e)
	{
		InvalidateDesiredWidth();
	}

	/// <summary>
	/// Called when the desired screen height of the remainder contents has changed.
	/// </summary>
	private void OnRemainderContentsDesiredHeightPotentiallyChanged(object? sender, EventArgs e)
	{
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Invalidates the currently-calculated desired width and height, sending the appropriate events and forcing a re-calculation.
	/// </summary>
	private void InvalidateDesiredSizes()
	{
		InvalidateDesiredWidth();
		InvalidateDesiredHeight();
	}

	/// <summary>
	/// Invalidates the currently-calculated desired width, sending the appropriate event and forcing a re-calculation.
	/// </summary>
	private void InvalidateDesiredWidth()
	{
		_needsRefreshDesiredWidth = true;
		e_desiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invalidates the currently-calculated desired height, sending the appropriate event and forcing a re-calculation.
	/// </summary>
	private void InvalidateDesiredHeight()
	{
		_needsRefreshDesiredHeight = true;
		e_desiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Refreshes the provided rect.
	/// </summary>
	private void RefreshRect()
	{
		Rect outerRect = BorderPadding.ShrinkRect(OuterRectProvider.ScreenRect);
		Rect innerRect = GetInnerRect(outerRect);
		if (ClipInnerRect)
		{
			innerRect = innerRect.FindIntersection(in outerRect) ?? outerRect;
		}
		_rect.ScreenRect = innerRect;
		_remainderRect.ScreenRect = GetRemainderRect(innerRect, outerRect);
	}

	/// <summary>
	/// Returns the inner rect given the specified outer rect.
	/// </summary>
	private Rect GetInnerRect(Rect outerRect)
	{
		return InnerRectMode switch
		{
			InnerRectMode.Fill => outerRect, 
			InnerRectMode.TopLeft => new Rect(outerRect.TopLeftCorner, InnerRectSize), 
			InnerRectMode.Top => new Rect(outerRect.Center.X - InnerRectWidth / 2f, outerRect.Top, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.TopRight => new Rect(outerRect.Right - InnerRectWidth, outerRect.Top, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.Left => new Rect(outerRect.Left, outerRect.Center.Y - InnerRectHeight / 2f, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.Center => Rect.CenteredOn(outerRect.Center, InnerRectSize), 
			InnerRectMode.Right => new Rect(outerRect.Right - InnerRectWidth, outerRect.Center.Y - InnerRectHeight / 2f, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.BottomLeft => new Rect(outerRect.Left, outerRect.Bottom - InnerRectHeight, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.Bottom => new Rect(outerRect.Center.X - InnerRectWidth / 2f, outerRect.Bottom - InnerRectHeight, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.BottomRight => new Rect(outerRect.Right - InnerRectWidth, outerRect.Bottom - InnerRectHeight, InnerRectWidth, InnerRectHeight), 
			InnerRectMode.LeftStretch => new Rect(outerRect.Left, outerRect.Top, InnerRectWidth, outerRect.Height), 
			InnerRectMode.RightStretch => new Rect(outerRect.Right - InnerRectWidth, outerRect.Top, InnerRectWidth, outerRect.Height), 
			InnerRectMode.TopStretch => new Rect(outerRect.Left, outerRect.Top, outerRect.Width, InnerRectHeight), 
			InnerRectMode.BottomStretch => new Rect(outerRect.Left, outerRect.Bottom - InnerRectHeight, outerRect.Width, InnerRectHeight), 
			_ => throw new NotSupportedException($"Unknown InnerRectMode '{InnerRectMode}'."), 
		};
	}

	/// <summary>
	/// Returns the remainder rect given the specified outer rect.
	/// </summary>
	private Rect GetRemainderRect(Rect innerRect, Rect outerRect)
	{
		Rect ret = InnerRectMode switch
		{
			InnerRectMode.Fill => outerRect, 
			InnerRectMode.TopLeft => Rect.FromEdges(innerRect.Right, innerRect.Bottom, outerRect.Right, outerRect.Bottom), 
			InnerRectMode.Top => Rect.FromEdges(outerRect.Left, innerRect.Bottom, outerRect.Right, outerRect.Bottom), 
			InnerRectMode.TopRight => Rect.FromEdges(outerRect.Left, innerRect.Bottom, innerRect.Left, outerRect.Bottom), 
			InnerRectMode.Left => Rect.FromEdges(innerRect.Right, outerRect.Top, outerRect.Right, outerRect.Bottom), 
			InnerRectMode.Center => outerRect, 
			InnerRectMode.Right => Rect.FromEdges(outerRect.Left, outerRect.Top, innerRect.Left, outerRect.Bottom), 
			InnerRectMode.BottomLeft => Rect.FromEdges(innerRect.Right, outerRect.Top, outerRect.Right, innerRect.Top), 
			InnerRectMode.Bottom => Rect.FromEdges(outerRect.Left, outerRect.Top, outerRect.Right, innerRect.Top), 
			InnerRectMode.BottomRight => Rect.FromEdges(outerRect.Left, outerRect.Top, innerRect.Left, innerRect.Top), 
			InnerRectMode.LeftStretch => Rect.FromEdges(innerRect.Right, outerRect.Top, outerRect.Right, outerRect.Bottom), 
			InnerRectMode.RightStretch => Rect.FromEdges(outerRect.Left, outerRect.Top, innerRect.Left, outerRect.Bottom), 
			InnerRectMode.TopStretch => Rect.FromEdges(outerRect.Left, innerRect.Bottom, outerRect.Right, outerRect.Bottom), 
			InnerRectMode.BottomStretch => Rect.FromEdges(outerRect.Left, outerRect.Top, outerRect.Right, innerRect.Top), 
			_ => throw new NotSupportedException($"Unknown InnerRectMode '{InnerRectMode}'."), 
		};
		return RemainderPadding.ShrinkRect(ret);
	}
}
