using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;

namespace Halfling.Gui.Layout;

/// <summary>
/// A layout algorithm that starts in one corner of the container and then arranges children either horizontally or vertically,
/// optionally wrapping to another row or column when the edge of the container is reached.
/// </summary>
public class LayoutTileAlgorithm : ILayoutAlgorithm
{
	/// <summary>
	/// Specifies the starting location and direction in which the children will be arranged.
	/// </summary>
	public enum LayoutDirection
	{
		/// <summary>
		/// The children will be tiled starting at the top-left and expanding across before expanding down.
		/// </summary>
		TopLeftHorizontal,
		/// <summary>
		/// The children will be tiled starting at the top-left and expanding down before expanding right.
		/// </summary>
		TopLeftVertical,
		/// <summary>
		/// The children will be tiled starting at the top-right and expanding across before expanding down.
		/// </summary>
		TopRightHorizontal,
		/// <summary>
		/// The children will be tiled starting at the top-right and expanding down before expanding left.
		/// </summary>
		TopRightVertical,
		/// <summary>
		/// The children will be tiled starting at the bottom-left and expanding across before expanding up.
		/// </summary>
		BottomLeftHorizontal,
		/// <summary>
		/// The children will be tiled starting at the bottom-left and expanding down before expanding right.
		/// </summary>
		BottomLeftVertical,
		/// <summary>
		/// The children will be tiled starting at the bottom-right and expanding across before expanding up.
		/// </summary>
		BottomRightHorizontal,
		/// <summary>
		/// The children will be tiled starting at the bottom-right and expanding down before expanding left.
		/// </summary>
		BottomRightVertical
	}

	private readonly LayoutDirection _direction;

	private readonly bool _wrap;

	private readonly int _maxPerLine;

	/// <summary>
	/// Creates a new LayoutTileAlgorithm that arranges children in the specified direction.
	/// </summary>
	/// <param name="wrap">If true, children will wrap to a new row or column when the edge of the container is reached.</param>
	/// <param name="maxPerLine">The maximum number of widgets that will be placed in a single line before wrapping, even if the edge of the containing hasn't been reached.</param>
	public LayoutTileAlgorithm(LayoutDirection direction, bool wrap, int maxPerLine = int.MaxValue)
	{
		_direction = direction;
		_wrap = wrap;
		_maxPerLine = maxPerLine;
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
		bool isFirst = true;
		Rect curLineRect = new Rect(GetInitialLayoutLocation(containerRect), in Vector2.Zero);
		int countInLine = 0;
		foreach (Widget child in children.Where((Widget w) => w.IsActive))
		{
			Vector2 childSize = child.LocalRect.Size;
			Rect childLocalRect = new Rect(GetNextChildLoc(curLineRect, childSize, isFirst ? Vector2.Zero : widgetPadding), in childSize);
			Rect newLineRect = Rect.BoundRects(in curLineRect, in childLocalRect);
			if (!isFirst && ((_wrap && ShouldWrapToNextLine(newLineRect, containerRect, containerMaxSize)) || countInLine >= _maxPerLine))
			{
				curLineRect = new Rect(GetStartOfNextLine(curLineRect, widgetPadding), in Vector2.Zero);
				childLocalRect = new Rect(GetNextChildLoc(curLineRect, childSize, Vector2.Zero), in childSize);
				curLineRect = Rect.BoundRects(in curLineRect, in childLocalRect);
				countInLine = 0;
			}
			else
			{
				curLineRect = newLineRect;
			}
			isFirst = false;
			child.LocalRect = childLocalRect;
			countInLine++;
		}
	}

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child widget.
	/// </summary>
	public bool ShouldSuppressAutoWidth(Widget widget)
	{
		return false;
	}

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child widget.
	/// </summary>
	public bool ShouldSuppressAutoHeight(Widget widget)
	{
		return false;
	}

