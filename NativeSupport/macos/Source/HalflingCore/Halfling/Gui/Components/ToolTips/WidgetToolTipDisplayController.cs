using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.ToolTips;

/// <summary>
/// Implements the IToolTipDisplay interface by setting the text and, optionally, the position and active state of a widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetToolTipDisplayController : WidgetComponent, IToolTipDisplay
{
	private IToolTipSource? _queuedSource;

	private Time _queuedSourceTime;

	private IToolTipTextUpdater p_textUpdater;

	public IToolTipSource? CurrentSource { get; private set; }

	/// <summary>
	/// The object that handles updating tooltip text from a source.
	/// </summary>
	public IToolTipTextUpdater TextUpdater
	{
		get
		{
			return p_textUpdater;
		}
		[MemberNotNull("p_textUpdater")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_textUpdater)
			{
				p_textUpdater = value;
				Refresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the text on the widget will be set to an empty string when the tool tip source is cleared.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ClearTextWhenSourceCleared
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Refresh();
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets whether the attached widget's SelfActive property will be toggled such that the widget is only
	/// active when there is a tool tip source set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ToggleWidgetActive
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Refresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the location and (if MatchWidth or MatchHeight are set) size of the attached widget will be automatically set by this WidgetToolTipDisplayController.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoPosition
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					Refresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the attached widget will be automatically raised to the top of its parent when shown.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AutoRaise
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					Refresh();
				}
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets the corner of the tool tip source to which the attached widget's ToolTipCorner will be aligned.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Corner SourceCorner
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Refresh();
			}
		}
	} = Corner.TopRight;

	/// <summary>
	/// When AutoPosition is true, gets or sets the corner of the attached widget that will be aligned with tool tip source's SourceCorner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Corner ToolTipCorner
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Refresh();
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets the offset to apply to the position of the attached widget once it is aligned with the tool tip source.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 PositionOffset
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				Refresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of horizontal space that is preferred when positioning the attached widget. If the amount of space available
	/// is less than this value, then the widget may be located on the opposite side of the tool tip source if there is more space there.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float PreferredHorizontalSpace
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
	/// Gets or sets the amount of vertical space that is preferred when positioning the attached widget. If the amount of space available
	/// is less than this value, then the widget may be located on the opposite side of the tool tip source if there is more space there.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float PreferredVerticalSpace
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
	/// When AutoPosition is true, gets or sets whether the width of the attached widget will be modified to match the width of the tool tip source.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MatchWidth
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					Refresh();
				}
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets whether the height of the attached widget will be modified to match the height of the tool tip source.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MatchHeight
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					Refresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the object that provides the amount of time that showing a tool tip will be delayed.
	/// If null, the tool tip will not be delayed.
	/// This property *will* be copied by the CopySettingsFrom() method.
	/// </summary>
	public IValueProvider<Time>? DelayProvider { get; set; }

	/// <summary>
	/// Gets or sets the amount of time that showing a tool tip will be delayed.
	/// This property will implicitly get or set the DelayProvider property.
	/// This property *will* be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time Delay
	{
		get
		{
			return DelayProvider?.Value ?? ((Time)0f);
		}
		set
		{
			if (!(DelayProvider is SimpleValueProvider<Time>) || !value.Equals(Delay))
			{
				DelayProvider = ((value > 0f) ? new SimpleValueProvider<Time>(value, null) : null);
			}
		}
	}

	/// <summary>
	/// Invoked when a tool tip is displayed. This event will be invoked even if the tool tip switches directly from one Widget to another.
	/// </summary>
	public event EventHandler<EventArgs>? ToolTipDisplayed;

	/// <summary>
	/// Invoked when the tool tip is cleared. This event will not be invoked if the tool tip switches directly from one Widget to another.
	/// </summary>
	public event EventHandler<EventArgs>? ToolTipCleared;

	/// <summary>
	/// Creates a new WidgetToolTipDisplayController.
	/// </summary>
	/// <param name="textUpdater">The object that handles updating the tooltip's text from a source.</param>
	public WidgetToolTipDisplayController(IToolTipTextUpdater textUpdater)
	{
		ArgumentNullException.ThrowIfNull(textUpdater, "textUpdater");
		TextUpdater = textUpdater;
	}

	/// <summary>
	/// Copies settings from the specified WidgetToolTipDisplayController.
	/// </summary>
	public void CopySettingsFrom(WidgetToolTipDisplayController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		ClearTextWhenSourceCleared = other.ClearTextWhenSourceCleared;
		ToggleWidgetActive = other.ToggleWidgetActive;
		AutoPosition = other.AutoPosition;
		AutoRaise = other.AutoRaise;
		SourceCorner = other.SourceCorner;
		ToolTipCorner = other.ToolTipCorner;
		PositionOffset = other.PositionOffset;
		PreferredHorizontalSpace = other.PreferredHorizontalSpace;
		PreferredVerticalSpace = other.PreferredVerticalSpace;
		MatchWidth = other.MatchWidth;
		MatchHeight = other.MatchHeight;
		DelayProvider = other.DelayProvider;
	}

	/// <summary>
	/// Sets the source of the tool tip text and position to the specified object.
	/// </summary>
	public async void SetToolTipSource(IToolTipSource source)
	{
		if (source == CurrentSource)
		{
			return;
		}
		_queuedSource = source;
		Time queuedTime = (_queuedSourceTime = App.Clock.Time);
		Time delay = Delay;
		if (delay > 0f)
		{
			await App.Clock.UntilElapsed(delay);
		}
		if (_queuedSource == source && queuedTime.Equals(_queuedSourceTime))
		{
			_queuedSource = null;
			if (CurrentSource != null)
			{
				UnregisterSource();
			}
			CurrentSource = source;
			CurrentSource.OnAboutToBeDisplayed();
			if (CurrentSource != null)
			{
				RegisterSource();
			}
			Refresh();
			ToolTipDisplayed?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Clears the tool tip source, but only if the current source matches the specified object.
	/// </summary>
	public void ClearToolTipSource(IToolTipSource currentSource)
	{
		if (currentSource == null)
		{
			throw new ArgumentNullException("currentSource");
		}
		if (currentSource == CurrentSource)
		{
			UnregisterSource();
			CurrentSource = null;
			ToolTipCleared?.Invoke(this, EventArgs.Empty);
			Refresh();
		}
		if (currentSource == _queuedSource)
		{
			_queuedSource = null;
		}
	}

	public void ForceRefresh()
	{
		Refresh();
	}

	/// <summary>
	/// Registers event handlers for the current tool tip source.
	/// </summary>
	private void RegisterSource()
	{
		CurrentSource.TextProvider.TextChanged += OnSourceTextChanged;
		CurrentSource.RectProvider.ScreenRectChanged += OnSourceRectChanged;
	}

	/// <summary>
	/// Unregisters event handlers for the current tool tip source.
	/// </summary>
	private void UnregisterSource()
	{
		CurrentSource.TextProvider.TextChanged -= OnSourceTextChanged;
		CurrentSource.RectProvider.ScreenRectChanged -= OnSourceRectChanged;
	}

	/// <summary>
	/// Called when the text of the current tool tip source has changed.
	/// </summary>
	private void OnSourceTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		Refresh();
	}

	/// <summary>
	/// Called when the screen rect of the current tool tip source has changed.
	/// </summary>
	private void OnSourceRectChanged(object? sender, RectEventArgs e)
	{
		Reposition();
	}

	/// <summary>
	/// Refreshes the text, position, and active state based on the current tool tip source.
	/// </summary>
	private void Refresh()
	{
		if (!SelfActive && Widget != null)
		{
			return;
		}
		if (CurrentSource != null)
		{
			if (ToggleWidgetActive && Widget != null)
			{
				Widget.SelfActive = true;
			}
			if (IsActive)
			{
				TextUpdater.UpdateToolTipText(CurrentSource);
				RaiseToFront();
				Reposition();
			}
		}
		else
		{
			if (IsActive && ClearTextWhenSourceCleared)
			{
				TextUpdater.ClearToolTipText();
			}
			if (ToggleWidgetActive && Widget != null)
			{
				Widget.SelfActive = false;
			}
		}
	}

	/// <summary>
	/// Raises the attached widget to the top of its parent.
	/// </summary>
	private void RaiseToFront()
	{
		if (Widget?.Parent is IChildRaiseable raiseable)
		{
			raiseable.RaiseToFront(Widget);
		}
	}

	/// <summary>
	/// Repositions the attached widget according to the tool tip source's location.
	/// </summary>
	private void Reposition()
	{
		if (CurrentSource == null || !IsActive || !AutoPosition)
		{
			return;
		}
		Rect rect = Widget.ScreenRect;
		Rect sourceRect = CurrentSource.RectProvider.ScreenRect;
		if (MatchWidth)
		{
			rect.Width = sourceRect.Width;
		}
		if (MatchHeight)
		{
			rect.Height = sourceRect.Height;
		}
		Corner sourceCorner = SourceCorner;
		Corner toolTipCorner = ToolTipCorner;
		Vector2 offset = PositionOffset;
		if (!MatchWidth)
		{
			MeasureHorizontalSpace(out var hAmount, out var hOppositeAmount);
			if (hAmount < GetPreferredHorizontalSpace() && hAmount < hOppositeAmount)
			{
				sourceCorner = FlipHorizontal(sourceCorner);
				toolTipCorner = FlipHorizontal(toolTipCorner);
				offset.X = 0f - offset.X;
			}
		}
		if (!MatchHeight)
		{
			MeasureVerticalSpace(out var vAmount, out var vOppositeAmount);
			if (vAmount < GetPreferredVerticalSpace() && vAmount < vOppositeAmount)
			{
				sourceCorner = FlipVertical(sourceCorner);
				toolTipCorner = FlipVertical(toolTipCorner);
				offset.Y = 0f - offset.Y;
			}
		}
		Vector2 sourceCornerLoc = GetCornerLocation(CurrentSource.RectProvider, sourceCorner) + offset;
		Rect bounds = Root.RectProvider.ScreenRect;
		float desiredWidth = ((Widget.AutoSize.AutoWidthMode != AutoSizeMode.Disable) ? Widget.AutoSize.DesiredScreenWidth : rect.Width);
		float desiredHeight = ((Widget.AutoSize.AutoHeightMode != AutoSizeMode.Disable) ? Widget.AutoSize.DesiredScreenHeight : rect.Height);
		switch (toolTipCorner)
		{
		case Corner.TopLeft:
			rect.X = _ClampLeft();
			rect.Y = _ClampTop();
			Widget.AutoSize.Anchor = new Vector2(0f, 0f);
			break;
		case Corner.BottomLeft:
			rect.X = _ClampLeft();
			rect.Y = _ClampBottom() - desiredHeight;
			rect.Height = desiredHeight;
			Widget.AutoSize.Anchor = new Vector2(0f, 1f);
			break;
		case Corner.TopRight:
			rect.X = _ClampRight() - desiredWidth;
			rect.Width = desiredWidth;
			rect.Y = _ClampTop();
			Widget.AutoSize.Anchor = new Vector2(1f, 0f);
			break;
		case Corner.BottomRight:
			rect.X = _ClampRight() - desiredWidth;
			rect.Width = desiredWidth;
			rect.Y = _ClampBottom() - desiredHeight;
			rect.Height = desiredHeight;
			Widget.AutoSize.Anchor = new Vector2(1f, 1f);
			break;
		default:
			throw new NotSupportedException($"Unknown Corner '{toolTipCorner}'.");
		}
		Widget.ScreenRect = rect;
		float _ClampBottom()
		{
			if (CurrentSource.BoundingEdges.HasFlag(Edges.Bottom))
			{
				bounds.Bottom = Mathx.Min(bounds.Bottom, sourceCornerLoc.Y);
			}
			float y = Mathx.Max(sourceCornerLoc.Y, bounds.Top + desiredHeight);
			return Mathx.Min(y, bounds.Bottom);
		}
		float _ClampLeft()
		{
			if (CurrentSource.BoundingEdges.HasFlag(Edges.Left))
			{
				bounds.Left = Mathx.Max(bounds.Left, sourceCornerLoc.X);
			}
			float x = Mathx.Min(sourceCornerLoc.X, bounds.Right - desiredWidth);
			return Mathx.Max(x, bounds.Left);
		}
		float _ClampRight()
		{
			if (CurrentSource.BoundingEdges.HasFlag(Edges.Right))
			{
				bounds.Right = Mathx.Min(bounds.Right, sourceCornerLoc.X);
			}
			float x = Mathx.Max(sourceCornerLoc.X, bounds.Left + desiredWidth);
			return Mathx.Min(x, bounds.Right);
		}
		float _ClampTop()
		{
			if (CurrentSource.BoundingEdges.HasFlag(Edges.Top))
			{
				bounds.Top = Mathx.Max(bounds.Top, sourceCornerLoc.Y);
			}
			float y = Mathx.Min(sourceCornerLoc.Y, bounds.Bottom - desiredHeight);
			return Mathx.Max(y, bounds.Top);
		}
	}

	/// <summary>
	/// Returns the amount of horizontal space that we would prefer to have in order to show the attached widget.
	/// </summary>
	private float GetPreferredHorizontalSpace()
	{
		float targetWidth = ((Widget.AutoSize.AutoWidthMode != AutoSizeMode.Disable) ? Widget.AutoSize.DesiredScreenWidth : Widget.ScreenRect.Width);
		return Mathx.Min(PreferredHorizontalSpace, targetWidth);
	}

	/// <summary>
	/// Returns the amount of vertical space that we would prefer to have in order to show the attached widget.
	/// </summary>
	private float GetPreferredVerticalSpace()
	{
		float targetHeight = ((Widget.AutoSize.AutoHeightMode != AutoSizeMode.Disable) ? Widget.AutoSize.DesiredScreenHeight : Widget.ScreenRect.Height);
		return Mathx.Min(PreferredVerticalSpace, targetHeight);
	}

	/// <summary>
	/// Outputs the amount of horizontal space available given current settings as well as the amount of space
	/// that would be available on the opposite side if the corner was flipped.
	/// </summary>
	private void MeasureHorizontalSpace(out float amount, out float oppositeAmount)
	{
		Vector2 sourceCornerLoc = GetCornerLocation(CurrentSource.RectProvider, SourceCorner);
		Vector2 oppositeCornerLoc = GetCornerLocation(CurrentSource.RectProvider, FlipHorizontal(SourceCorner));
		Rect bounds = Widget.Parent.RectProvider.ScreenRect;
		switch (ToolTipCorner)
		{
		case Corner.TopLeft:
		case Corner.BottomLeft:
			amount = bounds.Right - sourceCornerLoc.X;
			oppositeAmount = oppositeCornerLoc.X - bounds.Left;
			break;
		case Corner.TopRight:
		case Corner.BottomRight:
			amount = sourceCornerLoc.X - bounds.Left;
			oppositeAmount = bounds.Right - oppositeCornerLoc.X;
			break;
		default:
			throw new NotSupportedException($"Unknown TargetCorner '{ToolTipCorner}'.");
		}
	}

	/// <summary>
	/// Outputs the amount of vertical space available given current settings as well as the amount of space
	/// that would be available on the opposite side if the corner was flipped.
	/// </summary>
	private void MeasureVerticalSpace(out float amount, out float oppositeAmount)
	{
		Vector2 sourceCornerLoc = GetCornerLocation(CurrentSource.RectProvider, SourceCorner);
		Vector2 oppositeCornerLoc = GetCornerLocation(CurrentSource.RectProvider, FlipVertical(SourceCorner));
		Rect bounds = Widget.Parent.RectProvider.ScreenRect;
		switch (ToolTipCorner)
		{
		case Corner.TopLeft:
		case Corner.TopRight:
			amount = bounds.Bottom - sourceCornerLoc.Y;
			oppositeAmount = oppositeCornerLoc.Y - bounds.Top;
			break;
		case Corner.BottomLeft:
		case Corner.BottomRight:
			amount = sourceCornerLoc.Y - bounds.Top;
			oppositeAmount = bounds.Bottom - oppositeCornerLoc.Y;
			break;
		default:
			throw new NotSupportedException($"Unknown TargetCorner '{ToolTipCorner}'.");
		}
	}

	/// <summary>
	/// Returns the location of the specified corner on the specified Widget.
	/// </summary>
	private static Vector2 GetCornerLocation(IRectProvider rectProvider, Corner corner)
	{
		return corner switch
		{
			Corner.TopLeft => rectProvider.ScreenRect.TopLeftCorner, 
			Corner.TopRight => rectProvider.ScreenRect.TopRightCorner, 
			Corner.BottomLeft => rectProvider.ScreenRect.BottomLeftCorner, 
			Corner.BottomRight => rectProvider.ScreenRect.BottomRightCorner, 
			_ => throw new NotSupportedException($"Unknown Corner '{corner}'."), 
		};
	}

	/// <summary>
	/// Flips the specified corner horizontally and returns the result.
	/// </summary>
	private static Corner FlipHorizontal(Corner corner)
	{
		return corner switch
		{
			Corner.TopLeft => Corner.TopRight, 
			Corner.TopRight => Corner.TopLeft, 
			Corner.BottomLeft => Corner.BottomRight, 
			Corner.BottomRight => Corner.BottomLeft, 
			_ => throw new NotSupportedException($"Unknown Corner '{corner}'."), 
		};
	}

	/// <summary>
	/// Flips the specified corner vertically and returns the result.
	/// </summary>
	private static Corner FlipVertical(Corner corner)
	{
		return corner switch
		{
			Corner.TopLeft => Corner.BottomLeft, 
			Corner.TopRight => Corner.BottomRight, 
			Corner.BottomLeft => Corner.TopLeft, 
			Corner.BottomRight => Corner.TopRight, 
			_ => throw new NotSupportedException($"Unknown Corner '{corner}'."), 
		};
	}
}
