using System;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Specifies the method of collision avoidance that ships should use.
/// </summary>
[Flags]
internal enum CollisionAvoidanceFlags
{
	None = 0,
	Ships = 1,
	Doodads = 2,
	Nebulas = 4,
	All = Ships | Doodads | Nebulas
}
