using System;

namespace Halfling.Pathfinding;

/// <summary>
/// Indicates which adjacent cells are valid.
/// </summary>
[Flags]
public enum AdjacencyFlags : byte
{
	TopLeft = 1,
	Top = 2,
	TopRight = 4,
	Left = 8,
	Right = 0x10,
	BottomLeft = 0x20,
	Bottom = 0x40,
	BottomRight = 0x80
}
