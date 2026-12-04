using System;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Specifies how to generate creative mode simulations.
/// </summary>
[Flags]
internal enum SimGenerationFlags
{
	None = 0,
	Planets = 1,
	FtlGates = 2,
	Nebulas = 4
}
