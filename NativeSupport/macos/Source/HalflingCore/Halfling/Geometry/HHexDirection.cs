using System;

namespace Halfling.Geometry;

/// <summary>
/// Specifies a hexagonal direction on a pointy-topped hex grid.
/// Can be bitwise-OR'ed to specify multiple directions.
/// </summary>
[Flags]
public enum HHexDirection : byte
{
	None = 0,
	E = 1,
	NE = 2,
	NW = 4,
	W = 8,
	SW = 0x10,
	SE = 0x20,
	All = E | NE | NW | W | SW | SE
}
