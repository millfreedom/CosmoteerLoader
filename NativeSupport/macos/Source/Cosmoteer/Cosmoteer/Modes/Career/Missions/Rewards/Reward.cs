using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// The base class for mission rewards that are given upon mission completion.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class Reward
{
	/// <summary>
	/// Specifies which sorting value should be returned.
	/// </summary>
	[Flags]
	public enum SortValueType
	{
		Money = 0,
		Fame = 1,
		Reputation = 2
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		GetTypeIntegrityHash().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gives this reward to the player(s).
	/// </summary>
	public abstract void GiveReward(GameRoot game);

	/// <summary>
	/// Gets the text to display for this reward, or null if no text should be displayed for this reward.
	/// </summary>
	/// <param name="lerpT">A value between 0 and 1 that can be used to cause the reward display to "count up" to the actual reward amount.</param>
	public abstract string? GetRewardText(float lerpT, GameRoot game, Dictionary<int, int>? implicitFame = null);

	/// <summary>
	/// Returns the value on which missions with this reward should be sorted when sorting by the specified type.
	/// </summary>
	public abstract int GetRewardSortValue(SortValueType valueType, GameRoot game, int implicitFame = 0);

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public abstract void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null);

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public virtual void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
	}

	/// <summary>
	/// Called after the reward is given but before the mission reward animation is played.
	/// </summary>
	public virtual void OnRewardPreAnimation(GameRoot game, out object? animInfo)
	{
		animInfo = null;
	}

	/// <summary>
	/// Called when the mission reward animation is played, sometime after the reward is given.
	/// </summary>
	public virtual void OnRewardAnimation(GameRoot game, object? animInfo)
	{
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected abstract int GetTypeIntegrityHash();
}
