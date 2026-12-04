using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Controls the dragging of a Widget by the user to adjust its position.
/// Also acts as an IInputStateProvider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDragController : BaseWidgetDragController
{
	private Vector2 _dragWidgetStartLoc;

	private IRectProvider? p_boundsProvider;

	/// <summary>
	/// Gets or sets the Widget that will be moved when the user drags the attached Widget.
	/// If null, then the attached Widget will be dragged.
	/// </summary>
	public Widget? DragTarget { get; set; }

	/// <summary>
	/// Gets or sets the IRectProvider in which dragging of the Widget will be constrained.
	/// If null, then it will not be constrained to a rect.
	/// </summary>
	public IRectProvider? BoundsProvider
	{
		get
		{
			return p_boundsProvider;
		}
		set
		{
			if (value != p_boundsProvider)
			{
				if (p_boundsProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_boundsProvider, "ScreenRectChanged", OnBoundsChanged);
				}
				p_boundsProvider = value;
				if (p_boundsProvider != null)
				{
					WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_boundsProvider, "ScreenRectChanged", OnBoundsChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the DragTarget will be automatically moved to stay within bounds when the BoundsProvider's bounds changes.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MoveWhenBoundsChanged { get; set; }

	/// <summary>
	/// Creates a new WidgetDragController.
	/// </summary>
	/// <param name="dragTarget">
	/// The Widget that will be moved when the user drags the attached widget.
	/// If null, then the attached Widget will be dragged.
	/// </param>
	public WidgetDragController(Widget? dragTarget = null)
	{
		DragTarget = dragTarget;
	}

	/// <summary>
	/// Copies settings from the specified WidgetDragController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetDragController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((BaseWidgetDragController)other);
		MoveWhenBoundsChanged = other.MoveWhenBoundsChanged;
	}

	/// <summary>
	/// Called when the user has started to drag the Widget.
	/// </summary>
	protected override void OnDragStarted(Vector2 cursorStartLoc)
	{
		_dragWidgetStartLoc = GetTargetWidget().ScreenRect.Location;
	}

	/// <summary>
	/// Called as the user continues to drag the Widget.
	/// </summary>
	/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
	/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
	/// <returns>Whether the drag caused a movement.</returns>
	protected override bool OnDragContinued(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
	{
		Widget target = GetTargetWidget();
		Vector2 newLoc = _dragWidgetStartLoc + totalCursorDelta;
		Rect screenRect = target.ScreenRect;
		if (BoundsProvider != null)
		{
			Rect bounds = BoundsProvider.ScreenRect;
			newLoc.X = Mathx.Clamp(newLoc.X, bounds.Left, Mathx.Max(bounds.Right - screenRect.Width, bounds.Left));
			newLoc.Y = Mathx.Clamp(newLoc.Y, bounds.Top, Mathx.Max(bounds.Bottom - screenRect.Height, bounds.Top));
		}
		if (!newLoc.Equals(screenRect.Location))
		{
			screenRect.Location = newLoc;
			target.ScreenRect = screenRect;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the bounds have changed.
	/// </summary>
	private void OnBoundsChanged(object? sender, RectEventArgs e)
	{
		if (MoveWhenBoundsChanged)
		{
			Widget target = GetTargetWidget();
			if (target.IsActive)
			{
				Rect targetRect = target.ScreenRect;
				Rect bounds = BoundsProvider.ScreenRect;
				bounds.Width = Mathx.Max(bounds.Width - targetRect.Width, 0f);
				bounds.Height = Mathx.Max(bounds.Height - targetRect.Height, 0f);
				targetRect.Location = bounds.ClampPoint(target.Location);
				target.ScreenRect = targetRect;
			}
		}
	}

	/// <summary>
	/// Gets the target widget that should be dragged.
	/// </summary>
	private Widget GetTargetWidget()
	{
		return DragTarget ?? Widget;
	}
}
