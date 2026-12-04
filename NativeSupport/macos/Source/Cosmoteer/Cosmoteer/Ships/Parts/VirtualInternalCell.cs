using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores an external/internal virtual cell pair.
/// </summary>
internal struct VirtualInternalCell
{
	public IntVector2 ExternalCell;

	public IntVector2 InternalCell;
}
