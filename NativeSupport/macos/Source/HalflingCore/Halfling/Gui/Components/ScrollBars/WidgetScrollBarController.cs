using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ScrollBars;

/// <summary>
/// Controls the state of up to two ScrollBars to allow the view of a Widget to be scrolled in order to view all of its contents.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetScrollBarController : WidgetComponent
{
	private bool _needsRefresh;

	private bool _needsContentsBoundsRecheck;

	private Rect _contentsBounds;

	private IContentsBoundsProvider p_contentsBoundsProvider;

	private IRectProvider p_viewRectProvider;

	/// <summary>
	/// Gets or sets the horizontal ScrollBar to be controlled by this WidgetScrollBarController.
	/// Can be set to null if there is no horizontal ScrollBar to be controlled.
	/// </summary>
	public ScrollBar? HorizontalScrollBar
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (field != null)
			{
				if (IsActive)
				{
					field.Interval = 1f / Root.UIScale;
				}
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the vertical ScrollBar to be controlled by this WidgetScrollBarController.
	/// Can be set to null if there is no vertical ScrollBar to be controlled.
	/// </summary>
	public ScrollBar? VerticalScrollBar
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (field != null)
			{
				if (IsActive)
				{
					field.Interval = 1f / Root.UIScale;
				}
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the IContentsBoundsProvider that provides the bounds around the Widget's contents.
	/// </summary>
	public IContentsBoundsProvider ContentsBoundsProvider
	{
		get
		{
			return p_contentsBoundsProvider;
		}
		[MemberNotNull("p_contentsBoundsProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_contentsBoundsProvider)
			{
				if (p_contentsBoundsProvider != null)
				{
					WeakEventHandler.Unsubscribe<IContentsBoundsProvider, EventArgs>(p_contentsBoundsProvider, "ContentsBoundsPotentiallyChanged", OnContentsBoundsPotentiallyChanged);
				}
				p_contentsBoundsProvider = value;
				WeakEventHandler.Subscribe<IContentsBoundsProvider, EventArgs>(p_contentsBoundsProvider, "ContentsBoundsPotentiallyChanged", OnContentsBoundsPotentiallyChanged);
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider that provides the actual area in which the Widget's contents may be viewed.
	/// </summary>
	public IRectProvider ViewRectProvider
	{
		get
		{
			return p_viewRectProvider;
		}
		[MemberNotNull("p_viewRectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_viewRectProvider)
			{
				if (p_viewRectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_viewRectProvider, "ScreenRectSizeChanged", OnViewSizeChanged);
				}
				p_viewRectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_viewRectProvider, "ScreenRectSizeChanged", OnViewSizeChanged);
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the circumstances under which the horizontal ScrollBar is shown.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ScrollBarShowMode ShowHorizontal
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
	/// Gets or sets the circumstances under which the vertical ScrollBar is shown.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ScrollBarShowMode ShowVertical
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
	/// Invoked after the scroll bars have been refreshed.
	/// </summary>
	public event EventHandler<EventArgs>? ScrollBarsRefreshed;

	/// <summary>
	/// Creates a new WidgetScrollBarController.
	/// </summary>
	/// <param name="horizontalScrollBar">The horizontal ScrollBar to be controlled by this WidgetScrollBarController.
	/// Can be set to null if there is no horizontal ScrollBar to be controlled.</param>
	/// <param name="verticalScrollBar">The vertical ScrollBar to be controlled by this WidgetScrollBarController.
	/// Can be set to null if there is no vertical ScrollBar to be controlled.</param>
	/// <param name="contentsBoundsProvider">The IContentsBoundsProvider that provides the bounds around the Widget's contents.</param>
	/// <param name="viewRectProvider">The IRectProvider that provides the actual area in which the Widget's contents may be viewed.</param>
	public WidgetScrollBarController(ScrollBar horizontalScrollBar, ScrollBar verticalScrollBar, IContentsBoundsProvider contentsBoundsProvider, IRectProvider viewRectProvider)
	{
		if (contentsBoundsProvider == null)
		{
			throw new ArgumentNullException("contentsBoundsProvider");
		}
		if (viewRectProvider == null)
		{
			throw new ArgumentNullException("viewRectProvider");
		}
		HorizontalScrollBar = horizontalScrollBar;
		VerticalScrollBar = verticalScrollBar;
		ContentsBoundsProvider = contentsBoundsProvider;
		ViewRectProvider = viewRectProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetScrollBarController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetScrollBarController other)
	{
		CopySettingsFrom((WidgetComponent)other);
		ShowHorizontal = other.ShowHorizontal;
		ShowVertical = other.ShowVertical;
	}

	/// <summary>
	/// Scrolls the view horizontally by the specified amount.
	/// </summary>
	/// <param name="maxDelta">The maximum of the magnitude of the specified amount to scroll.</param>
	public void ScrollHorizontal(float amount, float maxDelta = float.MaxValue, bool clampToScrollbars = true)
	{
		if (HorizontalScrollBar == null)
		{
			throw new InvalidOperationException("Cannot scroll horizontally when there is no horizontal scroll bar.");
		}
		if (amount > 0f)
		{
			float delta = Mathx.Min(amount, maxDelta);
			if (clampToScrollbars)
			{
				HorizontalScrollBar.Value = Mathx.Min(HorizontalScrollBar.Value + delta, HorizontalScrollBar.MaxValue);
			}
			else
			{
				HorizontalScrollBar.Value += delta;
			}
		}
		else
		{
			float delta2 = Mathx.Min(0f - amount, maxDelta);
			if (clampToScrollbars)
			{
				HorizontalScrollBar.Value = Mathx.Max(HorizontalScrollBar.Value - delta2, HorizontalScrollBar.MinValue);
			}
			else
			{
				HorizontalScrollBar.Value -= delta2;
			}
		}
	}

	/// <summary>
	/// Scrolls the view vertically by the specified amount.
	/// </summary>
	/// <param name="maxDelta">The maximum of the magnitude of the specified amount to scroll.</param>
	public void ScrollVertical(float amount, float maxDelta = float.MaxValue, bool clampToScrollbars = true)
	{
		if (VerticalScrollBar == null)
		{
			throw new InvalidOperationException("Cannot scroll vertically when there is no vertical scroll bar.");
		}
		if (amount > 0f)
		{
			float delta = Mathx.Min(amount, maxDelta);
			if (clampToScrollbars)
			{
				VerticalScrollBar.Value = Mathx.Min(VerticalScrollBar.Value + delta, VerticalScrollBar.MaxValue);
			}
			else
			{
				VerticalScrollBar.Value += delta;
			}
		}
		else
		{
			float delta2 = Mathx.Min(0f - amount, maxDelta);
			if (clampToScrollbars)
			{
				VerticalScrollBar.Value = Mathx.Max(VerticalScrollBar.Value - delta2, VerticalScrollBar.MinValue);
			}
			else
			{
				VerticalScrollBar.Value -= delta2;
			}
		}
	}

	/// <summary>
	/// Immediately scrolls the view so that the specified target area is within the viewport.
	/// As little scrolling as possible will be done to make the specified target within view.
	/// </summary>
	/// <param name="target">A screen-relative (including any scroll offset) target rectangle to scroll to.</param>
	/// <param name="maxDeltaX">The maximum amount that the view will be scrolled horizontally in this call.</param>
	/// <param name="maxDeltaY">The maximum amount that the view will be scrolled vertically in this call.</param>
	public void ScrollTo(Rect target, float maxDeltaX = float.MaxValue, float maxDeltaY = float.MaxValue)
	{
		Rect curViewRect = ViewRectProvider.ScreenRect;
		if (VerticalScrollBar != null)
		{
			if (curViewRect.Top > target.Top)
			{
				ScrollVertical(target.Top - curViewRect.Top, maxDeltaY, clampToScrollbars: false);
			}
			else if (curViewRect.Bottom < target.Bottom)
			{
				ScrollVertical(target.Bottom - curViewRect.Bottom, maxDeltaY, clampToScrollbars: false);
			}
		}
		if (HorizontalScrollBar != null)
		{
			if (curViewRect.Left > target.Left)
			{
				ScrollHorizontal(target.Left - curViewRect.Left, maxDeltaX, clampToScrollbars: false);
			}
			else if (curViewRect.Right < target.Right)
			{
				ScrollHorizontal(target.Right - curViewRect.Right, maxDeltaX, clampToScrollbars: false);
			}
		}
	}

	/// <summary>
	/// Immediately scrolls the view so that the specified target area is centered within the viewport.
	/// </summary>
	/// <param name="target">A screen-relative (without any scroll offset) target rectangle to center on.</param>
	/// <param name="maxDeltaX">The maximum amount that the view will be scrolled horizontally in this call.</param>
	/// <param name="maxDeltaY">The maximum amount that the view will be scrolled vertically in this call.</param>
	public void CenterOn(Rect target, float maxDeltaX = float.MaxValue, float maxDeltaY = float.MaxValue)
	{
		Vector2 curViewCenter = ViewRectProvider.ScreenRect.Center;
		Vector2 targetCenter = target.Center;
		if (VerticalScrollBar != null)
		{
			ScrollVertical(targetCenter.Y - curViewCenter.Y, maxDeltaY, clampToScrollbars: false);
		}
		if (HorizontalScrollBar != null)
		{
			ScrollHorizontal(targetCenter.X - curViewCenter.X, maxDeltaX, clampToScrollbars: false);
		}
		SetNeedsRefresh();
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		OnUIScaleChanged(Root.UIScale);
	}

	/// <summary>
	/// Called when the UI scale of the gui has changed.
	/// </summary>
	protected internal override void OnUIScaleChanged(float newScale)
	{
		if (VerticalScrollBar != null)
		{
			VerticalScrollBar.Interval = 1f / newScale;
		}
		if (HorizontalScrollBar != null)
		{
			HorizontalScrollBar.Interval = 1f / newScale;
		}
	}

	/// <summary>
	/// Called when the bounds around the Widget's contents has changed.
	/// </summary>
	private void OnContentsBoundsPotentiallyChanged(object? sender, EventArgs e)
	{
		SetNeedsContentsBoundsRecheck();
	}

	/// <summary>
	/// Causes the contents bounds to be re-checked before the next gui input or draw, which may result in the scroll bars being refreshed.
	/// </summary>
	private void SetNeedsContentsBoundsRecheck()
	{
		if (!_needsContentsBoundsRecheck && !_needsRefresh)
		{
			_needsContentsBoundsRecheck = true;
			AddOneTimePreGuiInputOrDrawCallback(OnContentsBoundsRecheck, onlyWhenActive: true, 300);
		}
	}

	/// <summary>
	/// Re-checks the contents bounds and sets a refresh if necessary.
	/// </summary>
	private void OnContentsBoundsRecheck()
	{
		if (!_needsContentsBoundsRecheck)
		{
			return;
		}
		if (!_needsRefresh)
		{
			Rect newBounds = GetCurrentContentsBounds();
			if (WidgetComponent.IsSignificantChange(_contentsBounds, newBounds))
			{
				_contentsBounds = newBounds;
				SetNeedsRefresh();
			}
		}
		_needsContentsBoundsRecheck = false;
	}

	/// <summary>
	/// Called when the size of the Widget's view has changed.
	/// </summary>
	private void OnViewSizeChanged(object? sender, RectEventArgs e)
	{
		if (WidgetComponent.IsSignificantChange(e.OldRect?.Size, e.NewRect?.Size))
		{
			SetNeedsRefresh();
		}
	}

	/// <summary>
	/// Causes the render list to be refreshed before the next gui input or draw.
	/// </summary>
	private void SetNeedsRefresh()
	{
		if (!_needsRefresh)
		{
			_needsRefresh = true;
			AddOneTimePreGuiInputOrDrawCallback(OnRefreshStep1, onlyWhenActive: true, 400);
		}
	}

	/// <summary>
	/// Step 1 of refreshing the state of the scroll bars.
	/// </summary>
	private void OnRefreshStep1()
	{
		if (HorizontalScrollBar != null)
		{
			HorizontalScrollBar.SelfActive = ShowHorizontal == ScrollBarShowMode.Always;
		}
		if (VerticalScrollBar != null)
		{
			VerticalScrollBar.SelfActive = ShowVertical == ScrollBarShowMode.Always;
		}
		AddOneTimePreGuiInputOrDrawCallback(OnRefreshStep2, onlyWhenActive: true, 400);
	}

	/// <summary>
	/// Step 2 of refreshing the state of the scroll bars.
	/// </summary>
	private void OnRefreshStep2()
	{
		_contentsBounds = GetCurrentContentsBounds();
		Vector2 viewSize = ViewRectProvider.ScreenRect.Size;
		viewSize.X = Mathx.Ceiling(viewSize.X);
		viewSize.Y = Mathx.Ceiling(viewSize.Y);
		bool needsAnotherRefresh = false;
		if (HorizontalScrollBar != null && ShowHorizontal != ScrollBarShowMode.Never)
		{
			bool wasShown = HorizontalScrollBar.SelfActive;
			if (_contentsBounds.Left < 0f || _contentsBounds.Right > viewSize.X)
			{
				HorizontalScrollBar.MinValue = Mathx.Min(_contentsBounds.Left, 0f);
				HorizontalScrollBar.MaxValue = Mathx.Max(_contentsBounds.Right - viewSize.X, 0f);
				HorizontalScrollBar.ClampValue();
				HorizontalScrollBar.Paddle.RectController.PaddleValueSize = viewSize.X;
				HorizontalScrollBar.PageSize = viewSize.X;
				HorizontalScrollBar.SelfInputActive = true;
				HorizontalScrollBar.SelfActive = true;
			}
			else if (ShowHorizontal == ScrollBarShowMode.Always)
			{
				HorizontalScrollBar.MinValue = 0f;
				HorizontalScrollBar.MaxValue = 0f;
				HorizontalScrollBar.Value = 0f;
				HorizontalScrollBar.Paddle.RectController.PaddleValueSize = 1f;
				HorizontalScrollBar.SelfInputActive = false;
				HorizontalScrollBar.SelfActive = true;
			}
			else
			{
				HorizontalScrollBar.MinValue = 0f;
				HorizontalScrollBar.MaxValue = 0f;
				HorizontalScrollBar.Value = 0f;
				HorizontalScrollBar.SelfActive = false;
			}
			if (HorizontalScrollBar.SelfActive != wasShown)
			{
				needsAnotherRefresh = true;
			}
		}
		if (VerticalScrollBar != null && ShowVertical != ScrollBarShowMode.Never)
		{
			bool wasShown2 = VerticalScrollBar.SelfActive;
			if (_contentsBounds.Top < 0f || _contentsBounds.Bottom > viewSize.Y)
			{
				VerticalScrollBar.MinValue = Mathx.Min(_contentsBounds.Top, 0f);
				VerticalScrollBar.MaxValue = Mathx.Max(_contentsBounds.Bottom - viewSize.Y, 0f);
				VerticalScrollBar.ClampValue();
				VerticalScrollBar.Paddle.RectController.PaddleValueSize = viewSize.Y;
				VerticalScrollBar.PageSize = viewSize.Y;
				VerticalScrollBar.SelfInputActive = true;
				VerticalScrollBar.SelfActive = true;
			}
			else if (ShowVertical == ScrollBarShowMode.Always)
			{
				VerticalScrollBar.MinValue = 0f;
				VerticalScrollBar.MaxValue = 0f;
				VerticalScrollBar.Value = 0f;
				VerticalScrollBar.Paddle.RectController.PaddleValueSize = 1f;
				VerticalScrollBar.SelfInputActive = false;
				VerticalScrollBar.SelfActive = true;
			}
			else
			{
				VerticalScrollBar.MinValue = 0f;
				VerticalScrollBar.MaxValue = 0f;
				VerticalScrollBar.Value = 0f;
				VerticalScrollBar.SelfActive = false;
			}
			if (VerticalScrollBar.SelfActive != wasShown2)
			{
				needsAnotherRefresh = true;
			}
		}
		if (needsAnotherRefresh)
		{
			AddOneTimePreGuiInputOrDrawCallback(OnRefreshStep2, onlyWhenActive: true, 400);
			return;
		}
		_needsRefresh = false;
		ScrollBarsRefreshed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns the current local bounds.
	/// </summary>
	private Rect GetCurrentContentsBounds()
	{
		Rect bounds = Rect.BoundRects(ContentsBoundsProvider.ContentsBounds, in Rect.Zero);
		return Rect.FromEdges(Mathx.Round(bounds.Left), Mathx.Round(bounds.Top), Mathx.Round(bounds.Right), Mathx.Round(bounds.Bottom));
	}
}
