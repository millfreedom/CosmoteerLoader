using System;

namespace Cosmoteer.Generators.Ships.Stages.Structural;

/// <summary>
/// Specifies which BuildPointDirections are allowed.
/// </summary>
[Flags]
internal enum AllowedBuildPointDirections
{
	Center = 1,
	Left = 2,
	Right = 4,
	Up = 8,
	Down = 0x10,
	All = Center | Left | Right | Up | Down
}
