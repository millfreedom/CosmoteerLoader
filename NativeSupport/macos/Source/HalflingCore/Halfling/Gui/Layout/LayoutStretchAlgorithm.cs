using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;

namespace Halfling.Gui.Layout;

/// <summary>
/// A layout algorithm that stretches either the width or height of the children to match the container and then arranges the children sequentially.
/// </summary>
public class LayoutStretchAlgorithm : ILayoutAlgorithm
{
	/// <summary>
	/// Specifies the direction in which the children are arranged after being stretched.
	/// Implies the dimension in which the children will be stretched.
	/// </summary>
	public enum LayoutDirection
	{
		/// <summary>
		/// The children will be stretched to match the width of the container and then arranged from the top of the container downwards.
		/// </summary>
		TopToBottom,
		/// <summary>
		/// The children will be stretched to match the width of the container and then arranged from the bottom of the container upwards.
		/// </summary>
		BottomToTop,
		/// <summary>
		/// The children will be stretched to match the height of the container and then arranged from the left of the container to the right.
		/// </summary>
		LeftToRight,
		/// <summary>
		/// The children will be stretched to match the height of the container and then arranged from the right of the container to the left.
		/// </summary>
		RightToLeft
	}

	private readonly LayoutDirection _direction;

	/// <summary>
	/// Creates a new LayoutStretchAlgorithm that arranges the children in the specified direction.
	/// </summary>
	public LayoutStretchAlgorithm(LayoutDirection layoutDirection)
	{
		_direction = layoutDirection;
	}

	/// <summary>
	/// Called to arrange the specified children.
	/// </summary>
	/// <param name="children">The children whose rects should be arranged by this algorithm.</param>
	/// <param name="containerRect">The rect in which the children should be arranged relative to their parent.</param>
	/// <param name="widgetPadding">The amount of padding that should be inserted between the children.</param>
	public void DoLayout(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding, Vector2 containerMaxSize)
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		switch (_direction)
		{
		case LayoutDirection.TopToBottom:
			DoLayoutTopToBottom(children, containerRect, widgetPadding);
			return;
		case LayoutDirection.BottomToTop:
			DoLayoutBottomToTop(children, containerRect, widgetPadding);
			return;
		case LayoutDirection.LeftToRight:
			DoLayoutLeftToRight(children, containerRect, widgetPadding);
			return;
		case LayoutDirection.RightToLeft:
			DoLayoutRightToLeft(children, containerRect, widgetPadding);
			return;
		}
		throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'.");
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child widget.
	/// </summary>
	public bool ShouldSuppressAutoWidth(Widget widget)
	{
		switch (_direction)
		{
		case LayoutDirection.TopToBottom:
		case LayoutDirection.BottomToTop:
			return true;
		case LayoutDirection.LeftToRight:
		case LayoutDirection.RightToLeft:
			return false;
		default:
			throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'.");
		}
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child widget.
	/// </summary>
	public bool ShouldSuppressAutoHeight(Widget widget)
	{
		switch (_direction)
		{
		case LayoutDirection.TopToBottom:
		case LayoutDirection.BottomToTop:
			return false;
		case LayoutDirection.LeftToRight:
		case LayoutDirection.RightToLeft:
			return true;
		default:
			throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'.");
		}
	}

	private static void DoLayoutTopToBottom(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding)
	{
		float y = containerRect.Top;
		foreach (Widget child in children.Where((Widget w) => w.IsActive))
		{
			Rect r = child.LocalRect;
			r.X = containerRect.Left;
			r.Width = containerRect.Width;
			r.Y = y;
			y += r.Height + widgetPadding.Y;
			child.LocalRect = r;
		}
	}

	private static void DoLayoutBottomToTop(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding)
	{
		float y = containerRect.Bottom;
		foreach (Widget child in children.Where((Widget w) => w.IsActive))
		{
			Rect r = child.LocalRect;
			r.X = containerRect.Left;
			r.Width = containerRect.Width;
			r.Y = y - r.Height;
			y -= r.Height + widgetPadding.Y;
			child.LocalRect = r;
		}
	}

	private static void DoLayoutLeftToRight(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding)
	{
		float x = containerRect.Left;
		foreach (Widget child in children.Where((Widget w) => w.IsActive))
		{
			Rect r = child.LocalRect;
			r.X = x;
			r.Y = containerRect.Top;
			r.Height = containerRect.Height;
			x += r.Width + widgetPadding.X;
			child.LocalRect = r;
		}
	}

	private static void DoLayoutRightToLeft(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding)
	{
		float x = containerRect.Right;
		foreach (Widget child in children.Where((Widget w) => w.IsActive))
		{
			Rect r = child.LocalRect;
			r.X = x - r.Width;
			r.Y = containerRect.Top;
			r.Height = containerRect.Height;
			x -= r.Width + widgetPadding.X;
			child.LocalRect = r;
		}
	}
}
