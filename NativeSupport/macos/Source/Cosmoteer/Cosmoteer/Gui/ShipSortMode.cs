namespace Cosmoteer.Gui;

/// <summary>
/// Specifies how ships will be sorted.
/// </summary>
internal enum ShipSortMode
{
	/// <summary>
	/// Ships will be sorted alphabetically by name.
	/// </summary>
	Name,
	/// <summary>
	/// Ships will be sorted by their cost, low-to-high.
	/// </summary>
	CostLow,
	/// <summary>
	/// Ships will be sorted by their cost, high-to-low.
	/// </summary>
	CostHigh,
	/// <summary>
	/// Ships will be sorted by their crew, least-to-most.
	/// </summary>
	CrewLeast,
	/// <summary>
	/// Ships will be sorted by their crew, most-to-least.
	/// </summary>
	CrewMost,
	/// <summary>
	/// Ships will be sorted newest-to-oldest.
	/// </summary>
	Newest,
	/// <summary>
	/// Ships will be sorted oldest-to-newest.
	/// </summary>
	Oldest
}
