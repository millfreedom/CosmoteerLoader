using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// A part sub-component that allows crew to enter and exit the ship.
/// </summary>
internal class Airlock : OperationalPartComponent, IResourceSink
{
	private static readonly ConditionalWeakTable<Ship, List<Airlock>> s_shipAirlocks = new ConditionalWeakTable<Ship, List<Airlock>>();

	private static readonly ConditionalWeakTable<Part, Airlock> s_partAirlocks = new ConditionalWeakTable<Part, Airlock>();

	private static readonly ConditionalWeakTable<ContiguousPathSet, List<Airlock>> s_pathSetAirlocks = new ConditionalWeakTable<ContiguousPathSet, List<Airlock>>();

	/// <summary>
	/// Gets the rules for this airlock component.
	/// </summary>
	public new AirlockRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<AirlockRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the ship-relative location of this airlock's enter/exit point.
	/// </summary>
	public Vector2 LocalEnterExitPoint => Part.TransformPointFromRules(Rules.EnterExitPoint);

	/// <summary>
	/// Gets the deterministic world-relative location of this airlock's enter/exit point.
	/// </summary>
	public Vector2 DetWorldEnterExitPoint => Ship.DetTransformPointToWorld(LocalEnterExitPoint);

	/// <summary>
	/// Gets the visual world-relative location of this airlock's enter/exit point.
	/// </summary>
	public Vector2 VisualWorldEnterExitPoint => Ship.TransformPointToWorld(LocalEnterExitPoint);

	/// <summary>
	/// Gets the ship-relative UI tile rect for this storage.
	/// </summary>
	public Rect UITileRect
	{
		get
		{
			Rect? uITileRect = Rules.UITileRect;
			if (uITileRect.HasValue)
			{
				Rect r = uITileRect.GetValueOrDefault();
				return Part.Rules.GetShipRelativeRect(r, Part.Location, Part.Rotation, Part.FlipX);
			}
			return Part.PhysicalRect;
		}
	}

	/// <summary>
	/// Gets the type of resource consumed by this sink.
	/// </summary>
	ID<ResourceRules> IResourceSink.ResourceType => default;

	/// <summary>
	/// Gets whether this sink is able to receive multiple types of resources simultaneously.
	/// </summary>
	bool IResourceSink.AllowMultipleReceivedTypes => true;

	/// <summary>
	/// Gets whether deliveries to this sink should be included in the ship-wide resource deltas.
	/// </summary>
	bool IResourceSink.IncludeInShipDeltas => false;

	/// <summary>
	/// Creates a new airlock component.
	/// </summary>
	public Airlock(AirlockRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Should be called when a crew enters the ship via this airlock.
	/// </summary>
	public void OnCrewEnter()
	{
		PlayOneShotMediaEffects(Rules.CrewEnterEffects);
	}

	/// <summary>
	/// Should be called when a crew leaves the ship via this airlock.
	/// </summary>
	public void OnCrewLeave()
	{
		PlayOneShotMediaEffects(Rules.CrewLeaveEffects);
	}

	/// <summary>
	/// Throws the specified resources out this airlock as a nugget.
	/// </summary>
	public void EjectResources(ID<ResourceRules> resourceType, int amount, Action<Nugget>? onEjected = null)
	{
		Sim.EnqueueDeterministic(Ship.UniqueID, () =>
		{
			Vector2 v = DetWorldEnterExitPoint;
			Direction direction = DetWorldDirection + Rand.Angle(Rules.NuggetEjectDirection);
			Vector2 linearVelocity = Vector2.FromAngle(direction) * Rand.Single(Rules.NuggetEjectVelocity);
			linearVelocity += (Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(v);
			Nugget nugget = new Nugget(resourceType, amount, v, direction, NuggetFlags.None, linearVelocity);
			Sim.Nuggets.AddNugget(nugget);
			onEjected?.Invoke(nugget);
			CrewDestinationProximityToggle.GetOnPart(Part)?.OpenForDuration(Rules.NuggetEjectDoorOpenDuration);
		});
	}

	/// <summary>
	/// Returns all of the Airlock components attached to the specified ship.
	/// </summary>
	public static IEnumerable<Airlock> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipAirlocks.TryGetValue(ship, out List<Airlock> airlocks))
		{
			return airlocks;
		}
		return Enumerable.Empty<Airlock>();
	}

