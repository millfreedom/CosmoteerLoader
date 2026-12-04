using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command for one ship to follow another and auto-cancel when all salvage jobs are complete.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Salvage")]
internal class SalvageCommand : BaseFollowCommand
{
	private static readonly ConditionalWeakTable<Ship, List<SalvageCommand>> s_salvageCommandsForShips = new ConditionalWeakTable<Ship, List<SalvageCommand>>();

	[Serialize(Optional = true)]
	private bool _addedSalvageJobs;

	private Vector2 _locBeforeTargetSplit;

	/// <summary>
	/// Gets the rules for this BaseFollowCommand.
	/// </summary>
	public override SalvageCommandRules Rules => GameApp.Rules.Commands.Salvage;

	/// <summary>
	/// Gets the types of resource nuggets that should be automatically collected when spawned from the salvaged parts.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<ID<ResourceRules>>? AutoCollectResourceTypes { get; private set; }

	/// <summary>
	/// Creates a new command to follow the specified ship.
	/// </summary>
	public SalvageCommand(Ship ship, CommandID id, Ship target, HashSet<ID<ResourceRules>>? autoCollectResourceTypes, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool waitForCrew = false)
		: base(ship, id, target, collisionAvoidance, isTentative, waitForCrew)
	{
		FollowRadius = ship.WorldBoundingRadius + target.WorldBoundingRadius + Rules.DistRadiusFactor * ship.WorldBoundingRadius;
		Rotation = ship.FlightDirection;
		AutoCollectResourceTypes = autoCollectResourceTypes;
	}

