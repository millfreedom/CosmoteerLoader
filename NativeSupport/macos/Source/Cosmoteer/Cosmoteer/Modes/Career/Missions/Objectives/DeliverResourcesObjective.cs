using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career.Missions.Objectives;

/// <summary>
/// An objective to deliver a certain number of resources to a certain ship/station.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeliverResources")]
internal class DeliverResourcesObjective : CountableObjective
{
	/// <summary>
	/// Spawns deliver resources mission objectives.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DeliverResources")]
	[TrackMultipleReferences]
	[ReflectivePortableHashing(Explicit = true)]
	public class Spawner : ObjectiveSpawner
	{
		[PortableHash]
		public readonly List<ID<ResourceRules>> RandomResourceTypes;

		[Serialize]
		[PortableHash]
		public Range<int> Amount;

		[Serialize]
		[PortableHash]
		public SpawnedObjectSearch DeliveryLocationTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? SuggestedCollectionAreaTag;

		/// <summary>
		/// Reads a new Spawner from the specified reader.
		/// </summary>
		[GenericConstructor]
		public Spawner(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (reader.TryReadFromPath<ID<ResourceRules>>("ResourceType", out var resourceType))
			{
				int num = 1;
				List<ID<ResourceRules>> list = new List<ID<ResourceRules>>(num);
				CollectionsMarshal.SetCount(list, num);
				CollectionsMarshal.AsSpan(list)[0] = resourceType;
				RandomResourceTypes = list;
			}
			else
			{
				if (!reader.TryReadFromPath<List<ID<ResourceRules>>>("RandomResourceTypes", out var randomTypes))
				{
					throw new DeserializeException("A DeliverResources objective must specify either a 'ResourceType' or 'RandomResourceTypes' parameter.");
				}
				RandomResourceTypes = randomTypes;
			}
		}

		/// <summary>
		/// Creates and returns an objective defined by this spawner.
		/// </summary>
		protected override Objective? CreateObjectiveImpl(SimRoot sim, Mission mission, Rand rand, SpawnedObjectCollection objects, Vector2 loc, out bool invalid)
		{
			ID<ResourceRules> resourceType = rand.SelectElement(RandomResourceTypes);
			int amount = rand.Int32(Amount);
			SimSpawner.SpawnedObject toShip = objects.FindObject(DeliveryLocationTag, loc, rand);
			SimSpawner.SpawnedObject suggestedCollectionPOI = ((SuggestedCollectionAreaTag != null) ? objects.FindObject(SuggestedCollectionAreaTag, loc, rand) : null);
			invalid = false;
			return new DeliverResourcesObjective(resourceType, amount, new ObjectiveTargetShip(sim.Game, sim.MapNode.UniqueID, toShip.UniqueID.Value), (suggestedCollectionPOI != null) ? new ObjectiveTargetDoodad<POIDoodad>(sim.Game, sim.MapNode.UniqueID, suggestedCollectionPOI.UniqueID.Value) : null);
		}
	}

	private int _currentResources;

	/// <summary>
	/// Gets the type of resource to be delivered.
	/// </summary>
	[Serialize]
	public ID<ResourceRules> ResourceType { get; private set; }

	/// <summary>
	/// Gets the ship to which the resources should be delivered.
	/// </summary>
	[Serialize]
	public ObjectiveTargetShip ToShip { get; private set; }

	/// <summary>
	/// Gets the ID of the suggested point of interest to which the player should go to collect the required resources.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectiveTargetDoodad<POIDoodad>? SuggestedCollectionPOI { get; private set; }

	/// <summary>
	/// Gets the type name of this objective when used in scripts.
	/// </summary>
	public override string ScriptTypeName => "DeliverResources";

	/// <summary>
	/// Creates a new objective to deliver the specified type and amount of resources to the specified ship.
	/// </summary>
	public DeliverResourcesObjective(ID<ResourceRules> resourceType, int amount, ObjectiveTargetShip toShip, ObjectiveTargetDoodad<POIDoodad>? suggestedCollectionPOI = null)
	{
		if (toShip == null)
		{
			throw new ArgumentNullException("toShip");
		}
		ResourceType = resourceType;
		TargetCount = amount;
		ToShip = toShip;
		SuggestedCollectionPOI = suggestedCollectionPOI;
	}