	private Vector2 GetInitialLayoutLocation(Rect containerRect)
	{
		switch (_direction)
		{
		case LayoutDirection.TopLeftHorizontal:
		case LayoutDirection.TopLeftVertical:
			return containerRect.TopLeftCorner;
		case LayoutDirection.TopRightHorizontal:
		case LayoutDirection.TopRightVertical:
			return containerRect.TopRightCorner;
		case LayoutDirection.BottomLeftHorizontal:
		case LayoutDirection.BottomLeftVertical:
			return containerRect.BottomLeftCorner;
		case LayoutDirection.BottomRightHorizontal:
		case LayoutDirection.BottomRightVertical:
			return containerRect.BottomRightCorner;
		default:
			throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'.");
		}
	}

	private Vector2 GetNextChildLoc(Rect curLineRect, Vector2 childSize, Vector2 widgetPadding)
	{
		return _direction switch
		{
			LayoutDirection.TopLeftHorizontal => new Vector2(curLineRect.Right + widgetPadding.X, curLineRect.Top), 
			LayoutDirection.TopLeftVertical => new Vector2(curLineRect.Left, curLineRect.Bottom + widgetPadding.Y), 
			LayoutDirection.TopRightHorizontal => new Vector2(curLineRect.Left - widgetPadding.Y - childSize.X, curLineRect.Top), 
			LayoutDirection.TopRightVertical => new Vector2(curLineRect.Right - childSize.X, curLineRect.Bottom + widgetPadding.Y), 
			LayoutDirection.BottomLeftHorizontal => new Vector2(curLineRect.Right + widgetPadding.X, curLineRect.Bottom - childSize.Y), 
			LayoutDirection.BottomLeftVertical => new Vector2(curLineRect.Left, curLineRect.Top - widgetPadding.Y - childSize.Y), 
			LayoutDirection.BottomRightHorizontal => new Vector2(curLineRect.Left - widgetPadding.X - childSize.X, curLineRect.Bottom - childSize.Y), 
			LayoutDirection.BottomRightVertical => new Vector2(curLineRect.Right - childSize.X, curLineRect.Top - widgetPadding.Y - childSize.Y), 
			_ => throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'."), 
		};
	}

	private bool ShouldWrapToNextLine(Rect curLineRect, Rect containerRect, Vector2 containerMaxSize)
	{
		switch (_direction)
		{
		case LayoutDirection.TopLeftHorizontal:
		case LayoutDirection.TopRightHorizontal:
		case LayoutDirection.BottomLeftHorizontal:
		case LayoutDirection.BottomRightHorizontal:
			return curLineRect.Width > containerMaxSize.X;
		case LayoutDirection.TopLeftVertical:
		case LayoutDirection.TopRightVertical:
		case LayoutDirection.BottomLeftVertical:
		case LayoutDirection.BottomRightVertical:
			return curLineRect.Height > containerMaxSize.Y;
		default:
			throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'.");
		}
	}

	private Vector2 GetStartOfNextLine(Rect curLineRect, Vector2 widgetPadding)
	{
		return _direction switch
		{
			LayoutDirection.TopLeftHorizontal => new Vector2(curLineRect.Left, curLineRect.Bottom + widgetPadding.Y), 
			LayoutDirection.TopLeftVertical => new Vector2(curLineRect.Right + widgetPadding.X, curLineRect.Top), 
			LayoutDirection.TopRightHorizontal => new Vector2(curLineRect.Right, curLineRect.Bottom + widgetPadding.Y), 
			LayoutDirection.TopRightVertical => new Vector2(curLineRect.Left - widgetPadding.X, curLineRect.Top), 
			LayoutDirection.BottomLeftHorizontal => new Vector2(curLineRect.Left, curLineRect.Top - widgetPadding.Y), 
			LayoutDirection.BottomLeftVertical => new Vector2(curLineRect.Right + widgetPadding.X, curLineRect.Bottom), 
			LayoutDirection.BottomRightHorizontal => new Vector2(curLineRect.Right, curLineRect.Top - widgetPadding.Y), 
			LayoutDirection.BottomRightVertical => new Vector2(curLineRect.Left - widgetPadding.X, curLineRect.Bottom), 
			_ => throw new NotSupportedException($"Unknown LayoutDirection '{_direction}'."), 
		};
	}
}
