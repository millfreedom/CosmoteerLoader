using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective to discover one or more specified points of interest which can be either doodads or landmarks.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DiscoverPOIs")]
internal class DiscoverPOIsObjective : Objective
{
	/// <summary>
	/// Stores the state of a point of interest that needs to be discovered.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class POIState
	{
		private readonly ObjectiveTargetDoodad<POIDoodad> p_doodad;

		/// <summary>
		/// Gets the POIDoodad that must be discovered.
		/// </summary>
		[Serialize]
		public ObjectiveTargetDoodad<POIDoodad> Doodad
		{
			get
			{
				return p_doodad;
			}
			[MemberNotNull("p_doodad")]
			init
			{
				p_doodad = value;
				p_doodad.Added += OnTargetDoodadAdded;
				p_doodad.Removed += OnTargetDoodadRemoved;
				if (p_doodad.TargetDoodad != null)
				{
					OnTargetDoodadAdded(null, p_doodad.TargetDoodad);
				}
			}
		}

		/// <summary>
		/// Gets whether the POI has been discovered.
		/// </summary>
		[Serialize(Optional = true)]
		public bool IsDiscovered
		{
			get;
			set
			{
				if (value != field)
				{
					field = value;
					if (field)
					{
						Discovered?.Invoke(this, EventArgs.Empty);
					}
				}
			}
		}

		/// <summary>
		/// Invoked when the POI has been discovered.
		/// </summary>
		public event EventHandler<EventArgs>? Discovered;

		/// <summary>
		/// Creates a POIState for the specified POIDoodad.
		/// </summary>
		public POIState(ObjectiveTargetDoodad<POIDoodad> doodad)
		{
			Doodad = doodad;
		}

		/// <summary>
		/// Called when the target doodad has been added to the current sim.
		/// </summary>
		private void OnTargetDoodadAdded(object? sender, POIDoodad poi)
		{
			poi.Discovered += OnDiscovered;
			IsDiscovered = !poi.IsUndiscovered;
		}

		/// <summary>
		/// Called when the target doodad has been removed from the current sim.
		/// </summary>
		private void OnTargetDoodadRemoved(object? sender, POIDoodad poi)
		{
			poi.Discovered -= OnDiscovered;
		}

		/// <summary>
		/// Called when the target doodad has been discovered.
		/// </summary>
		private void OnDiscovered(object? sender, EventArgs e)
		{
			IsDiscovered = true;
		}
	}

	/// <summary>
	/// Stores the state for a landmark that needs to be discovered.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class LandmarkState
	{
		private readonly ObjectiveTargetShip p_landmarkShip;

		/// <summary>
		/// Gets the landmark ship that must be discovered.
		/// </summary>
		[Serialize]
		public ObjectiveTargetShip LandmarkShip
		{
			get
			{
				return p_landmarkShip;
			}
			[MemberNotNull("p_landmarkShip")]
			init
			{
				p_landmarkShip = value;
				p_landmarkShip.ShipAdded += OnTargetShipAdded;
				p_landmarkShip.ShipRemoved += OnTargetShipRemoved;
				if (p_landmarkShip.TargetShip != null)
				{
					OnTargetShipAdded(null, p_landmarkShip.TargetShip);
				}
			}
		}

		/// <summary>
		/// Gets the Landmark component of the target ship, if it currently exists.
		/// </summary>
		public Landmark? Landmark { get; private set; }

		/// <summary>
		/// Gets whether the landmark ship has been discovered.
		/// </summary>
		[Serialize(Optional = true)]
		public bool IsDiscovered
		{
			get;
			set
			{
				if (value != field)
				{
					field = value;
					if (field)
					{
						Discovered?.Invoke(this, EventArgs.Empty);
					}
				}
			}
		}

		/// <summary>
		/// Invoked when the landmark has been discovered.
		/// </summary>
		public event EventHandler<EventArgs>? Discovered;

		/// <summary>
		/// Creates a LandmarkState for the specified landmark ship.
		/// </summary>
		public LandmarkState(ObjectiveTargetShip landmarkShip)
		{
			LandmarkShip = landmarkShip;
		}

		/// <summary>
		/// Called when the target ship has been added to the current sim.
		/// </summary>
		private void OnTargetShipAdded(object? sender, Ship targetShip)
		{
			Landmark = Cosmoteer.Ships.Special.Landmark.GetLandmark(targetShip);
			Landmark.Discovered += OnDiscovered;
			IsDiscovered = Landmark.IsDiscovered;
		}

		/// <summary>
		/// Called when the target ship has been removed from the current sim.
		/// </summary>
		private void OnTargetShipRemoved(object? sender, Ship targetShip)
		{
			Landmark.Discovered -= OnDiscovered;
			Landmark = null;
		}

		/// <summary>
		/// Called when the target ship has been discovered.
		/// </summary>
		private void OnDiscovered(object? sender, EventArgs e)
		{
			IsDiscovered = true;
		}
	}