	/// <summary>
	/// Generates the integrity hash for this objective.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		ResourceType.GetIntegrityHash(iHash);
		ToShip.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets the level of danger expected for this objective, or null if it is unknown or not expected to be dangerous.
	/// </summary>
	public override Range<int>? GetTierRange(SimRoot curSim)
	{
		return ToShip.GameMode.GetMapNodeData(ToShip.MapNode).TierRange;
	}

	/// <summary>
	/// Should be called while display lines for this objective are being displayed to refresh their appearance.
	/// </summary>
	public override void RefreshDisplayLines(GameRoot game)
	{
		int total = 0;
		foreach (Ship ship in game.Sim.Ships.HumanPlayerSignificantShips)
		{
			total += ship.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, MPValueType.Displayed);
			foreach (ResourceTransferJob rtj in ship.Resources.GetTransferJobs(autoJobs: false, manualJobs: true, MPValueType.Displayed))
			{
				if (rtj.ResourceType == ResourceType && rtj.Sink.Ship == ToShip.TargetShip)
				{
					total += rtj.ResourcesInHand;
				}
			}
		}
		if (total != _currentResources)
		{
			_currentResources = total;
			OnDisplayLinesChanged();
		}
	}

	/// <summary>
	/// Called while inactive to check to see if the objective and thus the mission has expired and should be removed from any list of available missions it is in.
	/// </summary>
	public override bool CheckExpired(GameRoot game)
	{
		if (Completion != CompletionState.Completed)
		{
			return !ToShip.IsAlive;
		}
		return false;
	}

	/// <summary>
	/// Returns the galaxy MapNode containing the location of this objective, or null if this objective doesn't have a location.
	/// </summary>
	public override MapNode GetFirstMapNode(GameRoot game)
	{
		return ToShip.MapNode;
	}

	/// <summary>
	/// Returns whether the countable display line can be clicked by the player to focus on its location.
	/// </summary>
	public override bool CanFocusDisplayLine(GameRoot game)
	{
		return ToShip.CanFocus();
	}

	/// <summary>
	/// Called when the player clicks on the countable display line to focus on its location.
	/// </summary>
	public override void OnDisplayLineFocused(GameRoot game)
	{
		ToShip.OnFocused();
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
		if (_currentResources < TargetCount - Count)
		{
			POIDoodad poi = SuggestedCollectionPOI?.TargetDoodad;
			if (poi != null && poi.IsExplored)
			{
				return new Circle(poi.WorldLocation, poi.WorldUniformScale);
			}
		}
		Ship ship = ToShip.TargetShip;
		if (ship != null && ship.IsWithinRadarOfLocalPlayer)
		{
			return ship.WorldBoundingCircle;
		}
		return null;
	}

	/// <summary>
	/// Returns whether the specified ship is associated with this objective.
	/// </summary>
	public override bool IsShipAssociated(MetaShip ship)
	{
		if (Completion == CompletionState.InProgress)
		{
			MetaShip? targetMetaShip = ToShip.TargetMetaShip;
			if (ship == targetMetaShip)
			{
				return _currentResources + Count >= TargetCount;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified point of interest is associated with this objective.
	/// </summary>
	public override bool IsPOIAssociated(POIDoodad poi)
	{
		if (SuggestedCollectionPOI?.TargetDoodad == poi)
		{
			return _currentResources + Count < TargetCount;
		}
		return false;
	}

	/// <summary>
	/// Puts any relevant named string arguments into the specified dictionary.
	/// </summary>
	public override void GetStringArgs(Dictionary<string, object?> args, GameRoot game)
	{
		base.GetStringArgs(args, game);
		ResourceRules rr = ResourceType.GetResourceRules();
		args["resource_type"] = rr.NameKey;
		args["resource_type_plural"] = rr.PluralNameKey ?? rr.NameKey;
		args["resource_icon"] = rr.TextIconXml;
		args["to_ship"] = ToShip.GetXmlTargetName(game.Sim);
	}

	/// <summary>
	/// Called when resources are picked up as part of a trade.
	/// </summary>
	public void OnResourceTradePickup(object? sender, ResourceTradeEventArgs e)
	{
		TradeType tradeType = e.TradeType;
		bool flag = ((tradeType == TradeType.Buy || tradeType == TradeType.PrePurchased) ? true : false);
		if (flag && e.ResourceType == ResourceType && e.SourceShip == ToShip.TargetShip)
		{
			TargetCount += e.Amount;
		}
	}

	/// <summary>
	/// Called when resources are delivered as part of a trade.
	/// </summary>
	public void OnResourceTradeDelivery(object? sender, ResourceTradeEventArgs e)
	{
		if (e.ResourceType == ResourceType && e.SinkShip == ToShip.TargetShip)
		{
			switch (e.TradeType)
			{
			case TradeType.Sell:
				Count += e.Amount;
				break;
			case TradeType.SellBack:
			case TradeType.PrePurchasedReturn:
				TargetCount -= e.Amount;
				break;
			case TradeType.NpcTrade:
			case TradeType.PrePurchased:
				break;
			}
		}
	}

	/// <summary>
	/// Will be called when this objective should register any event handlers it needs with the specified game.
	/// </summary>
	protected override void RegisterEvents(GameRoot game, bool isLoading)
	{
		game.EventHub.ResourceTradeDelivery += OnResourceTradeDelivery;
		game.EventHub.ResourceTradePickup += OnResourceTradePickup;
		ToShip.Killed += OnTargetShipKilled;
		if (!isLoading && !ToShip.IsAlive)
		{
			OnTargetShipKilled(null, null);
		}
	}

	/// <summary>
	/// Will be called when this objective should unregister any event handlers it has with the specified game.
	/// </summary>
	protected override void UnregisterEvents(GameRoot game)
	{
		game.EventHub.ResourceTradeDelivery -= OnResourceTradeDelivery;
		game.EventHub.ResourceTradePickup -= OnResourceTradePickup;
		ToShip.Killed -= OnTargetShipKilled;
	}

	/// <summary>
	/// Fills the specified list with all of the completion lines that should be displayed.
	/// </summary>
	protected override void GetDisplayLinesImpl(List<DisplayLine> lines, GameRoot game, CompletionState parentState)
	{
		ResourceRules rr = ResourceType.GetResourceRules();
		DisplayLine line = default;
		line.Text = Strings.KeyStringFmt("Objectives/GatherResourcesFmt", TargetCount, rr.TextIconXml, (TargetCount != 1) ? (rr.PluralNameKey ?? rr.NameKey) : rr.NameKey);
		line.Text = Strings.KeyStringFmt("Objectives/CountableFmt", line.Text, _currentResources + Count, TargetCount);
		line.State = ((_currentResources >= TargetCount - Count) ? CompletionState.Completed : CompletionState.InProgress);
		line.CanFocus = CanFocusSuggested;
		line.OnFocused = OnFocusSuggested;
		lines.Add(line);
		base.GetDisplayLinesImpl(lines, game, parentState);
	}

	/// <summary>
	/// Returns the display text that describes this objective.
	/// (The actual count and target will be appended after it if the TargetCount is greater than 1.)
	/// </summary>
	protected override ITextProvider GetDisplayText(GameRoot game)
	{
		ResourceRules rr = ResourceType.GetResourceRules();
		return Strings.KeyStringFmt("Objectives/DeliverResourcesFmt", TargetCount, rr.TextIconXml, (TargetCount != 1) ? (rr.PluralNameKey ?? rr.NameKey) : rr.NameKey, ToShip.GetXmlTargetName(game.Sim));
	}

	/// <summary>
	/// Called when the target ship has been killed.
	/// </summary>
	private void OnTargetShipKilled(object? sender, EventArgs? e)
	{
		Fail();
	}

	/// <summary>
	/// Returns whether the player can click on the collection objective line to focus on the suggested collection POI.
	/// </summary>
	private bool CanFocusSuggested(GameRoot game)
	{
		return (SuggestedCollectionPOI?.TargetDoodad)?.IsExplored ?? false;
	}

	/// <summary>
	/// Called when the player clicks on the collection objective line to focus on the suggested collection POI.
	/// </summary>
	private void OnFocusSuggested(GameRoot game)
	{
		POIDoodad poi = SuggestedCollectionPOI?.TargetDoodad;
		if (poi != null && poi.IsExplored)
		{
			poi.FocusCamera();
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this objective.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 24867;
	}
}
