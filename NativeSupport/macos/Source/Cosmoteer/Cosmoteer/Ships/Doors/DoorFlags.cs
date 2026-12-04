using System;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Flags that indicate the current state of a door.
/// </summary>
[Flags]
internal enum DoorFlags
{
	None = 0,
	BuiltByPlayer = 1,
	UnderConstruction = 2,
	ConvertingToUnderConstruction = 4
}
