using System;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Specifies the reasons why a ship's blueprints are invalid.
/// </summary>
[Flags]
internal enum InvalidReasons
{
	None = 0,
	NotContiguous = 1,
	ProhibitedZones = 2,
	MaxBordersExceeded = 4,
	RequiredCategoriesNotMet = 8,
	CategorySlotsExceeded = 0x10,
	PartNotBuildable = 0x20,
	MinimumCategoriesNotMet = 0x40,
	ExistingPart = 0x80,
	CantRemoveLastPart = 0x100,
	Blocked = 0x200,
	NotAllowed = 0x400,
	PartLocked = 0x800
}
