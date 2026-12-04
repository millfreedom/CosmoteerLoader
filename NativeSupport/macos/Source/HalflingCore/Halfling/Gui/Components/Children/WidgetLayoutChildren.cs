using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Contains a list of widgets whose positions are automatically determined
/// according to a particular layout method.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetLayoutChildren<TChild> : WidgetChildren<TChild> where TChild : Widget
{
	private bool _needsLayout;

	/// <summary>
	/// Gets or sets the layout algorithm used to automatically arrange the children in the list.
	/// If null is specified, then the children will not be automatically arranged.
	/// Use the LayoutAlgorithms static class for a list of pre-defined layout algorithms.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(LayoutAlgorithms.Serializer), OverrideDeserializer = typeof(LayoutAlgorithms.Serializer))]
	public ILayoutAlgorithm? LayoutAlgorithm
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field != null)
				{
					SetNeedsLayout();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of space to leave between individual widgets when they are automatically arranged.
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
				if (LayoutAlgorithm != null)
				{
					SetNeedsLayout();
				}
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetLayoutChildren component.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle in which the children are contained.</param>
	public WidgetLayoutChildren(IRectProvider rectProvider)
		: base(rectProvider)
	{
		ClientScreenRectSizeChanged += OnClientSizeChanged;
		ClientMaxScreenSizeChanged += OnClientMaxSizeChanged;
		ChildAdded += OnChildAdded;
		ChildRemoved += OnChildRemoved;
		ChildOrderChanged += OnChildForcedLayout;
		Activated += delegate
		{
			if (LayoutAlgorithm != null)
			{
				SetNeedsLayout();
			}
		};
	}

	/// <summary>
	/// Copies settings from the specified WidgetLayoutChildren component.
	/// Does not clone or copy the actual children contained.
	/// </summary>
	public void CopySettingsFrom<T>(WidgetLayoutChildren<T> other) where T : Widget
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetChildren<T>)other);
		LayoutAlgorithm = other.LayoutAlgorithm;
		WidgetPadding = other.WidgetPadding;
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	protected override bool SuppressChildAutoWidth(Widget widget)
	{
		return LayoutAlgorithm?.ShouldSuppressAutoWidth(widget) ?? false;
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	protected override bool SuppressChildAutoHeight(Widget widget)
	{
		return LayoutAlgorithm?.ShouldSuppressAutoHeight(widget) ?? false;
	}

	private void OnClientMaxSizeChanged(object? sender, EventArgs e)
	{
		if (LayoutAlgorithm != null)
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when the size of the client area has changed.
	/// </summary>
	private void OnClientSizeChanged(object? sender, RectEventArgs e)
	{
		if (LayoutAlgorithm != null && WidgetComponent.IsSignificantChange(e.OldRect?.Size, e.NewRect?.Size))
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when a child has been added to this list.
	/// </summary>
	private void OnChildAdded(object? sender, ChildEventArgs<TChild> e)
	{
		TChild child = e.Child;
		child.LocalRectChanged += OnChildLocalRectChanged;
		child.SelfRenderingActivated += OnChildForcedLayout;
		child.SelfRenderingDeactivated += OnChildForcedLayout;
		child.IgnoreInLayoutChanged += OnChildForcedLayout;
		child.AutoSize.DesiredScreenWidthPotentiallyChanged += OnChildDesiredWidthPotentiallyChanged;
		child.AutoSize.DesiredScreenHeightPotentiallyChanged += OnChildDesiredHeightPotentiallyChanged;
		if (LayoutAlgorithm != null)
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when a child has been removed from this list.
	/// </summary>
	private void OnChildRemoved(object? sender, ChildEventArgs<TChild> e)
	{
		TChild child = e.Child;
		child.LocalRectChanged -= OnChildLocalRectChanged;
		child.SelfRenderingActivated -= OnChildForcedLayout;
		child.SelfRenderingDeactivated -= OnChildForcedLayout;
		child.IgnoreInLayoutChanged -= OnChildForcedLayout;
		child.AutoSize.DesiredScreenWidthPotentiallyChanged -= OnChildDesiredWidthPotentiallyChanged;
		child.AutoSize.DesiredScreenHeightPotentiallyChanged -= OnChildDesiredHeightPotentiallyChanged;
		if (LayoutAlgorithm != null)
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when the local rect of a child has changed.
	/// </summary>
	private void OnChildLocalRectChanged(object? sender, RectEventArgs e)
	{
		if (LayoutAlgorithm != null && WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when a child requires a new layout of all of the children to be run.
	/// </summary>
	private void OnChildForcedLayout(object? sender, EventArgs e)
	{
		if (LayoutAlgorithm != null)
		{
			SetNeedsLayout();
		}
	}

	/// <summary>
	/// Called when a child's desired width has potentially changed.
	/// </summary>
	private void OnChildDesiredWidthPotentiallyChanged(object? sender, EventArgs e)
	{
		WidgetAutoSizeController childAutoSize = (WidgetAutoSizeController)sender;
		if (childAutoSize.AutoWidthMode != AutoSizeMode.Disable)
		{
			base.InvalidateDesiredWidth();
		}
	}

	/// <summary>
	/// Called when a child's desired height has potentially changed.
	/// </summary>
	private void OnChildDesiredHeightPotentiallyChanged(object? sender, EventArgs e)
	{
		WidgetAutoSizeController childAutoSize = (WidgetAutoSizeController)sender;
		if (childAutoSize.AutoHeightMode != AutoSizeMode.Disable)
		{
			base.InvalidateDesiredHeight();
		}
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
	/// Updates the positions of all the children according to the current layout mode.
	/// </summary>
	private void OnLayout()
	{
		if (_needsLayout)
		{
			if (LayoutAlgorithm != null)
			{
				Rect containerRect = new Rect(in Vector2.Zero, ClientScreenRect.Size);
				LayoutAlgorithm.DoLayout(GetChildrenForLayout(), containerRect, WidgetPadding, ClientScreenMaxSize);
				_needsLayout = false;
				base.InvalidateDesiredWidth();
				base.InvalidateDesiredHeight();
				base.InvalidateContentsBounds();
			}
			else
			{
				_needsLayout = false;
			}
		}
	}

	/// <summary>
	/// Returns the children that should be arranged by the layout algorithm.
	/// </summary>
	private IEnumerable<Widget> GetChildrenForLayout()
	{
		using IEnumerator<TChild> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TChild child = enumerator.Current;
			if (child.IsSelfRenderingActive && !child.IgnoreInLayout)
			{
				yield return child;
			}
		}
	}

	/// <summary>
	/// Invalidates the desired width of the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected override void InvalidateDesiredWidth()
	{
		if (LayoutAlgorithm == null || !SelfActive)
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
		if (LayoutAlgorithm == null || !SelfActive)
		{
			base.InvalidateDesiredHeight();
		}
	}

	/// <summary>
	/// Invalidates the contents bounds around the children.
	/// This is virtual so that it may be suppressed in subclasses.
	/// </summary>
	protected override void InvalidateContentsBounds()
	{
		if (LayoutAlgorithm == null || !SelfActive)
		{
			base.InvalidateContentsBounds();
		}
	}

	/// <summary>
	/// Calculates and returns the total desired sizes encompassing all of the children.
	/// </summary>
	protected override Vector2 CalculateDesiredSizes()
	{
		if (LayoutAlgorithm == null)
		{
			return base.CalculateDesiredSizes();
		}
		Rect? bounds = null;
		using (IEnumerator<TChild> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				TChild child = enumerator.Current;
				if (child.IsActive)
				{
					Rect? childDesiredRect = WidgetChildren<TChild>.GetChildDesiredRect(child);
					if (childDesiredRect.HasValue)
					{
						bounds = (bounds.HasValue ? new Rect?(Rect.BoundRects(bounds.Value, childDesiredRect.Value)) : childDesiredRect);
					}
				}
			}
		}
		float boundsWidth = bounds?.Width ?? 0f;
		float boundsHeight = bounds?.Height ?? 0f;
		return new Vector2(boundsWidth + ClipPadding.Left + ClipPadding.Right + BorderPadding.Left + BorderPadding.Right, boundsHeight + ClipPadding.Top + ClipPadding.Bottom + BorderPadding.Top + BorderPadding.Bottom);
	}
}
