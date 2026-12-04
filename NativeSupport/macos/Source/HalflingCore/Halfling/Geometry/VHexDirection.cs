using System;

namespace Halfling.Geometry;

/// <summary>
/// Specifies a hexagonal direction on a pointy-topped hex grid.
/// Can be bitwise-OR'ed to specify multiple directions.
/// </summary>
[Flags]
public enum VHexDirection : byte
{
	None = 0,
	SE = 1,
	S = 2,
	SW = 4,
	NW = 8,
	N = 0x10,
	NE = 0x20,
	All = SE | S | SW | NW | N | NE
}
