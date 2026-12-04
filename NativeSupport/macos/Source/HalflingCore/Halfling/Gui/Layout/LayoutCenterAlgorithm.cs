using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;

namespace Halfling.Gui.Layout;

/// <summary>
/// A layout algorithm that centers the children in the middle or along the edge of the container,
/// optionally wrapping to another row or column when the edge of the container is reached.
/// </summary>
public class LayoutCenterAlgorithm : ILayoutAlgorithm
{
	/// <summary>
	/// Stores a list of widgets along with their total width or height.
	/// </summary>
	private class RowOrColumn
	{
		public float Width;

		public float Height;

		public readonly List<Widget> Widgets = new List<Widget>();

		public RowOrColumn(Widget firstWidget)
		{
			Vector2 size = firstWidget.LocalRect.Size;
			Width = size.X;
			Height = size.Y;
			Widgets.Add(firstWidget);
		}

		public void AddToRow(Widget widget, float widgetXPadding)
		{
			Vector2 size = widget.LocalRect.Size;
			Width += size.X + widgetXPadding;
			Height = Mathx.Max(Height, size.Y);
			Widgets.Add(widget);
		}

		public void AddToColumn(Widget widget, float widgetYPadding)
		{
			Vector2 size = widget.LocalRect.Size;
			Width = Mathx.Max(Width, size.X);
			Height += size.Y + widgetYPadding;
			Widgets.Add(widget);
		}
	}

	/// <summary>
	/// Specifies the point in the container on which the children will be centered.
	/// </summary>
	public enum LayoutArrangement
	{
		/// <summary>
		/// The children will be arranged into rows and then perfectly centered to the width and height of the container.
		/// </summary>
		MiddleByRow,
		/// <summary>
		/// The children will be arranged into columns and then perfectly cetered to the width and height of the container.
		/// </summary>
		MiddleByColumn,
		/// <summary>
		/// The children will be arranged into columns along the left edge and centered vertically to the height of the container.
		/// </summary>
		Left,
		/// <summary>
		/// The children will be arranged into columns along the right edge and centered vertically to the height of the container.
		/// </summary>
		Right,
		/// <summary>
		/// The children will be arranged into rows along the top edge and centered horizontally to the width of the container.
		/// </summary>
		Top,
		/// <summary>
		/// The children will be arranged into rows along the bottom edge and centered horizontally to the width of the container.
		/// </summary>
		Bottom
	}

	private readonly LayoutArrangement _arrangement;

	private readonly bool _wrap;

	/// <summary>
	/// Creates a new LayoutCenterAlgorithm that arranged children according to the specified parameters.
	/// </summary>
	/// <param name="arrangement">The point in the container on which the children will be centered.</param>
	/// <param name="wrap">Whether the children will be wrapped into multiple columns or rows if the height or width of the container is exceeded.</param>
	public LayoutCenterAlgorithm(LayoutArrangement arrangement, bool wrap)
	{
		_arrangement = arrangement;
		_wrap = wrap;
	}

