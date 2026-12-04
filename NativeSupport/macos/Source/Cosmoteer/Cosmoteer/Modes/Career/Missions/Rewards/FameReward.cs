using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// Rewards the player(s) a specific amount of fame.
/// If there are multiple players in the game, the fame will be split evenly between them.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Fame")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class FameReward : Reward
{
	/// <summary>
	/// Spawns fame rewards.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Fame")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : RewardSpawner
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int> Fame;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int> MaxFame = int.MaxValue;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Fame")]
		public Dictionary<int, Range<int>>? FamePerLowTier;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Fame")]
		public Dictionary<int, Range<int>>? FamePerHighTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> FamePerTierMultiplier = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "MaxFame")]
		public Dictionary<int, Range<int>>? MaxFamePerLowTier;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "MaxFame")]
		public Dictionary<int, Range<int>>? MaxFamePerHighTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public int RoundToMultiple = 1;

		/// <summary>
		/// Creates a returns a reward defined by this spawner.
		/// </summary>
		public override Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction)
		{
			int fame = rand.Int32(Fame);
			int maxFame = rand.Int32(MaxFame);
			if (tierRange.HasValue)
			{
				Range<int> t = tierRange.GetValueOrDefault();
				int fameFromTiers = 0;
				if (FamePerLowTier != null && FamePerLowTier.TryGetValue(t.Min, out var lowFameRange))
				{
					fameFromTiers += rand.Int32(lowFameRange);
				}
				if (FamePerHighTier != null && FamePerHighTier.TryGetValue(t.Max, out var highFameRange))
				{
					fameFromTiers += rand.Int32(highFameRange);
				}
				if (fameFromTiers != 0)
				{
					fameFromTiers = (int)Mathx.Round((float)fameFromTiers * rand.Single(FamePerTierMultiplier));
				}
				fame += fameFromTiers;
				if (MaxFamePerLowTier != null && MaxFamePerLowTier.TryGetValue(t.Min, out var maxLowFameRange))
				{
					maxFame = Mathx.Min(rand.Int32(maxLowFameRange), maxFame);
				}
				if (MaxFamePerHighTier != null && MaxFamePerHighTier.TryGetValue(t.Max, out var maxHighFameRange))
				{
					maxFame = Mathx.Min(rand.Int32(maxHighFameRange), maxFame);
				}
			}
			fame = (int)(Mathx.Round((float)fame / (float)RoundToMultiple) * (float)RoundToMultiple);
			return new FameReward(fame, maxFame);
		}
	}

	/// <summary>
	/// Gets or sets the amount of fame to reward to the player.
	/// </summary>
	[Serialize]
	public int Fame { get; set; }

	/// <summary>
	/// Gets or sets the maximum fame to which this reward can increase the player's fame.
	/// </summary>
	[Serialize(Optional = true)]
	public int MaxFame
	{
		get;
		set
		{
			if (GameApp.IsDemo)
			{
				value = Mathx.Min(value, 140);
			}
			field = value;
		}
	} = GameApp.IsDemo ? 140 : int.MaxValue;

	/// <summary>
	/// Creates a new FameReward.
	/// </summary>
	public FameReward(int fame, int maxFame = int.MaxValue)
	{
		Fame = fame;
		MaxFame = maxFame;
	}

	/// <summary>
	/// Needed for deserialization defaults.
	/// </summary>
	protected FameReward()
	{
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Fame.GetIntegrityHash(iHash);
		MaxFame.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gives this reward to the player(s).
	/// </summary>
	public override void GiveReward(GameRoot game)
	{
		((CareerGameModeManager)game.Mode).PlayerFame += GetTotalAmount(game);
	}

	/// <summary>
	/// Gets the text to display for this reward, or null if no text should be displayed for this reward.
	/// </summary>
	/// <param name="lerpT">A value between 0 and 1 that can be used to cause the reward display to "count up" to the actual reward amount.</param>
	public override string GetRewardText(float lerpT, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		int baseAmount = GetTotalAmount(game, implicitFame?.GetCount(MaxFame) ?? 0);
		int fame = Mathx.Lerp(0, baseAmount, lerpT);
		if (baseAmount > 0)
		{
			return WidgetRules.Instance.FameTextColor.FormatWithXml($"<img name='fame' colored='true'/> +{fame:n0}");
		}
		return $"<gray><img name='fame' colored='true'/> +{fame:n0}</gray>";
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public override void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		string text = GetRewardText(1f, game, implicitFame);
		if (text != null)
		{
			ITextProvider tooltip = Strings.KeyString("Hud/FameTip");
			if (MaxFame < int.MaxValue)
			{
				lines.Add((Strings.KeyStringFmt("Rewards/FameWithLimitFmt", text, MaxFame), tooltip));
			}
			else
			{
				lines.Add((new SimpleTextProvider(text, null), tooltip));
			}
		}
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["fame"] = GetTotalAmount(game).ToXmlFameString();
	}

	/// <summary>
	/// Returns the value on which missions with this reward should be sorted when sorting by the specified type.
	/// </summary>
	public override int GetRewardSortValue(SortValueType valueType, GameRoot game, int implicitFame = 0)
	{
		if (valueType == SortValueType.Fame)
		{
			return GetTotalAmount(game, implicitFame);
		}
		return 0;
	}

	/// <summary>
	/// Called after the reward is given but before the mission reward animation is played.
	/// </summary>
	public override void OnRewardPreAnimation(GameRoot game, out object? animInfo)
	{
		int fame = GetTotalAmount(game);
		animInfo = fame;
		((CareerGameModeManager)game.Mode).PlayerFameLabel.DisplayDelta -= fame;
	}

	/// <summary>
	/// Called when the mission reward animation is played, sometime after the reward is given.
	/// </summary>
	public override void OnRewardAnimation(GameRoot game, object? animInfo)
	{
		int fame = (int)animInfo;
		((CareerGameModeManager)game.Mode).PlayerFameLabel.DisplayDelta += fame;
	}

	/// <summary>
	/// Gets the total amount of fame to give to the player.
	/// </summary>
	private int GetTotalAmount(GameRoot game, int implicitFame = 0)
	{
		CareerGameModeManager gameMode = (CareerGameModeManager)game.Mode;
		int curFame = gameMode.PlayerFame;
		int scaledFame = (int)((float)Fame * gameMode.EconDifficulty.FameRewardFactor);
		return Mathx.Min(scaledFame + implicitFame, Mathx.Max(MaxFame - curFame, 0));
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 368415;
	}
}
