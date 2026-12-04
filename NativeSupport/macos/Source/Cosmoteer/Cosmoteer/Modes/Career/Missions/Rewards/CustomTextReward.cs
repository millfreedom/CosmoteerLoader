using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// A reward that doesn't actually give the player anything but displays a line of custom text in the mission's reward list.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CustomText")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class CustomTextReward : Reward
{
	/// <summary>
	/// Spawns custom text rewards.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "CustomText")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : RewardSpawner
	{
		[Serialize]
		public string TextKey;

		/// <summary>
		/// Creates a returns a reward defined by this spawner.
		/// </summary>
		public override Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction)
		{
			return new CustomTextReward(TextKey);
		}
	}

	/// <summary>
	/// Gets the key for the text to display.
	/// </summary>
	[Serialize]
	public string TextKey { get; private set; }

	/// <summary>
	/// Creates a new CustomTextReward that displays the text matching the specified key.
	/// </summary>
	public CustomTextReward(string textKey)
	{
		TextKey = textKey;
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
		return int.MinValue;
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public override void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		lines.Add((Strings.KeyString(TextKey), null));
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 98741654;
	}
}
