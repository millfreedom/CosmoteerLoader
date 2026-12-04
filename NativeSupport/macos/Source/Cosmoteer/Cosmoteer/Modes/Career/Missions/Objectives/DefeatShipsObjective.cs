using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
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
[SerialDerivedType(TypeName = "DefeatShips")]
[SerialDerivedType(TypeName = "DestroyShips")]
internal class DefeatShipsObjective : Objective
{
	/// <summary>
	/// Spawns defeat ship mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DefeatShips")]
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
		public SpawnedObjectSearch? TargetAreaTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? TargetLandmarkTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool AutoDiscoverTargetArea;

		[Serialize(Optional = true)]
		[PortableHash]
		public TierCombine TierCombineMode;

		[Serialize(Optional = true)]
		[PortableHash]
		public int TierOffset;

		[Serialize(Optional = true)]
		public bool ListTargetsIndividually;

		[Serialize(Optional = true)]
		public string? OverrideDisplayFormatKey;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowNpcKills = true;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowSurrender = true;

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
			DefeatShipsObjective ret = new DefeatShipsObjective(targets);
			Range<int>? targetCount = TargetCount;
			if (targetCount.HasValue)
			{
				Range<int> tc = targetCount.GetValueOrDefault();
				ret.TargetCount = Mathx.Min(rand.Int32(tc), targets.Count);
			}
			else
			{
				float? targetCountFraction = TargetCountFraction;
				if (targetCountFraction.HasValue)
				{
					float targetCountFraction2 = targetCountFraction.GetValueOrDefault();
					ret.TargetCount = (int)Mathx.Ceiling((float)targets.Count * targetCountFraction2);
				}
			}
			if (TargetAreaTag != null)
			{
				ret.POIDoodadID = objects.FindObject(TargetAreaTag, loc, rand).UniqueID;
			}
			if (TargetLandmarkTag != null)
			{
				ret.LandmarkID = objects.FindObject(TargetLandmarkTag, loc, rand).UniqueID;
			}
			ret.DiscoverPOIWhenActivated = AutoDiscoverTargetArea;
			ret.TierCombineMode = TierCombineMode;
			ret.TierOffset = TierOffset;
			ret.ListTargetsIndividually = ListTargetsIndividually;
			ret.OverrideDisplayFormatKey = OverrideDisplayFormatKey;
			ret.AllowNpcKills = AllowNpcKills;
			ret.AllowSurrender = AllowSurrender;
			invalid = false;
			return ret;
		}
	}

	/// <summary>
	/// Serializes and deserializes generic read-only collections.
	/// </summary>
	[DefaultSerializer]
	public class ProtectShipsDeserializer : IGenericDeserializer
	{
		public bool CanRead(Type type)
		{
			return type == typeof(DefeatShipsObjective);
		}

		public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if (reader.ReadOptionalFromPath("Invert", defaultValue: false))
			{
				return reader.Read<ProtectShipsObjective>();
			}
			return reader.Read<DefeatShipsObjective>(ReadFlags.SkipCustomDeserializer);
		}
	}

	[Serialize(Alias = "TargetShips")]
	private readonly List<ObjectiveTargetShip> _targetShips;

	/// <summary>
	/// Gets the list of ships that must be defeated.
	/// </summary>
	public IReadOnlyList<ObjectiveTargetShip> TargetShips => _targetShips;

	/// <summary>
	/// Gets or sets the number of ships that must be defeated to complete this objective.
	/// </summary>
	[Serialize(Optional = true)]
	public int? TargetCount { get; set; }

	/// <summary>
	/// Gets the ID of the point of interest doodad that indicates the approximate area of the target, or null if there is none.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? POIDoodadID { get; set; }

	/// <summary>
	/// Gets the ID of the landmark that indicates the approximate area of the target, or null if there is none.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? LandmarkID { get; set; }

	/// <summary>
	/// Gets whether the point of interest doodad should be "discovered" immediately when this objective is activated (upon mission acceptance).
	/// </summary>
	[Serialize(Optional = true)]
	public bool DiscoverPOIWhenActivated { get; set; }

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
	/// Gets whether the player will receive credit if a target is killed by an NPC ship.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowNpcKills { get; set; } = true;

	/// <summary>
	/// Gets or sets the format key to use when displaying this objective's text, or null to use the default.
	/// </summary>
	[Serialize(Optional = true)]
	public string? OverrideDisplayFormatKey { get; set; }

	/// <summary>
	/// Gets or sets if the missions is accomplished when the target surrenders
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowSurrender { get; set; } = true;

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "DefeatShips";

	/// <summary>
	/// Creates a new objective to defeat the specified target ship.
	/// </summary>
	public DefeatShipsObjective(List<ObjectiveTargetShip> targetShips)
	{
		if (targetShips == null)
		{
			throw new ArgumentNullException("targetShips");
		}
		_targetShips = targetShips;
		if (targetShips.Count == 0)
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
		TargetCount.GetValueOrDefault().GetIntegrityHash(iHash);
		POIDoodadID.GetValueOrDefault().GetIntegrityHash(iHash);
		LandmarkID.GetValueOrDefault().GetIntegrityHash(iHash);
		DiscoverPOIWhenActivated.GetIntegrityHash(iHash);
		TierCombineMode.GetIntegrityHash(iHash);
		TierOffset.GetIntegrityHash(iHash);
		AllowNpcKills.GetIntegrityHash(iHash);
		AllowSurrender.GetIntegrityHash(iHash);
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
			if (!IsDefeated(_targetShips[i], forceIncludeNpcKills: true))
			{
				return _targetShips[i].MapNode;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public override Circle? GetAreaLocation(GameRoot game)
	{
		if (Completion != CompletionState.InProgress)
		{
			return null;
		}
		Circle? circle = _GetTargetsBoundingCircle();
		if (circle.HasValue)
		{
			return circle.GetValueOrDefault();
		}
		ObjectID? pOIDoodadID = POIDoodadID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id = pOIDoodadID.GetValueOrDefault();
			if (game.Sim.Doodads[id] is POIDoodad poi && (poi.IsExplored || DiscoverPOIWhenActivated))
			{
				return new Circle(poi.WorldLocation, poi.WorldUniformScale);
			}
		}
		pOIDoodadID = LandmarkID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id2 = pOIDoodadID.GetValueOrDefault();
			Ship ship = game.Sim.Ships[id2];
			if (ship != null && ship.IsWithinRadarOfLocalPlayer)
			{
				return new Circle(ship.WorldLocation, 0f);
			}
		}
		return null;
		Circle? _GetTargetsBoundingCircle()
		{
			Circle? ret = null;
			for (int i = 0; i < _targetShips.Count; i++)
			{
				if (!IsDefeated(_targetShips[i]))
				{
					Ship ship2 = _targetShips[i].TargetShip;
					if (ship2 != null && ship2.IsWithinRadarOfLocalPlayer)
					{
						if (ret.HasValue)
						{
							Circle c = ret.GetValueOrDefault();
							ret = Circle.BoundCircles(c, ship2.WorldBoundingCircle);
						}
						else
						{
							ret = ship2.WorldBoundingCircle;
						}
					}
				}
			}
			return ret;
		}
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		if (Completion != CompletionState.InProgress)
		{
			return false;
		}
		for (int i = 0; i < _targetShips.Count; i++)
		{
			if (!IsDefeated(_targetShips[i], forceIncludeNpcKills: true))
			{
				MetaShip value = ship;
				MetaShip? targetMetaShip = _targetShips[i].TargetMetaShip;
				if (value == targetMetaShip)
				{
					return true;
				}
			}
		}
		ObjectID uniqueID = ship.UniqueID;
		ObjectID? landmarkID = LandmarkID;
		if (uniqueID == landmarkID)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public override bool IsPOIAssociated(POIDoodad poi)
	{
		if (Completion == CompletionState.InProgress)
		{
			ObjectID uniqueID = poi.UniqueID;
			ObjectID? pOIDoodadID = POIDoodadID;
			if (!(uniqueID != pOIDoodadID))
			{
				for (int i = 0; i < _targetShips.Count; i++)
				{
					Ship? targetShip = _targetShips[i].TargetShip;
					if (targetShip != null && targetShip.IsWithinRadarOfLocalPlayer)
					{
						return false;
					}
				}
				return true;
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
		int targetCount = TargetCount ?? _targetShips.Count;
		args["target_count"] = targetCount;
		args["target_perc"] = (float)targetCount / (float)_targetShips.Count * 100f;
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
	/// Fills the specified dictionary with the amount of fame implicitly rewarded by this objective for each possible maximum fame value.
	/// </summary>
	/// <param name="implicitFame">A dictionary mapping maximum fame to earned fame for that maximum fame. May already have some fame in it which should be considered when updating it.</param>
	public override void GetImplicitFameReward(GameRoot game, Dictionary<int, int> implicitFame)
	{
		int targetCount = TargetCount ?? _targetShips.Count;
		if (targetCount < _targetShips.Count)
		{
			return;
		}
		for (int i = 0; i < _targetShips.Count; i++)
		{
			_targetShips[i].GetTargetFameInfo(game.Sim, out var targetFame, out var targetMaxFame, applyDifficultyScaling: true);
			if (targetFame != 0)
			{
				int implicitCount = implicitFame.GetCount(targetMaxFame);
				int curFame = ((CareerGameModeManager)game.Mode).PlayerFame + implicitCount;
				int newFame = Mathx.Min(targetFame + curFame, targetMaxFame);
				int fameDelta = Mathx.Max(newFame - curFame, 0);
				if (fameDelta > 0)
				{
					implicitFame[targetMaxFame] = implicitCount + fameDelta;
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified set with the allegiance indexes of the enemies that the player must fight for this objective.
	/// </summary>
	public override void GetEnemyAllegiances(SimRoot sim, HashSet<int> enemyAllegiances)
	{
		for (int i = 0; i < _targetShips.Count; i++)
		{
			ObjectiveTargetShip ots = _targetShips[i];
			if (!IsDefeated(ots, forceIncludeNpcKills: true))
			{
				int? targetAllegiance = ots.GetTargetAllegiance(sim);
				if (targetAllegiance.HasValue)
				{
					int allegiance = targetAllegiance.GetValueOrDefault();
					enemyAllegiances.Add(allegiance);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the mission should be acceptable by the player even if its prerequisites aren't satisfied.
	/// </summary>
	public override bool OverridePrereqs(GameRoot game)
	{
		if (base.OverridePrereqs(game))
		{
			return true;
		}
		int defeatedCount = 0;
		foreach (ObjectiveTargetShip target in _targetShips)
		{
			if (IsDefeated(target))
			{
				defeatedCount++;
			}
		}
		int targetCount = TargetCount ?? _targetShips.Count;
		return defeatedCount >= targetCount;
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		if (_targetShips.Count != 1 || !_targetShips[0].CanFocus())
		{
			ObjectID? pOIDoodadID = POIDoodadID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id = pOIDoodadID.GetValueOrDefault();
				if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false })
				{
					goto IL_0096;
				}
			}
			pOIDoodadID = LandmarkID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id2 = pOIDoodadID.GetValueOrDefault();
				return game.Sim.Ships[id2]?.IsWithinRadarOfLocalPlayer ?? false;
			}
			return false;
		}
		goto IL_0096;
		IL_0096:
		return true;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		if (_targetShips.Count == 1 && _targetShips[0].OnFocused())
		{
			return;
		}
		ObjectID? pOIDoodadID = POIDoodadID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id = pOIDoodadID.GetValueOrDefault();
			if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false } poi)
			{
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				poi.FocusCamera(playSound: false);
				return;
			}
		}
		pOIDoodadID = LandmarkID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id2 = pOIDoodadID.GetValueOrDefault();
			Ship ship = game.Sim.Ships[id2];
			if (ship != null && ship.IsWithinRadarOfLocalPlayer)
			{
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				ship.FocusCamera(playSound: false);
			}
		}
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
				line.Text = (AllowSurrender ? Strings.KeyStringFmt("Objectives/DefeatShipFmt", target.GetXmlTargetName(game.Sim)) : Strings.KeyStringFmt("Objectives/DestroyShipFmt", target.GetXmlTargetName(game.Sim)));
				if (IsDefeated(target))
				{
					line.State = CompletionState.Completed;
				}
				else if (target.IsAlive)
				{
					line.State = CompletionState.InProgress;
				}
				else
				{
					line.State = CompletionState.Failed;
				}
				line.CanFocus = (GameRoot g) => CanFocusDisplayLine(g, target);
				line.OnFocused = (GameRoot g) =>
				{
					OnDisplayLineFocused(g, target);
				};
				lines.Add(line);
			}
			return;
		}
		DisplayLine line2 = default;
		line2.CanFocus = CanFocusDisplayLine;
		line2.OnFocused = OnDisplayLineFocused;
		int targetCount = TargetCount ?? _targetShips.Count;
		int count = Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => IsDefeated(s));
		if (count >= targetCount)
		{
			line2.State = CompletionState.Completed;
		}
		else if (count + Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => s.IsAlive) < targetCount)
		{
			line2.State = CompletionState.Failed;
		}
		else
		{
			line2.State = CompletionState.InProgress;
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
			baseText = (AllowSurrender ? Strings.KeyString("Objectives/DefeatShips") : Strings.KeyString("Objectives/DestroyShips"));
		}
		if (Completion != CompletionState.Failed)
		{
			line2.Text = Strings.KeyStringFmt("Objectives/CountableFmt", baseText, count, targetCount);
		}
		else
		{
			line2.Text = baseText;
		}
		lines.Add(line2);
	}

	/// <summary>
	/// Returns whether the display line can be clicked by the player to focus on its location.
	/// </summary>
	private bool CanFocusDisplayLine(GameRoot game, ObjectiveTargetShip ship)
	{
		if (!ship.CanFocus())
		{
			ObjectID? pOIDoodadID = POIDoodadID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id = pOIDoodadID.GetValueOrDefault();
				if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false })
				{
					goto IL_007d;
				}
			}
			pOIDoodadID = LandmarkID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id2 = pOIDoodadID.GetValueOrDefault();
				return game.Sim.Ships[id2]?.IsWithinRadarOfLocalPlayer ?? false;
			}
			return false;
		}
		goto IL_007d;
		IL_007d:
		return true;
	}

	/// <summary>
	/// Called when the player clicks on the display line to focus on its location.
	/// </summary>
	protected void OnDisplayLineFocused(GameRoot game, ObjectiveTargetShip ship)
	{
		if (ship.OnFocused())
		{
			return;
		}
		ObjectID? pOIDoodadID = POIDoodadID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id = pOIDoodadID.GetValueOrDefault();
			if (game.Sim.Doodads[id] is POIDoodad { IsExplored: not false } poi)
			{
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				poi.FocusCamera(playSound: false);
				return;
			}
		}
		pOIDoodadID = LandmarkID;
		if (pOIDoodadID.HasValue)
		{
			ObjectID id2 = pOIDoodadID.GetValueOrDefault();
			Ship ship2 = game.Sim.Ships[id2];
			if (ship2 != null && ship2.IsWithinRadarOfLocalPlayer)
			{
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				ship2.FocusCamera(playSound: false);
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		if (DiscoverPOIWhenActivated)
		{
			ObjectID? pOIDoodadID = POIDoodadID;
			if (pOIDoodadID.HasValue)
			{
				ObjectID id = pOIDoodadID.GetValueOrDefault();
				if (game.Sim != null && game.Sim.Doodads[id] is POIDoodad poi)
				{
					poi.IsUndiscovered = false;
				}
			}
		}
		for (int i = 0; i < _targetShips.Count; i++)
		{
			_targetShips[i].Killed += OnTargetShipDefeated;
			if (AllowSurrender)
			{
				_targetShips[i].Surrendered += OnTargetShipDefeated;
			}
			else
			{
				_targetShips[i].ShipAdded += OnTargetShipAdded;
			}
		}
		if (!isLoading)
		{
			ObjectiveTargetShip killedShip = _targetShips.FirstOrDefault((ObjectiveTargetShip s) => IsDefeated(s, forceIncludeNpcKills: true));
			if (killedShip != null)
			{
				OnTargetShipDefeated(killedShip, EventArgs.Empty);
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
			_targetShips[i].Killed -= OnTargetShipDefeated;
			if (AllowSurrender)
			{
				_targetShips[i].Surrendered -= OnTargetShipDefeated;
			}
			else
			{
				_targetShips[i].ShipAdded -= OnTargetShipAdded;
			}
		}
	}

	/// <summary>
	/// Called when the target ship has been killed.
	/// </summary>
	private void OnTargetShipDefeated(object? sender, EventArgs e)
	{
		int targetCount = TargetCount ?? _targetShips.Count;
		int defeatedCount = Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => IsDefeated(s));
		if (defeatedCount >= targetCount)
		{
			Complete();
		}
		else if (defeatedCount + Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => !IsDefeated(s, forceIncludeNpcKills: true)) < targetCount)
		{
			Fail();
		}
		else
		{
			OnDisplayLinesChanged();
		}
	}

	private bool IsDefeated(ObjectiveTargetShip ship, bool forceIncludeNpcKills = false)
	{
		if (AllowSurrender && ship.HasSurrendered)
		{
			return true;
		}
		if (!ship.IsAlive)
		{
			if (!forceIncludeNpcKills && !ship.KilledByHumanPlayer)
			{
				return AllowNpcKills;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// For making sure that when we give the player and objective to kill a ship, that ship will not surrender or we allow surrendering
	/// </summary>
	private void OnTargetShipAdded(object? o, Ship ship)
	{
		if (AllowSurrender)
		{
			return;
		}
		ShipAI shipAI = ship.AI;
		if (shipAI == null)
		{
			return;
		}
		AIDialogueModule dModule = shipAI.GetCommsModule<AIDialogueModule>();
		if (dModule != null && dModule.GetChanceToSurrenderToPlayer(shipAI) > 0f)
		{
			if (shipAI.Parameters != null)
			{
				shipAI.Parameters.ChanceToConsiderSurrenderingToPlayer = 0f;
			}
			else
			{
				shipAI.Parameters = new AIParameters
				{
					ChanceToConsiderSurrenderingToPlayer = 0f
				};
			}
			dModule.WouldConsiderSurrenderingToPlayer = false;
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 2386741;
	}
}
