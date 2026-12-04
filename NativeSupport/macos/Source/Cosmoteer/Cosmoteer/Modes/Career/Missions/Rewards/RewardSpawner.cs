using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Generators.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// The base class for classes that spawn mission rewards.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class RewardSpawner
{
	/// <summary>
	/// Creates a returns a reward defined by this spawner.
	/// </summary>
	public abstract Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction);
}