	/// <summary>
	/// Creates a new FollowCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected SalvageCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (base.IsValid() && Sim.Mode.CanSalvage(Ship.Metadata.PlayerIndex, Target, allowSalvageOwnShip: true))
		{
			if (_addedSalvageJobs && !_HasSalvageJobs())
			{
				return HasWaitableCrew();
			}
			return true;
		}
		return false;
		bool _HasSalvageJobs()
		{
			return Ship.Resources.GetSalvageJobs(MPValueType.Confirmed).Any((SalvageJob j) => j.SalvagePart.Ship == Target);
		}
	}

	/// <summary>
	/// Called when the ship's Thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		base.SetThrusterActivations(interval);
		if (_addedSalvageJobs)
		{
			return;
		}
		float shipSize = Ship.WorldBoundingRadius;
		GetDestination(out var dest, out var _);
		float sqrDist = Ship.DetWorldCenter.DistanceSquaredTo(in dest);
		if (!(sqrDist <= (shipSize * Rules.QueueSalvageDistanceAsRadiusFraction).Squared()))
		{
			return;
		}
		foreach (Part part in GetSalvageableParts())
		{
			Ship.Resources.SalvagePart(part, AutoCollectResourceTypes, autoCancel: true, confirmed: true);
		}
		_addedSalvageJobs = true;
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
		if (AdjustmentCommand != null)
		{
			((SalvageCommand)AdjustmentCommand).GetWorldDestinations(dests, origin);
			return;
		}
		origin = Target.WorldCenter;
		foreach (Command cmd in Target.Commands.DisplayedCommandsWithPending)
		{
			if (cmd.IsValid())
			{
				GetVisualDestination(Ship.WorldCenter, out var loc, out var rot, Target.WorldCenter, Target.WorldRotation);
				dests.Add((loc, rot, PlayerTimeGiven, GetCommandColor()));
				origin = cmd.GetNextCommandOrigin(origin);
			}
		}
	}

	/// <summary>
	/// Returns all of the SalvageCommands targeting the specified ship.
	/// </summary>
	public static void GetSalvageCommandsForShip(Ship ship, ICollection<SalvageCommand> salvageCommands)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_salvageCommandsForShips.TryGetValue(ship, out List<SalvageCommand> list))
		{
			salvageCommands.AddRange(list);
		}
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		base.EnqueuedConfirmed();
		List<SalvageCommand> list = s_salvageCommandsForShips.GetOrCreateValue(Target);
		list.Add(this);
		Target.StructureContiguity.ShipSplitting += OnTargetShipSplitting;
		Target.StructureContiguity.ShipSplit += OnTargetShipSplit;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected override void DequeuedConfirmed()
	{
		base.DequeuedConfirmed();
		if (!s_salvageCommandsForShips.TryGetValue(Target, out List<SalvageCommand> list))
		{
			throw new InvalidOperationException("Ship didn't have any salvage commands registered.");
		}
		if (!list.Remove(this))
		{
			throw new InvalidOperationException("Salvage command wasn't registered on the ship.");
		}
		Target.StructureContiguity.ShipSplitting -= OnTargetShipSplitting;
		Target.StructureContiguity.ShipSplit -= OnTargetShipSplit;
	}

	/// <summary>
	/// Returns all of the parts on 'salvaged' that should be salvaged by 'salvager'.
	/// </summary>
	private IEnumerable<Part> GetSalvageableParts()
	{
		foreach (Part part in Target.Parts)
		{
			if (_CanSalvage(part) && (Ship.Metadata.StripSalvage || Ship.Metadata.PartProducesUnbannedResourceType(part)))
			{
				yield return part;
			}
		}
		bool _CanSalvage(Part part2)
		{
			if (part2.Ship.CanBeAttackedByLocalPlayer && (part2.Rules.IsCrewSalvageable || Ship.Weapons.HasOperationalSalvageWeapons) && !Ship.Resources.IsSalvaging(part2, MPValueType.Confirmed))
			{
				return part2.DetWorldCenter.DistanceTo(Ship.DetWorldBoundingCircle) < GameApp.Rules.Crew.LoseHomeShipWarningDistance;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new SalvageCommand(Ship, newID, Target, (AutoCollectResourceTypes != null) ? new HashSet<ID<ResourceRules>>(AutoCollectResourceTypes) : null, CollisionAvoidanceFlags, isTentative: false, WaitForCrew)
		{
			FollowRadius = FollowRadius,
			FollowAngle = FollowAngle,
			UseWorldRelativeFollowAngle = UseWorldRelativeFollowAngle,
			Rotation = Rotation,
			RotationMode = RotationMode,
			RotationTarget = RotationTarget,
			CollisionAvoidanceFlags = CollisionAvoidanceFlags
		};
	}

	/// <summary>
	/// Called when the target ship is about to split in two.
	/// </summary>
	private void OnTargetShipSplitting(Ship oldShip, Ship newShip)
	{
		GetDestination(out _locBeforeTargetSplit, out var _);
	}

	/// <summary>
	/// Called when the target ship has split in two.
	/// </summary>
	private void OnTargetShipSplit(Ship oldShip, Ship newShip)
	{
		FollowRadius = _locBeforeTargetSplit.DistanceTo(Target.DetWorldCenter);
		if (FollowAngle.HasValue)
		{
			FollowAngle = Target.DetWorldCenter.DirectionTo(in _locBeforeTargetSplit);
			if (!UseWorldRelativeFollowAngle)
			{
				FollowAngle -= (Angle)Target.DetRotation;
			}
		}
		SalvageCommand newCmd = new SalvageCommand(Ship, Ship.Commands.AllocGlobalCommandID(), newShip, (AutoCollectResourceTypes != null) ? new HashSet<ID<ResourceRules>>(AutoCollectResourceTypes) : null, CollisionAvoidanceFlags, isTentative: false, WaitForCrew);
		newCmd._addedSalvageJobs = true;
		if (newCmd.IsValid())
		{
			Ship.Commands.InsertCommandAfter(newCmd, this, confirmed: true);
		}
	}

	/// <summary>
	/// Returns the base color to use for this command.
	/// </summary>
	protected override Color GetCommandColor()
	{
		return Rules.CommandColor;
	}

	/// <summary>
	/// Returns whether this command should prefer to use a world-relative follow angle.
	/// </summary>
	protected override bool PreferWorldRelativeFollowAngle()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the commanded ship should enter strafing mode when inside the desired radius,
	/// regardless of actual distance to the desired position.
	/// </summary>
	protected override bool ShouldUseRadiusStrafeMode()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the commanded ship should "orbit" around its target or head straight to it.
	/// </summary>
	protected override bool ShouldUseOrbitMode()
	{
		return true;
	}

	/// <summary>
	/// Returns there are any off-ship crew or other crew-related tasks that should be waited for.
	/// </summary>
	protected override bool HasWaitableCrew()
	{
		if (Ship.Commands.CurConfirmedCommand != this)
		{
			return false;
		}
		if (!base.HasWaitableCrew())
		{
			return Ship.Resources.ManualTransferJobs.Any((ResourceTransferJob rtj) => rtj.Source is Nugget);
		}
		return true;
	}

	/// <summary>
	/// Returns the intended rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedRotation()
	{
		return Target.DetRotation;
	}

	/// <summary>
	/// Returns the intended interpolated rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedVisualRotation()
	{
		return Target.Rotation;
	}
}
