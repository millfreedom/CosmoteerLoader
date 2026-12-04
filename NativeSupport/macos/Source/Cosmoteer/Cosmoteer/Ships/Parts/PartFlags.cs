using System;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Flags that indicate the current state of a part.
/// </summary>
[Flags]
internal enum PartFlags
{
	None = 0,
	SpawnedFromDestroyed = 1,
	Salvaged = 2,
	SelfDestructing = 4,
	BuiltByPlayer = 8,
	SpawnUnderlying = 0x10,
	UnderConstruction = 0x20,
	NoComponents = 0x40,
	DontKill = 0x80,
	DebugSavingComponents = 0x100
}
