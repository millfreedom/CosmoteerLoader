using System;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Defines how one unrotated part may be adjacent to another.
/// </summary>
[Flags]
internal enum AdjacencyFlags : byte
{
	None = 0,
	TopLeft = 1,
	Top = 2,
	TopRight = 4,
	Right = 8,
	BottomRight = 0x10,
	Bottom = 0x20,
	BottomLeft = 0x40,
	Left = 0x80,
	Sides = Top | Right | Bottom | Left,
	Corners = TopLeft | TopRight | BottomRight | BottomLeft,
	All = Sides | Corners
}