	/// <summary>
	/// Returns all Airlock components that are path-contiguous with the specified part.
	/// </summary>
	public static IEnumerable<Airlock> GetAllContiguousWith(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!s_shipAirlocks.TryGetValue(part.Ship, out List<Airlock> airlocks))
		{
			yield break;
		}
		for (int i = 0; i < airlocks.Count; i++)
		{
			Airlock a = airlocks[i];
			if (a.Part.HasPathTo(part))
			{
				yield return a;
			}
		}
	}

	/// <summary>
	/// Returns all Airlock components that are path-contiguous with the specified part.
	/// </summary>
	public static IEnumerable<Airlock> GetAllContiguousWith(Part part, IntVector2 theirCell)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!s_shipAirlocks.TryGetValue(part.Ship, out List<Airlock> airlocks))
		{
			yield break;
		}
		for (int i = 0; i < airlocks.Count; i++)
		{
			Airlock a = airlocks[i];
			if (a.Part.HasPathTo(part, theirCell))
			{
				yield return a;
			}
		}
	}

	/// <summary>
	/// Returns the Airlock that is approximately closest to (by crew path distance) and contiguous with the specified part, or null if there are no airlocks contiguous with that part.
	/// </summary>
	public static Airlock? GetNearestContiguousWith(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Ship ship = part.Ship;
		foreach (var item in ship.Paths.SearchPartsFrom(part.Rect, useTraffic: true, ship.Rules.MaxPartSearchIterations))
		{
			Part p = item.Part;
			Airlock a = GetOnPart(p);
			if (a != null)
			{
				return a;
			}
		}
		foreach (var item2 in ship.PathContiguity.SearchSetsFrom(part))
		{
			ContiguousPathSet set = item2.Set;
			if (s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list) && list.Count > 0)
			{
				return list[0];
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the Airlock that is approximately closest to (by crew path distance) and contiguous with the specified ship cell, or null if there are no airlocks contiguous with that cell.
	/// </summary>
	public static Airlock? GetNearestContiguousWith(Ship ship, IntVector2 cell)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (var item in ship.Paths.SearchPartsFrom(cell, useTraffic: true, ship.Rules.MaxPartSearchIterations))
		{
			Part p = item.Part;
			Airlock a = GetOnPart(p);
			if (a != null)
			{
				return a;
			}
		}
		foreach (var item2 in ship.PathContiguity.SearchSetsFrom(cell))
		{
			ContiguousPathSet set = item2.Set;
			if (s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list) && list.Count > 0)
			{
				return list[0];
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the airlock on the specified ship that is closest to the specified world-relative point, or null if the ship has no airlocks.
	/// </summary>
	public static Airlock? GetNearestOnShip(Ship ship, Vector2 worldPoint, Part? contiguousWithPart = null, IntVector2? contiguousWithCell = null)
	{
		Airlock closest = null;
		float closestSqrDist = float.PositiveInfinity;
		if (s_shipAirlocks.TryGetValue(ship, out List<Airlock> airlocks))
		{
			for (int i = 0; i < airlocks.Count; i++)
			{
				Airlock a = airlocks[i];
				float sqrDist = a.Part.DetWorldCenter.DistanceSquaredTo(in worldPoint);
				if (sqrDist < closestSqrDist && _CheckContiguity(a))
				{
					closest = a;
					closestSqrDist = sqrDist;
				}
			}
		}
		return closest;
		bool _CheckContiguity(Airlock airlock)
		{
			if (contiguousWithPart != null)
			{
				Part p = contiguousWithPart;
				if (contiguousWithCell.HasValue)
				{
					IntVector2 c = contiguousWithCell.GetValueOrDefault();
					return airlock.Part.HasPathTo(p, c);
				}
				return airlock.Part.HasPathTo(p);
			}
			return true;
		}
	}

	/// <summary>
	/// Returns the airlock on 'onShip' that is closest to (and provides access to) 'toShip', or null if there is no such airlock.
	/// </summary>
	public static Airlock? GetNearestToShip(Ship onShip, Ship toShip, Part? contiguousWithPart = null, IntVector2? contiguousWithCell = null)
	{
		return GetNearestOnShip(onShip, toShip.DetWorldCenter, contiguousWithPart, contiguousWithCell);
	}

	/// <summary>
	/// Returns whether there are any airlocks on the specified ship.
	/// </summary>
	public static bool HasOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipAirlocks.TryGetValue(ship, out List<Airlock> list))
		{
			return list.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is at least one airlock that is path-contiguous with the specified part.
	/// </summary>
	public static bool HasContiguousWith(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (part.Ship != null && s_shipAirlocks.TryGetValue(part.Ship, out List<Airlock> airlocks))
		{
			for (int i = 0; i < airlocks.Count; i++)
			{
				Airlock a = airlocks[i];
				if (a.Part.HasPathTo(part))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is at least one airlock that is path-contiguous with the specified part.
	/// </summary>
	public static bool HasContiguousWith(Part part, IntVector2 theirCell)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (part.Ship != null && s_shipAirlocks.TryGetValue(part.Ship, out List<Airlock> airlocks))
		{
			for (int i = 0; i < airlocks.Count; i++)
			{
				Airlock a = airlocks[i];
				if (a.Part.HasPathTo(part, theirCell))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the Airlock component attached to the specified part, or null if it has no Airlock.
	/// </summary>
	public static Airlock? GetOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partAirlocks.TryGetValue(part, out Airlock a))
		{
			return a;
		}
		return null;
	}

	/// <summary>
	/// Returns all of the Airlocks in the specified ContiguousPathSet.
	/// </summary>
	public static IEnumerable<Airlock> GetInPathSet(ContiguousPathSet set)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		if (s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list))
		{
			return list;
		}
		return Enumerable.Empty<Airlock>();
	}

	/// <summary>
	/// Returns an arbitrary Airlock in the specified ContiguousPathSet, or null there are none.
	/// </summary>
	public static Airlock? GetAnyInPathSet(ContiguousPathSet set)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		if (s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list) && list.Count > 0)
		{
			return list[0];
		}
		return null;
	}

	/// <summary>
	/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
	/// </summary>
	int IResourceSink.GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
	{
		return int.MaxValue;
	}

	/// <summary>
	/// Returns the destination to which crew should go to deliver resources to this sink.
	/// </summary>
	Destination IResourceSink.GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
	{
		return new Destination(Part);
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should deliver to this sink,
	/// or null if they should not deliver to this sink.
	/// </summary>
	int? IResourceSink.GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
	{
		int p;
		if (Ship.Rules.AssociateEjectNuggetJobWithPart.HasValue)
		{
			PriorityKey key = new PriorityKey(Ship.Rules.AssociateEjectNuggetJobWithPart.Value, ResourceTransferJob.FakeEjectJobComponentID);
			if (role == null || !role.Priorities.TryGetValue(key, out p))
			{
				p = Ship.Rules.DefaultEjectNuggetPriority;
			}
		}
		else
		{
			p = Ship.Rules.DefaultEjectNuggetPriority;
		}
		if (p <= 0)
		{
			return null;
		}
		return p;
	}

	/// <summary>
	/// Gets the priority at which resources are consumed by this sink.
	/// Resources can only be supplied to this source from a resource source of lesser priority.
	/// This is expected to not change during the lifetime of this sink.
	/// </summary>
	int IResourceSink.GetSortPriority(bool externalDelivery, MPValueType valueType)
	{
		return 0;
	}

	/// <summary>
	/// Attempts to receive the specified type and amount of resources.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	int IResourceSink.ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound)
	{
		EjectResources(resourceType, amount);
		return amount;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		s_partAirlocks.Add(Part, this);
		List<Airlock> airlocks = s_shipAirlocks.GetValue(Ship, (Ship _) => new List<Airlock>());
		airlocks.Add(this);
		IntVector2 ourCell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(LocalEnterExitPoint);
		if (Part.ContiguousPathSets != null)
		{
			foreach (var (set, r) in Part.ContiguousPathSets)
			{
				if (r.Contains(in ourCell))
				{
					List<Airlock> list = s_pathSetAirlocks.GetValue(set, (ContiguousPathSet _) => new List<Airlock>());
					list.Add(this);
				}
			}
		}
		Part.AddedToContiguousPathSet += OnPathSetAdded;
		Part.RemovedFromContiguousPathSet += OnPathSetRemoved;
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (!s_partAirlocks.Remove(Part))
		{
			throw new InvalidOperationException("Was not associated with a part.");
		}
		if (!s_shipAirlocks.TryGetValue(Ship, out List<Airlock> airlocks) || !airlocks.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a ship.");
		}
		IntVector2 ourCell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(LocalEnterExitPoint);
		if (Part.ContiguousPathSets != null)
		{
			foreach (var (set, r) in Part.ContiguousPathSets)
			{
				if (r.Contains(in ourCell) && (!s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list) || !list.Remove(this)))
				{
					throw new InvalidOperationException("Wasn't associated with a contiguous path set.");
				}
			}
		}
		Part.AddedToContiguousPathSet -= OnPathSetAdded;
		Part.RemovedFromContiguousPathSet -= OnPathSetRemoved;
	}

	/// <summary>
	/// Called when this airlock's part is added to a ContiguousPathSet.
	/// </summary>
	private void OnPathSetAdded(ContiguousPathSet set, IntRect r)
	{
		if (r.Contains(Cosmoteer.Ships.Ship.GetCellFromShipLoc(LocalEnterExitPoint)))
		{
			List<Airlock> list = s_pathSetAirlocks.GetValue(set, (ContiguousPathSet _) => new List<Airlock>());
			list.Add(this);
		}
	}

	/// <summary>
	/// Called when this airlock's part is removed from a ContiguousPathSet.
	/// </summary>
	private void OnPathSetRemoved(ContiguousPathSet set, IntRect r)
	{
		if (r.Contains(Cosmoteer.Ships.Ship.GetCellFromShipLoc(LocalEnterExitPoint)) && (!s_pathSetAirlocks.TryGetValue(set, out List<Airlock> list) || !list.Remove(this)))
		{
			throw new InvalidOperationException("Wasn't associated with the contiguous path set.");
		}
	}
}
