using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to flee from nearby enemies.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIFleeFromEnemiesModule : AIStrategyModule
{
	[Serialize(Optional = true)]
	private bool _isFleeing;

	[Serialize(Optional = true)]
	private Time? _ftlAt;

	/// <summary>
	/// Gets the rules for this AIFleeFromEnemiesModule.
	/// </summary>
	public AIFleeFromEnemiesModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIFleeFromEnemiesModule with the specified rules.
	/// </summary>
	public AIFleeFromEnemiesModule(AIFleeFromEnemiesModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_isFleeing.GetIntegrityHash(iHash);
		(_ftlAt ?? Time.Zero).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		Vector2 ourCenter = ship.DetWorldCenter;
		float searchRange = Mathx.Min(_isFleeing ? Rules.FleeStopRange : Rules.FleeStartRange, ship.Sensors.RadarRadius);
		Circle searchCircle = new Circle(in ourCenter, searchRange);
		_isFleeing = false;
		using TempList<Ship> found = TempList<Ship>.Alloc();
		ship.Sim.Ships.DetFindIntersectingWith(searchCircle, found, approximate: false, false);
		Vector2 totalNormalAway = Vector2.Zero;
		foreach (Ship other in found)
		{
			if (other != ship && other.IsSignificant && other.IsEnemiesWith(ship))
			{
				totalNormalAway += (ourCenter - other.DetWorldCenter).Normalize();
				_isFleeing = true;
			}
		}
		if (_isFleeing)
		{
			if (Rules.RecallCrew && ship.Crew.OffShipAssigned.Count > 0)
			{
				foreach (ResourceTransferJob job in new List<ResourceTransferJob>(ship.Resources.GetTransferJobs(autoJobs: false)))
				{
					if (job.Source?.Ship != ship || job.Sink.Ship != ship)
					{
						job.Cancel();
					}
				}
				foreach (SalvageJob job2 in new List<SalvageJob>(ship.Resources.GetSalvageJobs(MPValueType.Confirmed)))
				{
					job2.Cancel(confirmed: true);
				}
			}
			if (!(ship.Commands.CurConfirmedCommand is FtlLocalJumpCommand))
			{
				Time logicalTime = ship.Sim.LogicalTime;
				Time? ftlAt = _ftlAt;
				if (logicalTime >= ftlAt)
				{
					ObjectID? ftlDestination = GetFtlDestination(ship);
					if (ftlDestination.HasValue)
					{
						ObjectID ftlDest = ftlDestination.GetValueOrDefault();
						ship.Commands.EnqueueCommand(new FtlLocalJumpCommand(ship, ship.Commands.AllocGlobalCommandID(), ftlDest), append: false, confirmed: true);
						goto IL_0351;
					}
				}
				if ((!Rules.RecallCrew || ship.Crew.OffShipAssigned.Count <= 0) && totalNormalAway != Vector2.Zero)
				{
					Range<Time>? ftlAfter = Rules.FtlAfter;
					if (ftlAfter.HasValue)
					{
						Range<Time> ftlAfter2 = ftlAfter.GetValueOrDefault();
						logicalTime = _ftlAt.GetValueOrDefault();
						if (!_ftlAt.HasValue)
						{
							logicalTime = ship.Sim.LogicalTime + ship.Rand.Time(ftlAfter2);
							_ftlAt = logicalTime;
						}
					}
					Vector2 loc = ourCenter + totalNormalAway * Rules.FleeDistance;
					ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), loc, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
				}
			}
		}
		else
		{
			_ftlAt = null;
		}
		goto IL_0351;
		IL_0351:
		return _isFleeing;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIFleeFromEnemiesModule(Rules)
		{
			_isFleeing = _isFleeing,
			_ftlAt = _ftlAt
		};
	}

	/// <summary>
	/// Gets the destination to which this trade ship will jump.
	/// </summary>
	private ObjectID? GetFtlDestination(Ship ship)
	{
		if (!ship.Ftl.HasFtlDrives)
		{
			return null;
		}
		using TempList<ObjectID> candidates = TempList<ObjectID>.Alloc();
		float dist;
		foreach (Landmark landmark in Landmark.GetLandmarks(ship.Sim, (Landmark l) => l.IsUsableFtlPointFor(ship.Metadata.PlayerIndex)))
		{
			if (!(ship.DetWorldBoundingCircle.DistanceTo(landmark.Ship.DetWorldCenter) < ship.Rules.LocalJumpMinDistance) && ship.Ftl.GetFtlLocalJumpFuelCost(landmark.Ship, out dist) <= ship.Ftl.GetTotalFuel())
			{
				candidates.Add(landmark.Ship.UniqueID);
			}
		}
		foreach (StasisLandmark landmark2 in StasisLandmark.GetLandmarks(ship.Sim, (StasisLandmark l) => l.IsUsableFtlPointFor(ship.Metadata.PlayerIndex)))
		{
			if (!(ship.DetWorldBoundingCircle.DistanceTo(landmark2.WorldLocation) < ship.Rules.LocalJumpMinDistance) && ship.Ftl.GetFtlLocalJumpFuelCost(landmark2.WorldLocation, out dist) <= ship.Ftl.GetTotalFuel())
			{
				candidates.Add(landmark2.StasisSpawner.ReservedObjectID);
			}
		}
		if (candidates.Count > 0)
		{
			return ship.Rand.SelectElement(candidates);
		}
		return null;
	}
}
