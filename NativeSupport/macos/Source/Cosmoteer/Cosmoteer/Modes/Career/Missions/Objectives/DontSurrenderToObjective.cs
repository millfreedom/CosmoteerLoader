using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective to defeat a specific ship or ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DontSurrenderTo")]
internal class DontSurrenderToObjective : Objective
{
	/// <summary>
	/// Spawns defeat ship mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DontSurrenderTo")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize]
		[PortableHash]
		public MultiSpawnedObjectSearch TargetsTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int>? TargetCount;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? TargetCountFraction;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool MissionInvalidIfZeroTargets;

		[Serialize(Optional = true)]
		[PortableHash]
		public TierCombine TierCombineMode = TierCombine.None;

		[Serialize(Optional = true)]
		[PortableHash]
		public int TierOffset;

		[Serialize(Optional = true)]
		public bool ListTargetsIndividually;

		[Serialize(Optional = true)]
		public bool DisplayTextDisabled;

		[Serialize(Optional = true)]
		public string? OverrideDisplayFormatKey;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			List<ObjectiveTargetShip> targets = new List<ObjectiveTargetShip>();
			foreach (SimSpawner.SpawnedObject obj in objects.FindObjects(TargetsTag, loc, rand))
			{
				targets.Add(new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, obj.UniqueID.Value));
			}
			if (targets.Count == 0)
			{
				invalid = MissionInvalidIfZeroTargets;
				return null;
			}
			DontSurrenderToObjective ret = new DontSurrenderToObjective(targets);
			Range<int>? targetCount = TargetCount;
			if (targetCount.HasValue)
			{
				Range<int> tc = targetCount.GetValueOrDefault();
				ret.AllowedSurrendersCount = Mathx.Min(rand.Int32(tc), targets.Count);
			}
			else
			{
				float? targetCountFraction = TargetCountFraction;
				if (targetCountFraction.HasValue)
				{
					float targetCountFraction2 = targetCountFraction.GetValueOrDefault();
					ret.AllowedSurrendersCount = (int)Mathx.Ceiling((float)targets.Count * targetCountFraction2);
				}
			}
			ret.ListTargetsIndividually = ListTargetsIndividually;
			ret.OverrideDisplayFormatKey = OverrideDisplayFormatKey;
			ret.TierCombineMode = TierCombineMode;
			ret.TierOffset = TierOffset;
			invalid = false;
			return ret;
		}
	}

	[Serialize(Alias = "TargetShips")]
	private readonly List<ObjectiveTargetShip> _targetShips;

	/// <summary>
	/// Gets the list of ships that must be defeated.
	/// </summary>
	public IReadOnlyList<ObjectiveTargetShip> TargetShips => _targetShips;

	/// <summary>
	/// Gets or sets the number of ships that that are allowed to be surrendered to before failing.
	/// </summary>
	[Serialize(Optional = true)]
	public int AllowedSurrendersCount { get; set; }

	/// <summary>
	/// Gets how the tiers of sub-objectives should be combined.
	/// </summary>
	[Serialize(Optional = true)]
	public TierCombine TierCombineMode { get; set; }

	/// <summary>
	/// Gets how many tiers should be added or subtracted from the calculated tier.
	/// </summary>
	[Serialize(Optional = true)]
	public int TierOffset { get; set; }

	/// <summary>
	/// Gets whether the each target ship is listed individually or combined into a single line.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ListTargetsIndividually { get; set; }

	/// <summary>
	/// Gets or sets the format key to use when displaying this objective's text, or null to use the default.
	/// </summary>
	[Serialize(Optional = true)]
	public string? OverrideDisplayFormatKey { get; set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "DontSurrenderTo";

	/// <summary>
	/// Creates a new objective to defeat the specified target ship.
	/// </summary>
	public DontSurrenderToObjective(List<ObjectiveTargetShip> targetShips)
	{
		if (targetShips == null)
		{
			throw new ArgumentNullException("targetShips");
		}
		_targetShips = targetShips;
		Completion = CompletionState.Completed;
	}

	/// <summary>
	/// Reads a DontSurrenderToObjective from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected DontSurrenderToObjective(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (Completion == CompletionState.InProgress)
		{
			Completion = CompletionState.Completed;
		}
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_targetShips.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _targetShips.Count; i++)
		{
			_targetShips[i].GetIntegrityHash(iHash);
		}
		AllowedSurrendersCount.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		Range<int>? ret = null;
		Range<int> valueAccumulator = default;
		for (int i = 0; i < _targetShips.Count; i++)
		{
			CombineTiers(curSim.Game, ref ret, _targetShips[i].GetTargetTier(curSim), TierCombineMode, ref valueAccumulator);
		}
		if (ret.HasValue)
		{
			Range<int> tierRange = ret.GetValueOrDefault();
			return new Range<int>(tierRange.Min + TierOffset, tierRange.Max + TierOffset);
		}
		return null;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		for (int i = 0; i < _targetShips.Count; i++)
		{
			if (!IsSurrenderedTo(_targetShips[i]))
			{
				return _targetShips[i].MapNode;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		if (Completion == CompletionState.Failed)
		{
			return false;
		}
		for (int i = 0; i < _targetShips.Count; i++)
		{
			if (!IsSurrenderedTo(_targetShips[i]))
			{
				MetaShip? targetMetaShip = _targetShips[i].TargetMetaShip;
				if (ship == targetMetaShip)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		if (_targetShips.Count == 1)
		{
			args["target_ship"] = _targetShips[0].GetXmlTargetName(game.Sim);
		}
		args["target_surrender_count"] = AllowedSurrendersCount;
		args["target_surrender_perc"] = (float)AllowedSurrendersCount / (float)_targetShips.Count * 100f;
		ID<FactionRules>? factionID = _targetShips.Select((ObjectiveTargetShip ots) => ots.GetTargetOriginalFaction(game.Sim)).Distinct().SoloOrDefault();
		if (factionID.HasValue)
		{
			FactionRules fr = GameApp.Rules.GetFactionRules(factionID.Value);
			if (fr != null)
			{
				args["target_faction"] = fr.NameKey;
				return;
			}
		}
		args["target_faction"] = Strings.GetText("Misc/None");
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		for (int i = 0; i < _targetShips.Count; i++)
		{
			_targetShips[i].SurrenderedTo += OnTargetShipSurrenderedTo;
		}
		if (!isLoading)
		{
			ObjectiveTargetShip surrenderedToShip = _targetShips.FirstOrDefault(IsSurrenderedTo);
			if (surrenderedToShip != null)
			{
				OnTargetShipSurrenderedTo(surrenderedToShip, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		for (int i = 0; i < _targetShips.Count; i++)
		{
			_targetShips[i].SurrenderedTo -= OnTargetShipSurrenderedTo;
		}
	}

	/// <summary>
	/// Called when the target ship has been killed.
	/// </summary>
	private void OnTargetShipSurrenderedTo(object? sender, EventArgs e)
	{
		int surrenderedToCount = Enumerable.Count(_targetShips, IsSurrenderedTo);
		if (surrenderedToCount > AllowedSurrendersCount)
		{
			Fail();
		}
		else
		{
			OnDisplayLinesChanged();
		}
	}

	private static bool IsSurrenderedTo(ObjectiveTargetShip ship)
	{
		return ship.HasAcceptedPlayerSurrender;
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		if (_targetShips.Count <= 1 || ListTargetsIndividually)
		{
			DisplayLine line = default;
			for (int i = 0; i < _targetShips.Count; i++)
			{
				ObjectiveTargetShip target = _targetShips[i];
				line.CanFocus = (GameRoot gameRoot) => target.CanFocus();
				line.OnFocused = (GameRoot gameRoot) =>
				{
					target.OnFocused();
				};
				line.Text = Strings.KeyStringFmt("Objectives/DontSurrenderToFmt", target.GetXmlTargetName(game.Sim));
				if (IsSurrenderedTo(target))
				{
					line.State = CompletionState.Failed;
				}
				else
				{
					line.State = ((parentState == CompletionState.Completed) ? CompletionState.Completed : CompletionState.InProgress);
				}
				lines.Add(line);
			}
			return;
		}
		DisplayLine line2 = default;
		line2.CanFocus = null;
		line2.OnFocused = null;
		int surrenderedToCount = Enumerable.Count(_targetShips, IsSurrenderedTo);
		if (surrenderedToCount > AllowedSurrendersCount)
		{
			line2.State = CompletionState.Failed;
		}
		else
		{
			line2.State = ((parentState == CompletionState.Completed) ? CompletionState.Completed : CompletionState.InProgress);
		}
		ITextProvider baseText;
		if (OverrideDisplayFormatKey != null)
		{
			using TempDictionary<string, object> args = TempDictionary<string, object>.Alloc();
			GetStringArgs(args, game);
			baseText = Strings.KeyStringNamedFmt(OverrideDisplayFormatKey, args);
		}
		else
		{
			baseText = Strings.KeyString("Objectives/DontSurrenderToShips");
		}
		if (Completion != CompletionState.Failed && AllowedSurrendersCount > 0)
		{
			line2.Text = Strings.KeyStringFmt("Objectives/CountableFmt", baseText, surrenderedToCount, AllowedSurrendersCount);
		}
		else
		{
			line2.Text = baseText;
		}
		lines.Add(line2);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 2386742;
	}
}
