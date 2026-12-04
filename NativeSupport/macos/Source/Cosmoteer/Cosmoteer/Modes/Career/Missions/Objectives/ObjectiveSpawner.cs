using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// The base class for classes that spawn mission objectives.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class ObjectiveSpawner
{
	[Serialize(Optional = true)]
	[PortableHash]
	public RewardSpawner[]? Rewards;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DisableDisplayLines;

	/// <summary>
	/// Creates and returns an objective defined by this spawner.
	/// </summary>
	public Objective? CreateObjective(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
	{
		Objective obj = CreateObjectiveImpl(sim, mission, rand, objects, loc, out invalid);
		if (obj != null)
		{
			if (Rewards != null)
			{
				RewardSpawner[] rewards = Rewards;
				foreach (RewardSpawner rs in rewards)
				{
					Reward reward = rs.CreateReward(mission, rand, objects, loc, obj.GetTierRange(sim), null);
					if (reward != null)
					{
						obj.AddReward(reward);
					}
				}
			}
			obj.DisableDisplayLines = DisableDisplayLines;
		}
		return obj;
	}

	/// <summary>
	/// Creates and returns an objective defined by this spawner.
	/// </summary>
	protected abstract Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid);
}
