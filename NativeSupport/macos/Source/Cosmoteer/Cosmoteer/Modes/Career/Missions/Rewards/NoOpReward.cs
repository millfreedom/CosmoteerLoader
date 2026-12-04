using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// A "reward" that does nothing.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[SerialDerivedType(TypeName = "NoOp")]
[SerialDerivedType(TypeName = "StationOperational")]
[ReflectivePortableHashing(Explicit = true)]
internal class NoOpReward : Reward
{
	/// <summary>
	/// Spawns NoOp rewards.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "NoOp")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : RewardSpawner
	{
		/// <summary>
		/// Creates a returns a reward defined by this spawner.
		/// </summary>
		public override Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction)
		{
			return new NoOpReward();
		}
	}

	/// <summary>
	/// Gives this reward to the player(s).
	/// </summary>
	public override void GiveReward(GameRoot game)
	{
	}

	/// <summary>
	/// Gets the text to display for this reward, or null if no text should be displayed for this reward.
	/// </summary>
	/// <param name="lerpT">A value between 0 and 1 that can be used to cause the reward display to "count up" to the actual reward amount.</param>
	public override string? GetRewardText(float lerpT, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		return null;
	}

	/// <summary>
	/// Returns the value on which missions with this reward should be sorted when sorting by the specified type.
	/// </summary>
	public override int GetRewardSortValue(SortValueType valueType, GameRoot game, int implicitFame = 0)
	{
		return 0;
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public override void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 0;
	}
}
