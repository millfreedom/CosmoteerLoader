using System;

namespace Cosmoteer.Game;

/// <summary>
/// Specifies what kinds of objects a part targeter can target.
/// </summary>
[Flags]
internal enum PartTargeterTypes
{
	Ships = 1,
	Parts = 2,
	ShipLocalPoint = 4
}
