using System;

namespace Cosmoteer.Ships;

/// <summary>
/// Specifies the axis across which design changes will be mirrored.
/// </summary>
[Flags]
internal enum MirrorAxis
{
	Vertical = 1,
	Horizontal = 2,
	Both = Vertical | Horizontal,
	DiagonalNESW = 4,
	DiagonalNWSE = 8,
	BothDiagonal = DiagonalNESW | DiagonalNWSE,
	All = Both | BothDiagonal
}
