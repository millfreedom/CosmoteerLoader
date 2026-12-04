using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Contains a list of widgets whose positions are automatically
/// docked to one edge of the parent according to each widget's
/// DockMode property.
/// </summary>
/// <remarks>
/// Provides a "remainder" rect which indicates the area not occupied by docked children.
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDockedChildren<TChild> : WidgetChildren<TChild>, IRectProvider where TChild : Widget
{
	private bool _needsLayout;

	private Rect _clientRelativeRemainderRect;

	private readonly SimpleMaxRectProvider _remainderRectProvider;

	private float _usedWidth;

	private float _usedHeight;

	/// <summary>
	/// Gets or sets the amount of space to leave between individual widgets when they are automatically docked.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 WidgetPadding
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				SetNeedsLayout();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of padding between the inside edges of the docked children
	/// and the "remainder" rect provided by this WidgetDockedChildren.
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
				RefreshRemainderRect();
			}
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle that indicates the area not occupied by the children in this list.
	/// </summary>
	public Rect RemainderScreenRect => _remainderRectProvider.ScreenRect;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	Rect IRectProvider.ScreenRect => _remainderRectProvider.ScreenRect;

	Vector2 IRectProvider.MaxScreenSize => _remainderRectProvider.MaxScreenSize;

	/// <summary>
	/// Invoked when the RemainderScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> RemainderScreenRectChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the RemainderScreenRect property's location has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> RemainderScreenRectLocationChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the RemainderScreenRect property's size has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> RemainderScreenRectSizeChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the maximum allowed size of the <see cref="P:Halfling.Gui.Components.Children.WidgetDockedChildren`1.RemainderScreenRect" /> has changed.
	/// </summary>
	public event EventHandler<EventArgs> RemainderMaxScreenSizeChanged
	{
		add
		{
			_remainderRectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_remainderRectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_remainderRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_remainderRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs> IRectProvider.MaxScreenSizeChanged
	{
		add
		{
			_remainderRectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_remainderRectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new WidgetDockedChildren component.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle in which the children are contained.</param>
	public WidgetDockedChildren(IRectProvider rectProvider)
		: base(rectProvider)
	{
		_remainderRectProvider = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		ClientScreenRectSizeChanged += OnClientSizeChanged;
		ClientScreenRectLocationChanged += OnClientLocationChanged;
		ChildAdded += OnChildAdded;
		ChildRemoved += OnChildRemoved;
		ChildOrderChanged += OnChildForcedLayout;
		Activated += delegate
		{
			SetNeedsLayout();
		};
	}

	/// <summary>
	/// Copies settings from the specified WidgetDockedChildren.
	/// Does not clone or copy the actual children contained.
	/// </summary>
	public void CopySettingsFrom<T>(WidgetDockedChildren<T> other) where T : Widget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetChildren<T>)other);
		WidgetPadding = other.WidgetPadding;
		RemainderPadding = other.RemainderPadding;
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	protected override bool SuppressChildAutoWidth(Widget widget)
	{
		DockMode dockMode = widget.DockMode;
		if ((uint)(dockMode - 2) <= 1u)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	protected override bool SuppressChildAutoHeight(Widget widget)
	{
		DockMode dockMode = widget.DockMode;
		if ((uint)dockMode <= 1u)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the size of the client area has changed.
	/// </summary>
	private void OnClientSizeChanged(object? sender, RectEventArgs e)
	{
		if (WidgetComponent.IsSignificantChange(e.OldRect?.Size, e.NewRect?.Size))
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when the location of the client area has changed.
	/// </summary>
	private void OnClientLocationChanged(object? sender, RectEventArgs e)
	{
		RefreshRemainderRect();
	}

	/// <summary>
	/// Called when a child has been added to this list.
	/// </summary>
	private void OnChildAdded(object? sender, ChildEventArgs<TChild> e)
	{
		TChild child = e.Child;
		child.LocalRectChanged += OnChildLocalRectChanged;
		child.SelfActivated += OnChildForcedLayout;
		child.SelfDeactivated += OnChildForcedLayout;
		child.DockModeChanged += OnChildForcedLayout;
		child.IgnoreInLayoutChanged += OnChildForcedLayout;
		SetNeedsLayout();
	}

	/// <summary>
	/// Called when a child has been removed from this list.
	/// </summary>
	private void OnChildRemoved(object? sender, ChildEventArgs<TChild> e)
	{
		TChild child = e.Child;
		child.LocalRectChanged -= OnChildLocalRectChanged;
		child.SelfActivated -= OnChildForcedLayout;
		child.SelfDeactivated -= OnChildForcedLayout;
		child.DockModeChanged -= OnChildForcedLayout;
		child.IgnoreInLayoutChanged -= OnChildForcedLayout;
		SetNeedsLayout();
	}

	/// <summary>
	/// Called when the local rect of a child has changed.
	/// </summary>
	private void OnChildLocalRectChanged(object? sender, RectEventArgs e)
	{
		if (WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when a child requires a new layout of all of the children to be run.
	/// </summary>
	private void OnChildForcedLayout(object? sender, EventArgs e)
	{
		SetNeedsLayout();
	}

	/// <summary>
	/// Causes the children's layout to be recalculated before the next input or draw operation.
	/// </summary>
	private void SetNeedsLayout()
	{
		if (!_needsLayout)
		{
			_needsLayout = true;
			AddOneTimePreGuiInputOrDrawCallback(OnLayout, onlyWhenActive: true, 200);
		}
	}

	/// <summary>
	/// Updates the positions of all the children according to their DockMode properties.
	/// </summary>
	private void OnLayout()
	{
		if (!_needsLayout)
		{
			return;
		}
		Rect curRect = new Rect(in Vector2.Zero, ClientScreenRect.Size);
		Rect remainderRect = curRect;
		using (IEnumerator<TChild> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				TChild widget = enumerator.Current;
				if (widget.SelfActive && !widget.IgnoreInLayout)
				{
					Rect curRect2;
					Rect remainderRect2;
					Rect desiredRect;
					do
					{
						curRect2 = curRect;
						remainderRect2 = remainderRect;
						Rect desiredLocalRect = GetWidgetDockedRect(ref curRect2, ref remainderRect2, widget.DockMode, widget.LocalRect);
						desiredRect = (widget.Rect = Rect.FromEdges(desiredLocalRect.Left - widget.LocalAnchorRect.Left, desiredLocalRect.Top - widget.LocalAnchorRect.Top, desiredLocalRect.Right - widget.LocalAnchorRect.Right, desiredLocalRect.Bottom - widget.LocalAnchorRect.Bottom));
					}
					while (!widget.Rect.Equals(in desiredRect));
					curRect = curRect2;
					remainderRect = remainderRect2;
				}
			}
		}
		_clientRelativeRemainderRect = remainderRect;
		_usedWidth = ClientScreenRect.Width - remainderRect.Width;
		_usedHeight = ClientScreenRect.Height - remainderRect.Height;
		RefreshRemainderRect();
		_needsLayout = false;
		base.InvalidateDesiredWidth();
		base.InvalidateDesiredHeight();
		base.InvalidateContentsBounds();
	}

	/// <summary>
	/// Invalidates the desired width of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected override void InvalidateDesiredWidth()
	{
		if (!SelfActive)
		{
			base.InvalidateDesiredWidth();
		}
	}

	/// <summary>
	/// Invalidates the desired height of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected override void InvalidateDesiredHeight()
	{
		if (!SelfActive)
		{
			base.InvalidateDesiredWidth();
		}
	}

	/// <summary>
	/// Invalidates the contents bounds around the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected override void InvalidateContentsBounds()
	{
	}

	/// <summary>
	/// Calculates and returns the total desired sizes encompassing all of the children.
	/// </summary>
	protected override Vector2 CalculateDesiredSizes()
	{
		return new Vector2(_usedWidth + ClipPadding.Left + ClipPadding.Right + BorderPadding.Left + BorderPadding.Right + RemainderPadding.Left + RemainderPadding.Right, _usedHeight + ClipPadding.Top + ClipPadding.Bottom + BorderPadding.Top + BorderPadding.Bottom + RemainderPadding.Top + RemainderPadding.Bottom);
	}

	/// <summary>
	/// Returns the screen rect that should be assigned to the specified widget given the specified current rect and the widget's DockMode and screen rect.
	/// </summary>
	private Rect GetWidgetDockedRect(ref Rect curRect, ref Rect remainderRect, DockMode dockMode, Rect localRect)
	{
		switch (dockMode)
		{
		case DockMode.Left:
		{
			float width2 = localRect.Width;
			Rect ret4 = new Rect(curRect.Left, curRect.Top, width2, curRect.Height);
			curRect.Left += width2 + WidgetPadding.X;
			remainderRect.Left = ret4.Right;
			return ret4;
		}
		case DockMode.Right:
		{
			float width = localRect.Width;
			Rect ret3 = new Rect(curRect.Right - width, curRect.Top, width, curRect.Height);
			curRect.Right -= width + WidgetPadding.X;
			remainderRect.Right = ret3.Left;
			return ret3;
		}
		case DockMode.Top:
		{
			float height2 = localRect.Height;
			Rect ret2 = new Rect(curRect.Left, curRect.Top, curRect.Width, height2);
			curRect.Top += height2 + WidgetPadding.Y;
			remainderRect.Top = ret2.Bottom;
			return ret2;
		}
		case DockMode.Bottom:
		{
			float height = localRect.Height;
			Rect ret = new Rect(curRect.Left, curRect.Bottom - height, curRect.Width, height);
			curRect.Bottom -= height + WidgetPadding.Y;
			remainderRect.Bottom = ret.Top;
			return ret;
		}
		default:
			throw new NotSupportedException($"Unknown widget DockMode '{dockMode}'.");
		}
	}

	/// <summary>
	/// Refreshes the _remainderRectProvider based on the current _clientRelativeRemainderRect and RemainderPadding.
	/// </summary>
	private void RefreshRemainderRect()
	{
		Rect r = RemainderPadding.ShrinkRect(_clientRelativeRemainderRect);
		r.Location += ClientScreenRect.Location;
		_remainderRectProvider.SetData(r, ClientScreenMaxSize - new Vector2(_usedWidth, _usedHeight));
	}
}
