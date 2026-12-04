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
/// An objective to protect a specific ship or ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ProtectShips")]
internal class ProtectShipsObjective : Objective
{
	/// <summary>
	/// Spawns protect ship mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "ProtectShips")]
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
			ProtectShipsObjective ret = new ProtectShipsObjective(targets);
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
	/// Gets the list of ships that must be protected.
	/// </summary>
	public IReadOnlyList<ObjectiveTargetShip> TargetShips => _targetShips;

	/// <summary>
	/// Gets or sets the number of ships that must be protected to complete this objective.
	/// </summary>
	[Serialize(Optional = true)]
	public int? TargetCount { get; set; }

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
	public override string ScriptTypeName => "ProtectShips";

	/// <summary>
	/// Creates a new objective to protect the specified target ships.
	/// </summary>
	public ProtectShipsObjective(List<ObjectiveTargetShip> targetShips)
	{
		if (targetShips == null)
		{
			throw new ArgumentNullException("targetShips");
		}
		_targetShips = targetShips;
		Completion = CompletionState.Completed;
	}

	/// <summary>
	/// Reads a ProtectShipsObjective from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ProtectShipsObjective(GenericSerialReader reader)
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
		TargetCount.GetValueOrDefault().GetIntegrityHash(iHash);
		POIDoodadID.GetValueOrDefault().GetIntegrityHash(iHash);
		LandmarkID.GetValueOrDefault().GetIntegrityHash(iHash);
		DiscoverPOIWhenActivated.GetIntegrityHash(iHash);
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
			if (!IsDefeated(_targetShips[i]))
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
		if (Completion == CompletionState.Failed)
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
			return ret;
		}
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
			if (!IsDefeated(_targetShips[i]))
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
		if (Completion != CompletionState.Failed)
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
				line.Text = Strings.KeyStringFmt("Objectives/ProtectShipFmt", target.GetXmlTargetName(game.Sim));
				if (parentState != CompletionState.Completed)
				{
					line.State = (IsDefeated(target) ? CompletionState.Failed : CompletionState.InProgress);
				}
				else
				{
					line.State = ((!IsDefeated(target)) ? CompletionState.Completed : CompletionState.Failed);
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
		int count = Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => !IsDefeated(s));
		if (parentState != CompletionState.Completed)
		{
			line2.State = ((count < targetCount) ? CompletionState.Failed : CompletionState.InProgress);
		}
		else
		{
			line2.State = ((count >= targetCount) ? CompletionState.Completed : CompletionState.Failed);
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
			baseText = Strings.KeyString("Objectives/ProtectShips");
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
	private void OnDisplayLineFocused(GameRoot game, ObjectiveTargetShip ship)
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
		}
		if (!isLoading)
		{
			ObjectiveTargetShip defeatedShip = _targetShips.FirstOrDefault(IsDefeated);
			if (defeatedShip != null)
			{
				OnTargetShipDefeated(defeatedShip, EventArgs.Empty);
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
		}
	}

	/// <summary>
	/// Called when the target ship has been killed.
	/// </summary>
	private void OnTargetShipDefeated(object? sender, EventArgs e)
	{
		int targetCount = TargetCount ?? _targetShips.Count;
		int notDefeatedCount = Enumerable.Count(_targetShips, (ObjectiveTargetShip s) => !IsDefeated(s));
		if (notDefeatedCount < targetCount)
		{
			Fail();
		}
		else
		{
			OnDisplayLinesChanged();
		}
	}

	private static bool IsDefeated(ObjectiveTargetShip ship)
	{
		return !ship.IsAlive;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 2386743;
	}
}
