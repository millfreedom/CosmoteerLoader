using System;
using System.Collections;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Works with the parts manager to handle the status of a ship's contiguity.
/// Groups of contiguous parts are divided into "sets" for quicker searching.
/// </summary>
internal class StructureContiguityManager : CommonBaseContiguityManager<Part>
{
	private sealed class ShipSplitHandlers : IEnumerable<IShipSplitHandler>, IEnumerable, IDisposable
	{
		private readonly TempList<IShipSplitHandler> _handlers;

		public ShipSplitHandlers(Ship sourceShip, List<IShipSplitHandlerFactory> factories)
		{
			_handlers = TempList<IShipSplitHandler>.Alloc();
			_handlers.EnsureCapacity(factories.Count);
			foreach (IShipSplitHandlerFactory factory in factories)
			{
				_handlers.Add(factory.CreateHandler(sourceShip));
			}
		}

		public void Dispose()
		{
			foreach (IShipSplitHandler handler in _handlers)
			{
				handler.Dispose();
			}
			_handlers.Dispose();
		}

		public List<IShipSplitHandler>.Enumerator GetEnumerator()
		{
			return _handlers.GetEnumerator();
		}

		IEnumerator<IShipSplitHandler> IEnumerable<IShipSplitHandler>.GetEnumerator()
		{
			return GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}
	}

	private readonly List<IShipSplitHandlerFactory> _shipSplitHandlerFactories = new List<IShipSplitHandlerFactory>();

	/// <summary>
	/// Gets whether the ship is currently in the process of splitting into one or more additional ships.
	/// </summary>
	public bool IsSplitting { get; private set; }

	/// <summary>
	/// Invoked when a new ship is about to be split off from this ship.
	/// </summary>
	public event Action<Ship, Ship>? ShipSplitting;

	/// <summary>
	/// Invoked when a new ship is split off from this ship.
	/// </summary>
	public event Action<Ship, Ship>? ShipSplit;

	/// <summary>
	/// Creates the contiguity manager.
	/// </summary>
	public StructureContiguityManager(Ship ship)
		: base(ship, (CommonBasePartsManager<Part>)ship.Parts)
	{
		FixedUpdateBucket = 9;
		FixedUpdatingEnabled = false;
		ship.Components.Add(this);
	}

	public void RegisterShipSplitHandlerFactory(IShipSplitHandlerFactory factory)
	{
		_shipSplitHandlerFactories.Add(factory);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		UpdateContiguity();
		if (!IsContiguous)
		{
			SplitIntoNewShips();
		}
		FixedUpdatingEnabled = false;
	}

