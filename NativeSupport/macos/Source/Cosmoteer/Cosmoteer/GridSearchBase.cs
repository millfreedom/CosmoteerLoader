using Halfling.Geometry;

namespace Cosmoteer;

/// <summary>
/// Base class for 2D grid search algorithms.
/// </summary>
/// <typeparam name="TContext">The context type for operation of the algorithm.</typeparam>
internal abstract class GridSearchBase<TContext>
{
	/// <summary>
	/// Process the orthogonal neighbours of an <paramref name="origin" /> location.  
	/// </summary>
	protected void HandleOrthogonalNeighbours(TContext context, IntVector2 origin)
	{
		HandleNeighbour(context, origin, 1, 0);
		HandleNeighbour(context, origin, 0, 1);
		HandleNeighbour(context, origin, -1, 0);
		HandleNeighbour(context, origin, 0, -1);
	}

	/// <summary>
	/// Process the orthogonal and diagonal neighbours of an origin location.
	/// </summary>
	protected void HandleAllNeighbours(TContext context, IntVector2 origin)
	{
		HandleNeighbour(context, origin, 1, 0);
		HandleNeighbour(context, origin, 1, 1);
		HandleNeighbour(context, origin, 0, 1);
		HandleNeighbour(context, origin, -1, 1);
		HandleNeighbour(context, origin, -1, 0);
		HandleNeighbour(context, origin, -1, -1);
		HandleNeighbour(context, origin, 0, -1);
		HandleNeighbour(context, origin, 1, -1);
	}

	/// <summary>
	/// Process the cell offset from an <paramref name="origin" /> location by <paramref name="xOffset" /> and <paramref name="yOffset" />.
	/// </summary>
	protected void HandleNeighbour(TContext context, IntVector2 origin, int xOffset, int yOffset)
	{
		IntVector2 neighbour = new IntVector2(origin.X + xOffset, origin.Y + yOffset);
		if (IsInBounds(context, neighbour) && IsValid(context, neighbour, origin))
		{
			float originCost = GetCostFromSource(context, origin, null);
			float adjustedCost = originCost + GetCellCost(context, neighbour, origin);
			if (adjustedCost < GetCostFromSource(context, neighbour, origin))
			{
				UpdateCostFromSource(context, neighbour, adjustedCost, origin);
			}
		}
	}

	/// <summary>
	/// Returns whether a given <paramref name="location" /> is within the algorithm's bounds.
	/// </summary>
	protected abstract bool IsInBounds(TContext context, IntVector2 location);

	/// <summary>
	/// Returns whether a given <paramref name="location" /> is valid, traversed from a <paramref name="previousCell" />.
	/// </summary>
	protected abstract bool IsValid(TContext context, IntVector2 location, IntVector2 previousCell);

	/// <summary>
	/// Returns the cost of a <paramref name="location" />.
	/// </summary>
	/// <param name="previousCell">The previous node in the path.</param>
	protected abstract float GetCellCost(TContext context, IntVector2 location, IntVector2? previousCell);

	/// <summary>
	/// Returns the total path cost to a <paramref name="location" /> from the algorithm's initial source location.
	/// </summary>
	/// <param name="previousCell">The previous node in the path.</param>
	protected abstract float GetCostFromSource(TContext context, IntVector2 location, IntVector2? previousCell);

	/// <summary>
	/// Updates the total path cost to a <paramref name="location" /> from the algorithm's initial source location.
	/// </summary>
	/// <param name="previousCell">The previous node in the path.</param>
	protected abstract void UpdateCostFromSource(TContext context, IntVector2 location, float costFromSource, IntVector2 previousCell);
}
