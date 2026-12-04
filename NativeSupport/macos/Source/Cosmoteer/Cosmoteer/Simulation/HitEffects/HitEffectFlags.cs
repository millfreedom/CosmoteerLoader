using System;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Contains flags that allow a hit effect's behavior to be customized.
/// </summary>
[Flags]
internal enum HitEffectFlags
{
	None = 0,
	/// <summary>
	/// If specified, a part's underlying parts will not be spawned on destruction.
	/// </summary>
	DontSpawnUnderlying = 1,
	/// <summary>
	/// Specified if the part is being hit because it is being deconstructed.
	/// </summary>
	IsDeconstruction = 2
}
