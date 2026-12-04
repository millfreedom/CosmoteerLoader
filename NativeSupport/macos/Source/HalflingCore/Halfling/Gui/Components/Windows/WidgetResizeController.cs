using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Geometry;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Gui.Components.Windows;

/// <summary>
/// Controls the dragging of a Widget's edges by the user to adjust its size.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetResizeController : WidgetComponent
{
	/// <summary>
	/// Stores left, right, top, and bottom edge values.
	/// </summary>
	private struct Edges
	{
		public float Left;

		public float Right;

		public float Top;

		public float Bottom;

		public static Edges? FindIntersection(Edges edges, Rect rect)
		{
			Edges r = new Edges
			{
				Left = ((edges.Left >= rect.Left) ? edges.Left : rect.Left),
				Right = ((edges.Right <= rect.Right) ? edges.Right : rect.Right),
				Top = ((edges.Top >= rect.Top) ? edges.Top : rect.Top),
				Bottom = ((edges.Bottom <= rect.Bottom) ? edges.Bottom : rect.Bottom)
			};
			if (r.Left > r.Right || r.Top > r.Bottom)
			{
				return null;
			}
			return r;
		}

		public static implicit operator Edges(Rect r)
		{
			return new Edges
			{
				Left = r.Left,
				Right = r.Right,
				Top = r.Top,
				Bottom = r.Bottom
			};
		}
	}

	private Halfling.Gui.Edges _dragEdges;

	private Vector2 _dragCursorStartLoc;

	private Rect _dragWidgetStartRect;

	private IRectProvider p_outerRectProvider;

	private IRectProvider p_innerRectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider defining the outer edges of the draggable borders.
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
			p_outerRectProvider = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider defining the inner edges of the draggable borders.
	/// </summary>
	public IRectProvider InnerRectProvider
	{
		get
		{
			return p_innerRectProvider;
		}
		[MemberNotNull("p_innerRectProvider")]
		set
		{
			p_innerRectProvider = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the mouse IInputButton to which the edge drag will respond.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton MouseButton
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (IsActive)
			{
				Widget.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
			field = value;
			if (IsActive)
			{
				Widget.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Gets or sets a bitfield indicating which of the Widget's edges may be dragged to resize the Widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Halfling.Gui.Edges AllowedEdges { get; set; } = Halfling.Gui.Edges.All;

	/// <summary>
	/// Gets or sets the minimum size to which the Widget may be resized.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 MinSize { get; set; }

	/// <summary>
	/// Gets or sets the maximum size to which the Widget may be resized.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 MaxSize { get; set; } = new Vector2(1000000f, 1000000f);

	/// <summary>
	/// Gets or sets the aspect ratio of the ResizeTarget that will be maintained while resizing.
	/// A value of 0 will allow the aspect ratio to be freely changed.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float ForceAspectRatio { get; set; }

	/// <summary>
	/// Gets or sets the IRectProvider in which resizing of the Widget will be constrained.
	/// If null, then it will not be constrained to a rect.
	/// </summary>
	public IRectProvider? BoundsProvider { get; set; }

	/// <summary>
	/// Gets or sets the Widget that will be resized when the user drags one of its edges.
	/// If null, then the attached Widget will be resized.
	/// </summary>
	public Widget? ResizeTarget { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the left edge.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeLeftCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the right edge.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeRightCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the top edge.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeTopCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the bottom edge.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeBottomCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the top-left corner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeTopLeftCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the top-right corner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeTopRightCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the bottom-left corner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeBottomLeftCursor { get; set; }

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the bottom-right corner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? ResizeBottomRightCursor { get; set; }

	/// <summary>
	/// Gets whether the user is currently resizing the widget.
	/// </summary>
	public bool IsResizing => _dragEdges != Halfling.Gui.Edges.None;

	/// <summary>
	/// Invoked when the user has just pressed the mouse button over one of the Widget's edges.
	/// </summary>
	public event EventHandler<EventArgs>? EdgeDragStarted;

	/// <summary>
	/// Invoked when the user has moved an edge of the target Widget.
	/// </summary>
	public event EventHandler<EventArgs>? EdgedMoved;

	/// <summary>
	/// Invoked when the user has finished dragging an edge of the target Widget.
	/// </summary>
	public event EventHandler<EventArgs>? EdgeDragEnded;

	/// <summary>
	/// Creates a new WidgetResizeController.
	/// </summary>
	/// <param name="outerRectProvider">The IRectProvider defining the outer edges of the draggable borders.</param>
	/// <param name="innerRectProvider">The IRectProvider defining the inner edges of the draggable borders.</param>
	/// <param name="resizeTarget">
	/// The Widget that will be resized when the user drags one of its edges.
	/// If null, then the attached Widget will be resized.
	/// </param>
	public WidgetResizeController(IRectProvider outerRectProvider, IRectProvider innerRectProvider, Widget? resizeTarget = null)
	{
		if (outerRectProvider == null)
		{
			throw new ArgumentNullException("outerRectProvider");
		}
		if (innerRectProvider == null)
		{
			throw new ArgumentNullException("innerRectProvider");
		}
		OuterRectProvider = outerRectProvider;
		InnerRectProvider = innerRectProvider;
		ResizeTarget = resizeTarget;
	}

	/// <summary>
	/// Copies settings from the specified WidgetResizeController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetResizeController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
		AllowedEdges = other.AllowedEdges;
		MinSize = other.MinSize;
		MaxSize = other.MaxSize;
		ForceAspectRatio = other.ForceAspectRatio;
		ResizeLeftCursor = other.ResizeLeftCursor;
		ResizeRightCursor = other.ResizeRightCursor;
		ResizeTopCursor = other.ResizeTopCursor;
		ResizeBottomCursor = other.ResizeBottomCursor;
		ResizeTopLeftCursor = other.ResizeTopLeftCursor;
		ResizeTopRightCursor = other.ResizeTopRightCursor;
		ResizeBottomLeftCursor = other.ResizeBottomLeftCursor;
		ResizeBottomRightCursor = other.ResizeBottomRightCursor;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		return OnMouseStayed(ref childReacted);
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseStayed(ref bool childReacted)
	{
		if (Widget.IsInputActive)
		{
			if (_dragEdges == Halfling.Gui.Edges.None)
			{
				Halfling.Gui.Edges dragEdges = GetDragMode(Root.UIMouseLocation);
				Cursor cursor = GetResizeCursor(dragEdges);
				if (cursor != null)
				{
					Root.Cursor = cursor;
				}
				return dragEdges != Halfling.Gui.Edges.None;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (Widget.IsInputActive)
		{
			Halfling.Gui.Edges dragEdges = GetDragMode(Root.UIMouseLocation);
			if (dragEdges != Halfling.Gui.Edges.None)
			{
				StartResize(dragEdges);
			}
		}
	}

	/// <summary>
	/// Should be called to start resizing the object.
	/// </summary>
	private void StartResize(Halfling.Gui.Edges dragEdges)
	{
		if (_dragEdges == Halfling.Gui.Edges.None && dragEdges != Halfling.Gui.Edges.None)
		{
			Widget.BeforeFrameInput += ContinueResize;
			_dragCursorStartLoc = Root.UIMouseLocation;
			_dragWidgetStartRect = GetTargetWidget().ScreenRect;
			_dragEdges = dragEdges;
			EdgeDragStarted?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Should be called to continue resizing the object.
	/// </summary>
	private void ContinueResize(object? sender, EventArgs eventArgs)
	{
		if (_dragEdges == Halfling.Gui.Edges.None)
		{
			return;
		}
		if (MouseButton.IsDown && IsActive)
		{
			Vector2 cursorDelta = Root.UIMouseLocation - _dragCursorStartLoc;
			Widget target = GetTargetWidget();
			Rect screenRect = _dragWidgetStartRect;
			GetMinMaxEdges(screenRect, out var minEdges, out var maxEdges);
			bool resizeLeft = (_dragEdges & Halfling.Gui.Edges.Left) != 0;
			bool resizeRight = (_dragEdges & Halfling.Gui.Edges.Right) != 0;
			bool resizeTop = (_dragEdges & Halfling.Gui.Edges.Top) != 0;
			bool resizeBottom = (_dragEdges & Halfling.Gui.Edges.Bottom) != 0;
			if (resizeLeft)
			{
				screenRect.Left += cursorDelta.X;
			}
			else if (resizeRight)
			{
				screenRect.Right += cursorDelta.X;
			}
			if (resizeTop)
			{
				screenRect.Top += cursorDelta.Y;
			}
			else if (resizeBottom)
			{
				screenRect.Bottom += cursorDelta.Y;
			}
			if (!ForceAspectRatio.Equals(0f))
			{
				float width = Mathx.Max(screenRect.Width, screenRect.Height * ForceAspectRatio);
				float height = Mathx.Max(screenRect.Width / ForceAspectRatio, screenRect.Height);
				if (resizeLeft)
				{
					screenRect.Left = screenRect.Right - width;
				}
				else
				{
					screenRect.Width = width;
				}
				if (resizeTop)
				{
					screenRect.Top = screenRect.Bottom - height;
				}
				else
				{
					screenRect.Height = height;
				}
			}
			if (screenRect.Left < minEdges.Left || screenRect.Left > maxEdges.Left)
			{
				float delta = Mathx.Clamp(screenRect.Left, minEdges.Left, maxEdges.Left) - screenRect.Left;
				screenRect.Left += delta;
				if (!ForceAspectRatio.Equals(0f))
				{
					if (resizeTop)
					{
						screenRect.Top += delta / ForceAspectRatio;
					}
					else
					{
						screenRect.Bottom -= delta / ForceAspectRatio;
					}
				}
			}
			if (screenRect.Right < minEdges.Right || screenRect.Right > maxEdges.Right)
			{
				float delta2 = Mathx.Clamp(screenRect.Right, minEdges.Right, maxEdges.Right) - screenRect.Right;
				screenRect.Right += delta2;
				if (!ForceAspectRatio.Equals(0f))
				{
					if (resizeTop)
					{
						screenRect.Top -= delta2 / ForceAspectRatio;
					}
					else
					{
						screenRect.Bottom += delta2 / ForceAspectRatio;
					}
				}
			}
			if (screenRect.Top < minEdges.Top || screenRect.Top > maxEdges.Top)
			{
				float delta3 = Mathx.Clamp(screenRect.Top, minEdges.Top, maxEdges.Top) - screenRect.Top;
				screenRect.Top += delta3;
				if (!ForceAspectRatio.Equals(0f))
				{
					if (resizeLeft)
					{
						screenRect.Left += delta3 * ForceAspectRatio;
					}
					else
					{
						screenRect.Right -= delta3 * ForceAspectRatio;
					}
				}
			}
			if (screenRect.Bottom < minEdges.Bottom || screenRect.Bottom > maxEdges.Bottom)
			{
				float delta4 = Mathx.Clamp(screenRect.Bottom, minEdges.Bottom, maxEdges.Bottom) - screenRect.Bottom;
				screenRect.Bottom += delta4;
				if (!ForceAspectRatio.Equals(0f))
				{
					if (resizeLeft)
					{
						screenRect.Left -= delta4 * ForceAspectRatio;
					}
					else
					{
						screenRect.Right += delta4 * ForceAspectRatio;
					}
				}
			}
			if (!screenRect.Equals(target.ScreenRect))
			{
				target.ScreenRect = screenRect;
				EdgedMoved?.Invoke(this, EventArgs.Empty);
			}
			Cursor cursor = GetResizeCursor(_dragEdges);
			if (cursor != null)
			{
				Root.Cursor = cursor;
			}
		}
		else
		{
			EndResize();
		}
	}

	/// <summary>
	/// Should be called to end resizing the object.
	/// </summary>
	private void EndResize()
	{
		if (_dragEdges != Halfling.Gui.Edges.None)
		{
			Widget.BeforeFrameInput -= ContinueResize;
			_dragEdges = Halfling.Gui.Edges.None;
			EdgeDragEnded?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Gets the target widget that should be resized.
	/// </summary>
	private Widget GetTargetWidget()
	{
		return ResizeTarget ?? Widget;
	}

	/// <summary>
	/// Given the specified cursor location, returns which edges, if any, should be dragged.
	/// </summary>
	private Halfling.Gui.Edges GetDragMode(Vector2 cursorLoc)
	{
		if (OuterRectProvider.ScreenRect.Contains(in cursorLoc))
		{
			Rect inner = InnerRectProvider.ScreenRect;
			Halfling.Gui.Edges ret = Halfling.Gui.Edges.None;
			if (cursorLoc.X < inner.Left)
			{
				ret |= Halfling.Gui.Edges.Left;
			}
			else if (cursorLoc.X >= inner.Right)
			{
				ret |= Halfling.Gui.Edges.Right;
			}
			if (cursorLoc.Y < inner.Top)
			{
				ret |= Halfling.Gui.Edges.Top;
			}
			else if (cursorLoc.Y >= inner.Bottom)
			{
				ret |= Halfling.Gui.Edges.Bottom;
			}
			return ret & AllowedEdges;
		}
		return Halfling.Gui.Edges.None;
	}

	/// <summary>
	/// Returns the appropriate resize cursor for the specified DragEdges.
	/// </summary>
	private Cursor? GetResizeCursor(Halfling.Gui.Edges dragEdges)
	{
		return dragEdges switch
		{
			Halfling.Gui.Edges.Left => ResizeLeftCursor, 
			Halfling.Gui.Edges.Right => ResizeRightCursor, 
			Halfling.Gui.Edges.Top => ResizeTopCursor, 
			Halfling.Gui.Edges.Bottom => ResizeBottomCursor, 
			Halfling.Gui.Edges.Left | Halfling.Gui.Edges.Top => ResizeTopLeftCursor, 
			Halfling.Gui.Edges.Right | Halfling.Gui.Edges.Top => ResizeTopRightCursor, 
			Halfling.Gui.Edges.Left | Halfling.Gui.Edges.Bottom => ResizeBottomLeftCursor, 
			Halfling.Gui.Edges.Right | Halfling.Gui.Edges.Bottom => ResizeBottomRightCursor, 
			_ => null, 
		};
	}

	/// <summary>
	/// Outputs the min and max values for each of the left, right, top, and bottom edges.
	/// </summary>
	private void GetMinMaxEdges(Rect curRect, out Edges minEdges, out Edges maxEdges)
	{
		minEdges = default;
		maxEdges = default;
		Rect inner = InnerRectProvider.ScreenRect;
		Rect outer = OuterRectProvider.ScreenRect;
		float borderTotalWidth = outer.Width - inner.Width;
		float borderTotalHeight = outer.Height - inner.Height;
		minEdges.Left = curRect.Right - MaxSize.X;
		maxEdges.Left = curRect.Right - Mathx.Max(MinSize.X, borderTotalWidth);
		minEdges.Right = curRect.Left + Mathx.Max(MinSize.X, borderTotalWidth);
		maxEdges.Right = curRect.Left + MaxSize.X;
		minEdges.Top = curRect.Bottom - MaxSize.Y;
		maxEdges.Top = curRect.Bottom - Mathx.Max(MinSize.Y, borderTotalHeight);
		minEdges.Bottom = curRect.Top + Mathx.Max(MinSize.Y, borderTotalHeight);
		maxEdges.Bottom = curRect.Top + MaxSize.Y;
		if (BoundsProvider != null)
		{
			Rect bounds = BoundsProvider.ScreenRect;
			minEdges = Edges.FindIntersection(minEdges, bounds) ?? ((Edges)curRect);
			maxEdges = Edges.FindIntersection(maxEdges, bounds) ?? ((Edges)curRect);
		}
	}
}