	/// <summary>
	/// Spawns POI discovery objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DiscoverPOIs")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public MultiSpawnedObjectSearch[]? POITags;

		[Serialize(Optional = true)]
		[PortableHash]
		public MultiSpawnedObjectSearch[]? LandmarkTags;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int>? DiscoverCount;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? DiscoverCountFraction;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool ShowRealNames;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool GetTierFromTierField;

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			invalid = false;
			Range<int>? tier = null;
			DiscoverPOIsObjective ret = new DiscoverPOIsObjective(_GetDoodads(), _GetLandmarks());
			int totalCount = ret.Doodads.Count + ret.Landmarks.Count;
			if (totalCount <= 0)
			{
				return null;
			}
			Range<int>? discoverCount = DiscoverCount;
			if (discoverCount.HasValue)
			{
				Range<int> tc = discoverCount.GetValueOrDefault();
				ret.DiscoverCount = Mathx.Min(rand.Int32(tc), totalCount);
			}
			else
			{
				float? discoverCountFraction = DiscoverCountFraction;
				if (discoverCountFraction.HasValue)
				{
					float targetCountFraction = discoverCountFraction.GetValueOrDefault();
					ret.DiscoverCount = (int)Mathx.Ceiling((float)totalCount * targetCountFraction);
				}
			}
			ret.ShowRealNames = ShowRealNames;
			ret.Tier = tier;
			return ret;
			IEnumerable<ObjectiveTargetDoodad<POIDoodad>> _GetDoodads()
			{
				if (POITags != null)
				{
					MultiSpawnedObjectSearch[] pOITags = POITags;
					foreach (MultiSpawnedObjectSearch search in pOITags)
					{
						foreach (SimSpawner.SpawnedObject obj in objects.FindObjects(search, loc, rand))
						{
							_UpdateTierRange(obj.Location.Center);
							yield return new ObjectiveTargetDoodad<POIDoodad>(sim.Game, sim.MapNode.UniqueID, obj.UniqueID.Value);
						}
					}
				}
			}
			IEnumerable<ObjectiveTargetShip> _GetLandmarks()
			{
				if (LandmarkTags != null)
				{
					MultiSpawnedObjectSearch[] landmarkTags = LandmarkTags;
					foreach (MultiSpawnedObjectSearch search in landmarkTags)
					{
						foreach (SimSpawner.SpawnedObject obj in objects.FindObjects(search, loc, rand))
						{
							_UpdateTierRange(obj.Location.Center);
							yield return new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, obj.UniqueID.Value);
						}
					}
				}
			}
			void _UpdateTierRange(Vector2 objLoc)
			{
				if (GetTierFromTierField && sim.Mode is CareerSimModeManager mode)
				{
					int t = mode.TierFields.GetTier(objLoc);
					if (tier.HasValue)
					{
						Range<int> tierRange = tier.GetValueOrDefault();
						tier = new Range<int>(Mathx.Min(t, tierRange.Min), Mathx.Max(t, tierRange.Max));
					}
					else
					{
						tier = t;
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets the point of interest doodads that must be discovered.
	/// </summary>
	[Serialize]
	public List<POIState> Doodads { get; private set; }

	/// <summary>
	/// Gets the landmarks that must be discovered.
	/// </summary>
	[Serialize]
	public List<LandmarkState> Landmarks { get; private set; }

	/// <summary>
	/// Gets or sets the number of POIs and landmarks that must be discovered to complete this objective.
	/// </summary>
	[Serialize(Optional = true)]
	public int? DiscoverCount { get; set; }

	/// <summary>
	/// Gets or sets whether the real names of the doodads should be shown, even if they are undiscovered.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ShowRealNames { get; set; }

	/// <summary>
	/// Gets or sets the danger tier range for this objective.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? Tier { get; set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "DiscoverPOIs";

	/// <summary>
	/// Creates a new objective to discover the specified points of interest.
	/// </summary>
	public DiscoverPOIsObjective(IEnumerable<ObjectiveTargetDoodad<POIDoodad>> doodads, IEnumerable<ObjectiveTargetShip> landmarks)
	{
		if (doodads == null)
		{
			throw new ArgumentNullException("doodads");
		}
		if (landmarks == null)
		{
			throw new ArgumentNullException("landmarks");
		}
		Doodads = new List<POIState>();
		foreach (ObjectiveTargetDoodad<POIDoodad> doodad in doodads)
		{
			Doodads.Add(new POIState(doodad));
		}
		Landmarks = new List<LandmarkState>();
		foreach (ObjectiveTargetShip landmark in landmarks)
		{
			Landmarks.Add(new LandmarkState(landmark));
		}
		if (Doodads.Count == 0 && Landmarks.Count == 0)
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
		Doodads.Count.GetIntegrityHash(iHash);
		foreach (POIState state in Doodads)
		{
			state.Doodad.GetIntegrityHash(iHash);
			state.IsDiscovered.GetIntegrityHash(iHash);
		}
		Landmarks.Count.GetIntegrityHash(iHash);
		foreach (LandmarkState state2 in Landmarks)
		{
			state2.LandmarkShip.GetIntegrityHash(iHash);
			state2.IsDiscovered.GetIntegrityHash(iHash);
		}
		DiscoverCount.GetValueOrDefault().GetIntegrityHash(iHash);
		(Tier?.Min ?? 0).GetIntegrityHash(iHash);
		(Tier?.Max ?? 0).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		Range<int>? tier = Tier;
		if (tier.HasValue)
		{
			return tier.GetValueOrDefault();
		}
		Range<int>? ret = null;
		for (int i = 0; i < Doodads.Count; i++)
		{
			CareerGameModeManager.MapNodeData data = Doodads[i].Doodad.GameMode.GetMapNodeData(Doodads[i].Doodad.MapNode);
			tier = data.TierRange;
			if (tier.HasValue)
			{
				Range<int> tierRange = tier.GetValueOrDefault();
				ret = new Range<int>(Mathx.Min(tierRange.Min, ret?.Min ?? int.MaxValue), Mathx.Max(tierRange.Max, ret?.Max ?? int.MinValue));
			}
		}
		for (int j = 0; j < Landmarks.Count; j++)
		{
			CareerGameModeManager.MapNodeData data2 = Landmarks[j].LandmarkShip.GameMode.GetMapNodeData(Landmarks[j].LandmarkShip.MapNode);
			tier = data2.TierRange;
			if (tier.HasValue)
			{
				Range<int> tierRange2 = tier.GetValueOrDefault();
				ret = new Range<int>(Mathx.Min(tierRange2.Min, ret?.Min ?? int.MaxValue), Mathx.Max(tierRange2.Max, ret?.Max ?? int.MinValue));
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode? GetFirstMapNode(GameRoot game)
	{
		MapNode mapNode = Doodads.FirstOrDefault()?.Doodad.MapNode;
		if (mapNode == null)
		{
			LandmarkState? landmarkState = Landmarks.FirstOrDefault();
			if (landmarkState == null)
			{
				return null;
			}
			mapNode = landmarkState.LandmarkShip.MapNode;
		}
		return mapNode;
	}

	/// <summary>
	/// Returns the circle approximately identifying the location of this objective within the current simulation, or null if
	/// either the objective doesn't have a location or its location is within a different simulation.
	/// </summary>
	public override Circle? GetAreaLocation(GameRoot game)
	{
		return null;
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
		int count = Enumerable.Count(Doodads, (POIState s) => s.IsDiscovered) + Enumerable.Count(Landmarks, (LandmarkState s) => s.IsDiscovered);
		int discoverCount = DiscoverCount ?? (Doodads.Count + Landmarks.Count);
		return count >= discoverCount;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		int totalCount = Doodads.Count + Landmarks.Count;
		int discoverCount = DiscoverCount ?? totalCount;
		args["discover_count"] = discoverCount;
		args["discover_perc"] = (float)discoverCount / (float)totalCount * 100f;
	}

	/// <summary>
	/// Fixes the discovered states of any missing points of interest.
	/// </summary>
	public void FixMissingPOIDiscoveredStates()
	{
		foreach (POIState state in Doodads)
		{
			if (!state.Doodad.IsAlive)
			{
				state.IsDiscovered = true;
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		foreach (POIState state in Doodads)
		{
			state.Discovered += OnPOIDiscovered;
		}
		foreach (LandmarkState state2 in Landmarks)
		{
			state2.Discovered += OnPOIDiscovered;
		}
		if (!CheckCompleted())
		{
			OnDisplayLinesChanged();
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		foreach (POIState state in Doodads)
		{
			state.Discovered -= OnPOIDiscovered;
		}
		foreach (LandmarkState state2 in Landmarks)
		{
			state2.Discovered -= OnPOIDiscovered;
		}
	}

	/// <summary>
	/// Called when one of the POIs is discovered.
	/// </summary>
	private void OnPOIDiscovered(object? sender, EventArgs e)
	{
		if (!CheckCompleted())
		{
			OnDisplayLinesChanged();
		}
	}

	/// <summary>
	/// Checks if all POIs are discovered and, if so, completes this objective.
	/// </summary>
	/// <returns>True if all landmarks are discovered.</returns>
	private bool CheckCompleted()
	{
		int count = Enumerable.Count(Doodads, (POIState s) => s.IsDiscovered) + Enumerable.Count(Landmarks, (LandmarkState s) => s.IsDiscovered);
		int discoverCount = DiscoverCount ?? (Doodads.Count + Landmarks.Count);
		if (count >= discoverCount)
		{
			Complete();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		if (!ShowRealNames)
		{
			DisplayLine line = default;
			line.CanFocus = null;
			line.OnFocused = null;
			int count = Enumerable.Count(Doodads, (POIState s) => s.IsDiscovered) + Enumerable.Count(Landmarks, (LandmarkState l) => l.IsDiscovered);
			int discoverCount = DiscoverCount ?? (Doodads.Count + Landmarks.Count);
			line.State = ((count >= discoverCount) ? CompletionState.Completed : CompletionState.InProgress);
			ITextProvider baseText = Strings.KeyString("Objectives/DiscoverUnknown");
			if (discoverCount > 1 && Completion != CompletionState.Failed)
			{
				line.Text = Strings.KeyStringFmt("Objectives/CountableFmt", baseText, count, discoverCount);
			}
			else
			{
				line.Text = baseText;
			}
			lines.Add(line);
			return;
		}
		SortedDictionary<string, (int, int)> countsByName = new SortedDictionary<string, (int, int)>();
		foreach (POIState state in Doodads)
		{
			string name = state.Doodad.GetTargetName(game.Sim);
			countsByName.TryGetValue(name, out var counts);
			counts.Item1++;
			if (state.IsDiscovered)
			{
				counts.Item2++;
			}
			countsByName[name] = counts;
		}
		foreach (LandmarkState state2 in Landmarks)
		{
			string name2 = state2.LandmarkShip.GetXmlTargetName(game.Sim);
			countsByName.TryGetValue(name2, out var counts2);
			counts2.Item1++;
			if (state2.IsDiscovered)
			{
				counts2.Item2++;
			}
			countsByName[name2] = counts2;
		}
		DisplayLine line2 = default;
		foreach (KeyValuePair<string, (int, int)> item in countsByName)
		{
			item.Deconstruct(out var key, out var value);
			(int, int) tuple = value;
			string name3 = key;
			int totalCount = tuple.Item1;
			int discoveredCount = tuple.Item2;
			line2.CanFocus = null;
			line2.OnFocused = null;
			line2.State = ((discoveredCount >= totalCount) ? CompletionState.Completed : CompletionState.InProgress);
			ITextProvider baseText2 = Strings.KeyStringFmt("Objectives/DiscoverFmt", name3);
			if (totalCount > 1 && Completion != CompletionState.Failed)
			{
				line2.Text = Strings.KeyStringFmt("Objectives/CountableFmt", baseText2, discoveredCount, totalCount);
			}
			else
			{
				line2.Text = baseText2;
			}
			lines.Add(line2);
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 5694628;
	}
}
