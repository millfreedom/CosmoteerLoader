using System;

namespace Cosmoteer.Ships;

/// <summary>
/// Specifies which tasks should be performed when constructing a ship.
/// </summary>
[Flags]
public enum ConstructionFlags
{
	None = 0,
	RepairExisting = 1,
	RebuildDestroyed = 2,
	MatchBlueprints = 4,
	FireCrew = 8,
	HireCrew = 0x10,
	Default = RepairExisting | MatchBlueprints | FireCrew | HireCrew
}
