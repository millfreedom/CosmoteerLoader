using System;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Specifies the features that should be added to the spawned ship(s).
/// </summary>
[Flags]
internal enum SpawnedShipFeatures
{
	None = 0,
	Landmark = 1,
	Station = 2,
	OperationalStation = 4,
	FtlPoint = 8,
	HideUntilDiscovered = 0x10,
	Invulnerable = 0x20
}
