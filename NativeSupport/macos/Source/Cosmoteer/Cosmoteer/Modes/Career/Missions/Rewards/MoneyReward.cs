using System;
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
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions.Rewards;

/// <summary>
/// Rewards the player(s) a specific amount of money.
/// If there are multiple players in the game, the money will be split evenly between them.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Money")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class MoneyReward : Reward
{
	/// <summary>
	/// Spawns money rewards.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Money")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : RewardSpawner
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int> Money;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Money")]
		public Dictionary<int, Range<int>>? MoneyPerLowTier;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Money")]
		public Dictionary<int, Range<int>>? MoneyPerHighTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> MoneyPerTierMultiplier = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public int RoundToMultiple = 1;

		/// <summary>
		/// Creates and returns a reward defined by this spawner.
		/// </summary>
		public override Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction)
		{
			int money = rand.Int32(Money);
			if (tierRange.HasValue)
			{
				Range<int> t = tierRange.GetValueOrDefault();
				int moneyFromTiers = 0;
				if (MoneyPerLowTier != null && MoneyPerLowTier.TryGetValue(t.Min, out var lowRange))
				{
					moneyFromTiers += rand.Int32(lowRange);
				}
				if (MoneyPerHighTier != null && MoneyPerHighTier.TryGetValue(t.Max, out var highRange))
				{
					moneyFromTiers += rand.Int32(highRange);
				}
				if (moneyFromTiers != 0)
				{
					moneyFromTiers = (int)Mathx.Round((float)moneyFromTiers * rand.Single(MoneyPerTierMultiplier));
				}
				money += moneyFromTiers;
			}
			money = (int)(Mathx.Round((float)money / (float)RoundToMultiple) * (float)RoundToMultiple);
			return new MoneyReward(mission, money);
		}
	}

	private readonly Mission _mission;

	/// <summary>
	/// Gets the amount of money to give to the player.
	/// </summary>
	[Serialize]
	public int Money { get; set; }

	/// <summary>
	/// Creates a new MoneyReward.
	/// </summary>
	public MoneyReward(Mission mission, int money)
	{
		if (mission == null)
		{
			throw new ArgumentNullException("mission");
		}
		_mission = mission;
		Money = money;
	}

	/// <summary>
	/// Reads a MoneyReward from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected MoneyReward(GenericSerialReader reader)
	{
		_mission = SerialState.CurrentOperation.GetCustomObject<Mission>();
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Money.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gives this reward to the player(s).
	/// </summary>
	public override void GiveReward(GameRoot game)
	{
		using TempList<PlayerState> players = TempList<PlayerState>.Alloc();
		game.GetHumanPlayerStates(players, deterministic: true);
		int amountPerPlayer = GetAmountPerPlayer(game);
		foreach (PlayerState player in players)
		{
			player.AddMoney(amountPerPlayer);
		}
	}

	/// <summary>
	/// Gets the text to display for this reward, or null if no text should be displayed for this reward.
	/// </summary>
	/// <param name="lerpT">A value between 0 and 1 that can be used to cause the reward display to "count up" to the actual reward amount.</param>
	public override string? GetRewardText(float lerpT, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		int money = GetScaledMoney(game);
		if (money > 0)
		{
			money = Mathx.Lerp(0, money, lerpT);
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml($"<img name='money' colored='true'/> +{money:n0}");
		}
		return null;
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public override void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		string text = GetRewardText(1f, game, implicitFame);
		if (text != null)
		{
			lines.Add((new SimpleTextProvider(text, null), Strings.KeyString("Hud/MoneyTip")));
		}
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["money"] = GetScaledMoney(game).ToXmlCostString();
	}

	/// <summary>
	/// Returns the value on which missions with this reward should be sorted when sorting by the specified type.
	/// </summary>
	public override int GetRewardSortValue(SortValueType valueType, GameRoot game, int implicitFame = 0)
	{
		if (valueType == SortValueType.Money)
		{
			return GetScaledMoney(game);
		}
		return 0;
	}

	/// <summary>
	/// Called after the reward is given but before the mission reward animation is played.
	/// </summary>
	public override void OnRewardPreAnimation(GameRoot game, out object? animInfo)
	{
		int amountPerPlayer = GetAmountPerPlayer(game);
		animInfo = amountPerPlayer;
		game.Gui.PlayerMoneyLabel.DisplayDelta -= amountPerPlayer;
	}

	/// <summary>
	/// Called when the mission reward animation is played, sometime after the reward is given.
	/// </summary>
	public override void OnRewardAnimation(GameRoot game, object? animInfo)
	{
		int amountPerPlayer = (int)animInfo;
		game.Gui.PlayerMoneyLabel.DisplayDelta += amountPerPlayer;
	}

	/// <summary>
	/// Returns the amount of money to reward after scaling for difficulty.
	/// </summary>
	private int GetScaledMoney(GameRoot game)
	{
		CareerGameModeManager mode = (CareerGameModeManager)game.Mode;
		float factor = mode.EconDifficulty.MoneyRewardFactor;
		if (mode.IsSalvagingDisabled)
		{
			factor *= mode.Rules.SalvagingDisabledMoneyRewardFactor;
		}
		ID<FactionRules>? faction = _mission.Faction;
		if (faction.HasValue)
		{
			ID<FactionRules> faction2 = faction.GetValueOrDefault();
			factor *= mode.GetCurrentReputationTitle(faction2).MissionMoneyRewardFactor;
		}
		return (int)((float)Money * factor);
	}

	/// <summary>
	/// Returns the amount of money that should be awarded to each player.
	/// </summary>
	private int GetAmountPerPlayer(GameRoot game)
	{
		return GetScaledMoney(game) / game.LogicalHumanPlayerCount;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 2340957;
	}
}