	/// <summary>
	/// Called to arrange the specified children.
	/// </summary>
	/// <param name="children">The children whose rects should be arranged by this algorithm.</param>
	/// <param name="containerRect">The rect in which the children should be arranged relative to their parent.</param>
	/// <param name="widgetPadding">The amount of padding that should be inserted between the children.</param>
	public void DoLayout(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding, Vector2 containerMaxSize)
	{
		float totalWidth;
		switch (_arrangement)
		{
		case LayoutArrangement.MiddleByRow:
		{
			List<RowOrColumn> rows3 = GetRows(children, containerMaxSize.X, widgetPadding, out var totalHeight);
			Vector2 origin6 = containerRect.Center;
			origin6.Y -= totalHeight / 2f;
			CenterRowsDownward(rows3, origin6, widgetPadding);
			break;
		}
		case LayoutArrangement.MiddleByColumn:
		{
			List<RowOrColumn> cols3 = GetColumns(children, containerMaxSize.Y, widgetPadding, out var totalWidth2);
			Vector2 origin5 = containerRect.Center;
			origin5.X -= totalWidth2 / 2f;
			CenterColumnsRightward(cols3, origin5, widgetPadding);
			break;
		}
		case LayoutArrangement.Left:
		{
			List<RowOrColumn> cols2 = GetColumns(children, containerMaxSize.Y, widgetPadding, out totalWidth);
			Vector2 origin4 = new Vector2(containerRect.Left, containerRect.Y + containerRect.Height / 2f);
			CenterColumnsRightward(cols2, origin4, widgetPadding);
			break;
		}
		case LayoutArrangement.Right:
		{
			List<RowOrColumn> cols = GetColumns(children, containerMaxSize.Y, widgetPadding, out totalWidth);
			Vector2 origin3 = new Vector2(containerRect.Right, containerRect.Y + containerRect.Height / 2f);
			CenterColumnsLeftward(cols, origin3, widgetPadding);
			break;
		}
		case LayoutArrangement.Top:
		{
			List<RowOrColumn> rows2 = GetRows(children, containerMaxSize.X, widgetPadding, out totalWidth);
			Vector2 origin2 = new Vector2(containerRect.X + containerRect.Width / 2f, containerRect.Top);
			CenterRowsDownward(rows2, origin2, widgetPadding);
			break;
		}
		case LayoutArrangement.Bottom:
		{
			List<RowOrColumn> rows = GetRows(children, containerMaxSize.X, widgetPadding, out totalWidth);
			Vector2 origin = new Vector2(containerRect.X + containerRect.Width / 2f, containerRect.Bottom);
			CenterRowsUpward(rows, origin, widgetPadding);
			break;
		}
		default:
			throw new NotSupportedException($"Unknown LayoutArrangement '{_arrangement}'.");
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

	/// <summary>
	/// Groups the specified children into one or more rows.
	/// </summary>
	private List<RowOrColumn> GetRows(IEnumerable<Widget> children, float maxContainerWidth, Vector2 widgetPadding, out float totalHeight)
	{
		List<RowOrColumn> ret = new List<RowOrColumn>();
		RowOrColumn curRow = null;
		totalHeight = 0f;
		foreach (Widget widget in children.Where((Widget w) => w.IsActive))
		{
			if (curRow == null || (_wrap && curRow.Width + widget.LocalRect.Width + widgetPadding.X > maxContainerWidth))
			{
				if (curRow != null)
				{
					totalHeight += curRow.Height + widgetPadding.Y;
				}
				curRow = new RowOrColumn(widget);
				ret.Add(curRow);
			}
			else
			{
				curRow.AddToRow(widget, widgetPadding.X);
			}
		}
		if (curRow != null)
		{
			totalHeight += curRow.Height;
		}
		return ret;
	}

	/// <summary>
	/// Groups the specified children into one or more columns.
	/// </summary>
	private List<RowOrColumn> GetColumns(IEnumerable<Widget> children, float maxContainerHeight, Vector2 widgetPadding, out float totalWidth)
	{
		List<RowOrColumn> ret = new List<RowOrColumn>();
		RowOrColumn curCol = null;
		totalWidth = 0f;
		foreach (Widget widget in children.Where((Widget w) => w.IsActive))
		{
			if (curCol == null || (_wrap && curCol.Height + widget.LocalRect.Height + widgetPadding.Y > maxContainerHeight))
			{
				if (curCol != null)
				{
					totalWidth += curCol.Width + widgetPadding.X;
				}
				curCol = new RowOrColumn(widget);
				ret.Add(curCol);
			}
			else
			{
				curCol.AddToColumn(widget, widgetPadding.Y);
			}
		}
		if (curCol != null)
		{
			totalWidth += curCol.Width;
		}
		return ret;
	}

	/// <summary>
	/// Aligns the center-top of the first row to the specified point and proceeds to lay out the rows downward.
	/// </summary>
	private static void CenterRowsDownward(List<RowOrColumn> rows, Vector2 center, Vector2 widgetPadding)
	{
		float y = center.Y;
		foreach (RowOrColumn row in rows)
		{
			float x = center.X - row.Width / 2f;
			foreach (Widget widget in row.Widgets)
			{
				Rect localRect = widget.LocalRect;
				localRect.X = x;
				localRect.Y = y;
				widget.LocalRect = localRect;
				x += localRect.Width + widgetPadding.X;
			}
			y += row.Height + widgetPadding.Y;
		}
	}

	/// <summary>
	/// Aligns the center-bottom of the first row to the specified point and proceeds to lay out the rows upward.
	/// </summary>
	private static void CenterRowsUpward(List<RowOrColumn> rows, Vector2 center, Vector2 widgetPadding)
	{
		float y = center.Y;
		foreach (RowOrColumn row in rows)
		{
			float x = center.X - row.Width / 2f;
			foreach (Widget widget in row.Widgets)
			{
				Rect localRect = widget.LocalRect;
				localRect.X = x;
				localRect.Y = y - localRect.Height;
				widget.LocalRect = localRect;
				x += localRect.Width + widgetPadding.X;
			}
			y -= row.Height + widgetPadding.Y;
		}
	}

	/// <summary>
	/// Aligns the center-left of the first column to the specified point and proceeds to lay out the columns rightward.
	/// </summary>
	private static void CenterColumnsRightward(List<RowOrColumn> cols, Vector2 center, Vector2 widgetPadding)
	{
		float x = center.X;
		foreach (RowOrColumn col in cols)
		{
			float y = center.Y - col.Height / 2f;
			foreach (Widget widget in col.Widgets)
			{
				Rect localRect = widget.LocalRect;
				localRect.X = x;
				localRect.Y = y;
				widget.LocalRect = localRect;
				y += localRect.Height + widgetPadding.Y;
			}
			x += col.Width + widgetPadding.X;
		}
	}

	/// <summary>
	/// Aligns the center-right of the first column to the specified point and proceeds to lay out the columns leftward.
	/// </summary>
	private static void CenterColumnsLeftward(List<RowOrColumn> cols, Vector2 center, Vector2 widgetPadding)
	{
		float x = center.X;
		foreach (RowOrColumn col in cols)
		{
			float y = center.Y - col.Height / 2f;
			foreach (Widget widget in col.Widgets)
			{
				Rect localRect = widget.LocalRect;
				localRect.X = x - localRect.Width;
				localRect.Y = y;
				widget.LocalRect = localRect;
				y += localRect.Height + widgetPadding.Y;
			}
			x -= col.Width + widgetPadding.X;
		}
	}
}
