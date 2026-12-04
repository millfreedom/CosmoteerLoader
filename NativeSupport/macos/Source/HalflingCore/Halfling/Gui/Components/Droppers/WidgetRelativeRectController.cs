using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Droppers;

/// <summary>
/// Automatically positions the attached widget relative to the rectangle provided by an IRectProvider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetRelativeRectController : WidgetComponent
{
	private bool _refreshingRect;

	private bool _needsRefresh;

	private IRectProvider? p_sourceRectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider that provides the rectangle relative to which the attached widget will be positioned.
	/// </summary>
	public IRectProvider? SourceRectProvider
	{
		get
		{
			return p_sourceRectProvider;
		}
		set
		{
			if (value != p_sourceRectProvider)
			{
				if (p_sourceRectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_sourceRectProvider, "ScreenRectChanged", OnSourceRectChanged);
				}
				p_sourceRectProvider = value;
				if (p_sourceRectProvider != null)
				{
					WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_sourceRectProvider, "ScreenRectChanged", OnSourceRectChanged);
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the attached widget's auto-size bounds will be automatically restricted to its parent's boundaries.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool RestrictAutoSizeBounds
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets the corner of the source rect to which the attached widget's TargetCorner will be aligned.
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
				SetNeedsRefresh();
			}
		}
	} = Corner.BottomLeft;

	/// <summary>
	/// When AutoPosition is true, gets or sets the corner of the attached Widget that will be aligned with the source rect's SourceCorner.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Corner TargetCorner
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets the offset to apply to the position of the attached widget once it is aligned with the source rect.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of horizontal space that is preferred when positioning the attached widget. If the amount of space available
	/// is less than this value, then the target may be located on the opposite side of the source rect if there is more space there.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of vertical space that is preferred when the positioning the attached widget. If the amount of space available
	/// is less than this value, then the target may be located on the opposite side of the source rect if there is more space there.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets whether the width of the attached widget will be modified to match the width of the source rect.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// When AutoPosition is true, gets or sets whether the height of the attached widget wwill be modified to match the height of the source rect.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetRelativeRectController that positions an attached widget relative to the specified IRectProvider.
	/// </summary>
	public WidgetRelativeRectController(IRectProvider sourceRectProvider)
	{
		SourceRectProvider = sourceRectProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetRelativeRectController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetRelativeRectController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		RestrictAutoSizeBounds = other.RestrictAutoSizeBounds;
		SourceCorner = other.SourceCorner;
		TargetCorner = other.TargetCorner;
		PositionOffset = other.PositionOffset;
		PreferredHorizontalSpace = other.PreferredHorizontalSpace;
		PreferredVerticalSpace = other.PreferredVerticalSpace;
		MatchWidth = other.MatchWidth;
		MatchHeight = other.MatchHeight;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.ScreenRectChanged += OnWidgetScreenRectChanged;
		SetNeedsRefresh();
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.ScreenRectChanged -= OnWidgetScreenRectChanged;
	}

	/// <summary>
	/// Called when the Widget's ScreenRect property has changed so that we can force it back to match the provided ScreenRect.
	/// </summary>
	private void OnWidgetScreenRectChanged(object? sender, RectEventArgs e)
	{
		if (!_refreshingRect && WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			SetNeedsRefresh();
		}
	}

	/// <summary>
	/// Called when the rect provided by the IRectProvider has changed.
	/// </summary>
	private void OnSourceRectChanged(object? sender, RectEventArgs e)
	{
		if (WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			SetNeedsRefresh();
		}
	}

	/// <summary>
	/// Causes the rect to be refreshed before the next gui input or draw operation.
	/// </summary>
	private void SetNeedsRefresh()
	{
		if (!_needsRefresh && IsActive && SourceRectProvider != null)
		{
			_needsRefresh = true;
			AddOneTimePreGuiInputOrDrawCallback(RefreshRect, onlyWhenActive: true);
		}
	}

	/// <summary>
	/// Refreshes the attached widget's screen rect to align with the specified rect.
	/// </summary>
	private void RefreshRect()
	{
		if (!_needsRefresh || !IsActive || SourceRectProvider == null)
		{
			return;
		}
		_refreshingRect = true;
		Rect sourceRect = SourceRectProvider.ScreenRect;
		Rect targetRect = Widget.ScreenRect;
		if (MatchWidth)
		{
			targetRect.Width = sourceRect.Width;
		}
		if (MatchHeight)
		{
			targetRect.Height = sourceRect.Height;
		}
		Corner overrideSourceCorner = SourceCorner;
		Corner overrideTargetCorner = TargetCorner;
		Vector2 overrideOffset = PositionOffset;
		if (RestrictAutoSizeBounds && Widget.Parent != null)
		{
			if (!MatchWidth)
			{
				MeasureHorizontalSpace(sourceRect, out var hAmount, out var hOppositeAmount);
				if (hAmount < GetPreferredHorizontalSpace() && hAmount < hOppositeAmount)
				{
					overrideSourceCorner = FlipHorizontal(overrideSourceCorner);
					overrideTargetCorner = FlipHorizontal(overrideTargetCorner);
					overrideOffset.X = 0f - overrideOffset.X;
				}
			}
			if (!MatchHeight)
			{
				MeasureVerticalSpace(sourceRect, out var vAmount, out var vOppositeAmount);
				if (vAmount < GetPreferredVerticalSpace() && vAmount < vOppositeAmount)
				{
					overrideSourceCorner = FlipVertical(overrideSourceCorner);
					overrideTargetCorner = FlipVertical(overrideTargetCorner);
					overrideOffset.Y = 0f - overrideOffset.Y;
				}
			}
		}
		Vector2 sourceCornerLoc = GetCornerLocation(sourceRect, overrideSourceCorner);
		switch (overrideTargetCorner)
		{
		case Corner.TopLeft:
			targetRect.X = sourceCornerLoc.X;
			targetRect.Y = sourceCornerLoc.Y;
			Widget.AutoSize.Anchor = new Vector2(0f, 0f);
			break;
		case Corner.BottomLeft:
			targetRect.X = sourceCornerLoc.X;
			targetRect.Y = sourceCornerLoc.Y - targetRect.Height;
			Widget.AutoSize.Anchor = new Vector2(0f, 1f);
			break;
		case Corner.TopRight:
			targetRect.X = sourceCornerLoc.X - targetRect.Width;
			targetRect.Y = sourceCornerLoc.Y;
			Widget.AutoSize.Anchor = new Vector2(1f, 0f);
			break;
		case Corner.BottomRight:
			targetRect.X = sourceCornerLoc.X - targetRect.Width;
			targetRect.Y = sourceCornerLoc.Y - targetRect.Height;
			Widget.AutoSize.Anchor = new Vector2(1f, 1f);
			break;
		default:
			throw new NotSupportedException($"Unknown Corner '{overrideTargetCorner}'.");
		}
		if (RestrictAutoSizeBounds && Widget.Parent != null)
		{
			Widget.AutoSize.Bounds = Widget.Parent.RectProvider;
		}
		targetRect.Location += overrideOffset;
		Widget.ScreenRect = targetRect;
		_refreshingRect = false;
		_needsRefresh = false;
	}

	/// <summary>
	/// Returns the amount of horizontal space that we would prefer to have in order to show the drop target.
	/// </summary>
	private float GetPreferredHorizontalSpace()
	{
		float targetWidth = ((Widget.AutoSize.AutoWidthMode != AutoSizeMode.Disable) ? Widget.AutoSize.DesiredScreenWidth : Widget.ScreenRect.Width);
		return Mathx.Min(PreferredHorizontalSpace, targetWidth);
	}

	/// <summary>
	/// Returns the amount of vertical space that we would prefer to have in order to show the drop target.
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
	private void MeasureHorizontalSpace(Rect sourceRect, out float amount, out float oppositeAmount)
	{
		Vector2 sourceCornerLoc = GetCornerLocation(sourceRect, SourceCorner);
		Vector2 oppositeCornerLoc = GetCornerLocation(sourceRect, FlipHorizontal(SourceCorner));
		Rect bounds = Widget.Parent.RectProvider.ScreenRect;
		switch (TargetCorner)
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
			throw new NotSupportedException($"Unknown TargetCorner '{TargetCorner}'.");
		}
	}

	/// <summary>
	/// Outputs the amount of vertical space available given current settings as well as the amount of space
	/// that would be available on the opposite side if the corner was flipped.
	/// </summary>
	private void MeasureVerticalSpace(Rect sourceRect, out float amount, out float oppositeAmount)
	{
		Vector2 sourceCornerLoc = GetCornerLocation(sourceRect, SourceCorner);
		Vector2 oppositeCornerLoc = GetCornerLocation(sourceRect, FlipVertical(SourceCorner));
		Rect bounds = Widget.Parent.RectProvider.ScreenRect;
		switch (TargetCorner)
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
			throw new NotSupportedException($"Unknown TargetCorner '{TargetCorner}'.");
		}
	}

	/// <summary>
	/// Returns the location of the specified corner on the specified rect.
	/// </summary>
	private static Vector2 GetCornerLocation(Rect rect, Corner corner)
	{
		return corner switch
		{
			Corner.TopLeft => rect.TopLeftCorner, 
			Corner.TopRight => rect.TopRightCorner, 
			Corner.BottomLeft => rect.BottomLeftCorner, 
			Corner.BottomRight => rect.BottomRightCorner, 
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
