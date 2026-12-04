using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Implements StasisSpawner as a no-op.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SerializedStasisCrew")]
internal class StasisNoneSpawner : StasisSpawner
{
	/// <summary>
	/// Gets whether this StasisSpawner should be spawned only when it is in precise spawn range.
	/// </summary>
	public override bool UsePreciseSpawnRange => false;

	/// <summary>
	/// Initializes a new StasisSpawner.
	/// </summary>
	public StasisNoneSpawner(Vector2 loc)
		: base(loc)
	{
	}

	/// <summary>
	/// Spawns the object into the specified simulation.
	/// </summary>
	public override void Spawn(SimRoot sim)
	{
	}
}
