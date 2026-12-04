using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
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
/// Rewards the player(s) a specific amount of faction reputation for one or more factions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Reputation")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class ReputationReward : Reward
{
	/// <summary>
	/// Spawns faction reputation rewards.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Reputation")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : RewardSpawner
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public ID<FactionRules>? Faction;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int> Reputation;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Reputation")]
		public Dictionary<int, Range<int>>? ReputationPerLowTier;

		[Serialize(Optional = true)]
		[PortableHash]
		[KeyValuePairNames(Key = "Tier", Value = "Reputation")]
		public Dictionary<int, Range<int>>? ReputationPerHighTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> ReputationPerTierMultiplier = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public int RoundToMultiple = 1;

		/// <summary>
		/// Creates a returns a reward defined by this spawner.
		/// </summary>
		public override Reward? CreateReward(Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, Range<int>? tierRange, ID<FactionRules>? faction)
		{
			ID<FactionRules>? iD = Faction ?? faction;
			if (iD.HasValue)
			{
				ID<FactionRules> fac = iD.GetValueOrDefault();
				int rep = rand.Int32(Reputation);
				if (tierRange.HasValue)
				{
					Range<int> t = tierRange.GetValueOrDefault();
					int repFromTiers = 0;
					if (ReputationPerLowTier != null && ReputationPerLowTier.TryGetValue(t.Min, out var lowRepRange))
					{
						repFromTiers += rand.Int32(lowRepRange);
					}
					if (ReputationPerHighTier != null && ReputationPerHighTier.TryGetValue(t.Max, out var highRepRange))
					{
						repFromTiers += rand.Int32(highRepRange);
					}
					if (repFromTiers != 0)
					{
						repFromTiers = (int)Mathx.Round((float)repFromTiers * rand.Single(ReputationPerTierMultiplier));
					}
					rep += repFromTiers;
				}
				rep = (int)(Mathx.Round((float)rep / (float)RoundToMultiple) * (float)RoundToMultiple);
				return new ReputationReward(rep, fac);
			}
			return null;
		}
	}

	/// <summary>
	/// Gets or sets the amount of reputation to reward to the player.
	/// </summary>
	[Serialize]
	public int Reputation { get; set; }

	/// <summary>
	/// Gets or sets the faction associated with the reputation being given, or null if there is not a single faction.
	/// </summary>
	[Serialize(Optional = true)]
	public ID<FactionRules> Faction { get; set; }

	/// <summary>
	/// Creates a new ReputationReward.
	/// </summary>
	public ReputationReward(int reputation, ID<FactionRules> faction)
	{
		Reputation = reputation;
		Faction = faction;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Reputation.GetIntegrityHash(iHash);
		Faction.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gives this reward to the player(s).
	/// </summary>
	public override void GiveReward(GameRoot game)
	{
		CareerGameModeManager gameMode = (CareerGameModeManager)game.Mode;
		gameMode.AddFactionReputation(Faction, GetTotalAmount(game));
	}

	/// <summary>
	/// Gets the text to display for this reward, or null if no text should be displayed for this reward.
	/// </summary>
	/// <param name="lerpT">A value between 0 and 1 that can be used to cause the reward display to "count up" to the actual reward amount.</param>
	public override string GetRewardText(float lerpT, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		FactionRules fr = GameApp.Rules.GetFactionRules(Faction);
		int rep = GetTotalAmount(game);
		if (rep < 0)
		{
			return fr.TextIconXml + $" <bad>{rep:n0}</bad>";
		}
		return fr.TextIconXml + $" <good>+{rep:n0}</good>";
	}

	/// <summary>
	/// Fills the specified list with all of the reward lines that should be displayed.
	/// </summary>
	public override void GetDisplayLines(List<(ITextProvider Text, ITextProvider? Tooltip)> lines, GameRoot game, Dictionary<int, int>? implicitFame = null)
	{
		FactionRules fr = GameApp.Rules.GetFactionRules(Faction);
		ITextProvider tooltip = Strings.KeyStringFmt("Hud/ReputationTipFmt", fr.NameKey);
		string text = GetRewardText(1f, game);
		lines.Add((new SimpleTextProvider(text, null), tooltip));
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		args["reputation"] = GetRewardText(1f, game);
	}

	/// <summary>
	/// Returns the value on which missions with this reward should be sorted when sorting by the specified type.
	/// </summary>
	public override int GetRewardSortValue(SortValueType valueType, GameRoot game, int implicitFame = 0)
	{
		if (valueType == SortValueType.Reputation)
		{
			return GetTotalAmount(game);
		}
		return 0;
	}

	/// <summary>
	/// Gets the total amount of reputation to give to the player.
	/// </summary>
	private int GetTotalAmount(GameRoot game)
	{
		CareerGameModeManager gameMode = (CareerGameModeManager)game.Mode;
		return (int)((float)Reputation * gameMode.EconDifficulty.ReputationRewardFactor);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this reward.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 84153435;
	}
}