	/// <summary>
	/// Splits the non-contiguous parts of this ship into the specified newly-created ship.
	/// </summary>
	private void SplitIntoNewShips()
	{
		IsSplitting = true;
		TempList<Ship?> newShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		try
		{
			using TempList<(Part, Ship)> parts = TempList<(Part, Cosmoteer.Ships.Ship)>.Alloc();
			using TempList<ShipCrew> crews = TempList<ShipCrew>.Alloc();
			using TempList<Door> doors = TempList<Door>.Alloc();
			using ShipSplitHandlers handlers = new ShipSplitHandlers(Ship, _shipSplitHandlerFactories);
			Ship.PartNetworks.BeginBatchOperation();
			foreach (ContiguousPartsSet<Part> set in GetAllSets())
			{
				if (set.ContiguityNumber != OriginContiguityNumber && set.Count != 0)
				{
					Ship newShip = _GetNewShip(set.ContiguityNumber);
					for (int i = 0; i < set.Count; i++)
					{
						parts.Add((set[i], newShip));
					}
				}
			}
			foreach (var (part, newShip2) in parts)
			{
				if (part.CrewPresent != null)
				{
					crews.AddRange(part.CrewPresent);
				}
				doors.AddRange(part.GetDoors());
				foreach (IShipSplitHandler handler in handlers)
				{
					handler.OnPartSplitting(part, newShip2);
				}
				Ship.Parts.RemovePart(part, PartsManager.CrewAction.None, destroyed: true, removeDoors: false, (PartReplacementInfo?)null);
				part.Flags &= ~PartFlags.SpawnedFromDestroyed;
				newShip2.Parts.AddPart(part);
				foreach (Door door in doors)
				{
					Ship.Doors.RemoveDoor(door, destroyed: true);
					newShip2.Doors.AddDoor(door);
				}
				doors.Clear();
				foreach (ShipCrew crew in crews)
				{
					if (crew.Soul.HomeShip == Ship)
					{
						Ship.Crew.UnassignCrew(crew.Soul, killed: true, removeFromJob: false);
						newShip2.Crew.AssignCrew(crew.Soul);
					}
					Ship.Crew.RemoveCrew(crew, unregisterWithSim: false);
					newShip2.Crew.AddCrew(crew, registerWithSim: false);
				}
				crews.Clear();
				foreach (IShipSplitHandler handler2 in handlers)
				{
					handler2.OnPartSplit(part, newShip2);
				}
			}
			foreach (CrewSoul crew2 in Ship.Crew.Assigned)
			{
				Job job = crew2.Job;
				if (job != null && job.Ship != Ship)
				{
					job.UnassignCrew(crew2);
				}
			}
			Ship.Physics.ForceUpdateFixtures();
			MarkAsContiguous();
			Ship.PartNetworks.EndBatchOperation();
			foreach (Ship newShip3 in newShips)
			{
				foreach (CrewSoul crew3 in newShip3.Crew.Assigned)
				{
					Job job2 = crew3.Job;
					if (job2 != null && job2.Ship != newShip3)
					{
						job2.UnassignCrew(crew3);
					}
				}
				newShip3.MatchBlueprintsToPhysical(matchDestroyed: false);
				for (int layer = 0; layer < newShip3.DecalLayers.Length; layer++)
				{
					newShip3.DecalLayers[layer].CopyDecalsFrom(Ship.DecalLayers[layer], replaceExisting: false, onlyNeeded: true);
				}
				newShip3.Metadata.CopyAestheticsFrom(Ship.Metadata);
				newShip3.Physics.ForceUpdateFixtures();
				Body newBody = newShip3.Physics.Body;
				Body ourBody = Ship.Physics.Body;
				newBody.Position = ourBody.Position;
				newBody.Rotation = ourBody.Rotation;
				newBody.LinearVelocity = ourBody.GetLinearVelocityFromWorldPoint(newBody.WorldCenter);
				newBody.AngularVelocity = ourBody.AngularVelocity;
				newShip3.Physics.PhysicsWrapper.CopyInterpolationFrom(Ship.Physics.PhysicsWrapper);
				newShip3.Metadata.FlightDirection = Ship.Metadata.FlightDirection;
				newShip3.Metadata.DefaultAttackRadius = Ship.Metadata.DefaultAttackRadius;
				newShip3.Metadata.DefaultAttackRotation = Ship.Metadata.DefaultAttackRotation;
				newShip3.Metadata.DefaultAttackFollowAngle = Ship.Metadata.DefaultAttackFollowAngle;
				newShip3.Metadata.CullPartMetadata();
				if (newShip3.Commands.HasSignificantCommandParts && Ship.AI != null)
				{
					newShip3.AI = Ship.AI.Clone();
				}
				newShip3.StructureContiguity.MarkAsContiguous();
				Sim.Ships.RefreshShipPosition(newShip3);
				newShip3.PartNetworks.EndBatchOperation();
				ShipSplit?.Invoke(Ship, newShip3);
			}
			Sim.Mode.OnShipSplit(Ship, newShips);
			Game?.EventHub.OnShipSplit(Ship, newShips);
			IsSplitting = false;
		}
		finally
		{
			if (newShips != null)
			{
				((IDisposable)newShips).Dispose();
			}
		}
		Ship _GetNewShip(int contiguityNum)
		{
			if (contiguityNum > OriginContiguityNumber)
			{
				contiguityNum--;
			}
			while (contiguityNum >= newShips.Count)
			{
				newShips.Add(null);
			}
			Ship ship = newShips[contiguityNum];
			if (ship != null)
			{
				return ship;
			}
			ship = (newShips[contiguityNum] = Cosmoteer.Ships.Ship.CloneEmptyFrom(Ship, Rand.UInt64()));
			Sim.Ships.Add(ship, giveDefaultCommand: false, reseedShipRand: false);
			ship.Metadata.CopyPartMetadataFrom(Ship.Metadata);
			ship.Roles.CopyRolesFrom(Ship.Roles);
			ship.SelfInvulnerable = Ship.SelfInvulnerable;
			ship.PartNetworks.BeginBatchOperation();
			ShipSplitting?.Invoke(Ship, ship);
			return ship;
		}
	}

	/// <summary>
	/// Called when a part is added to the ship.
	/// </summary>
	protected override void OnPartAdded(Part part)
	{
		base.OnPartAdded(part);
		FixedUpdatingEnabled = true;
	}

	/// <summary>
	/// Called when a part is about to be removed from the ship.
	/// </summary>
	protected override void OnPartRemoving(object? _, PartRemovalArgs<Part> args)
	{
		base.OnPartRemoving(_, args);
		FixedUpdatingEnabled = true;
	}
}
