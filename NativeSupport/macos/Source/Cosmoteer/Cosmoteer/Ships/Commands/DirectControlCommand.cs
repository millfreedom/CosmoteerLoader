using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Thrusters;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command that allows the player to directly control a ship using the keyboard and mouse.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DirectControl")]
internal class DirectControlCommand : Command, IAttackCommand
{
	[Serialize(Optional = true, Alias = "FireOnlyWeapons", OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private HashSet<IntVector2>? _fireOnlyWeapons;

	/// <summary>
	/// Gets the rules for this Command.
	/// </summary>
	public override BaseCommandRules Rules => GameApp.Rules.Commands.DirectControl;

	/// <summary>
	/// Gets the flags that indicate which direct control keys are being held by the player.
	/// </summary>
	[Serialize(Optional = true)]
	public DirectControlFlags Flags { get; private set; }

	/// <summary>
	/// Gets the direction towards which the ship should try to face when not being manually rotated, or null to not automatically rotate.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction? DesiredRotation { get; private set; }

	/// <summary>
	/// Gets the ship-relative location at which the ship's weapons should be aimed.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2? AimWeaponsAtShipLoc { get; private set; }

	/// <summary>
	/// Gets the bitwise flags indicating which weapon bindings should be fired.
	/// </summary>
	[Serialize(Optional = true)]
	public int FireWeaponsFlags { get; private set; }

	/// <summary>
	/// Gets a collection containing the weapon part locations that should be fired, or null if all should be fired.
	/// </summary>
	public IReadOnlyCollection<IntVector2>? FireOnlyWeapons => _fireOnlyWeapons;

	/// <summary>
	/// Gets the ship being targeted by the player.
	/// </summary>
	[Serialize(Optional = true)]
	public Ship? ShipTarget { get; private set; }

	/// <summary>
	/// Gets the target part location towards which weapons should aim in direct control mode.
	/// </summary>
	[Serialize(Optional = true)]
	public IntVector2? AimAssistTargetLoc { get; private set; }

	/// <summary>
	/// Gets the ship being targeted by this command.
	/// </summary>
	Ship? IAttackCommand.Target
	{
		get
		{
			if (ShipTarget == null || !ShipTarget.ExistsInSim(Sim))
			{
				return null;
			}
			return ShipTarget;
		}
	}

	/// <summary>
	/// Creates a new DirectControlCommand with the specified flags.
	/// </summary>
	public DirectControlCommand(Ship ship, CommandID id, DirectControlFlags flags, Direction? desiredRot, Vector2? aimWeaponsAtShipLoc, int fireWeaponsFlags, HashSet<IntVector2>? fireOnlyWeapons, Ship? shipTarget, IntVector2? aimAssistTargetLoc)
		: base(ship, id, isTentative: false)
	{
		Flags = flags;
		DesiredRotation = desiredRot;
		AimWeaponsAtShipLoc = aimWeaponsAtShipLoc;
		FireWeaponsFlags = fireWeaponsFlags;
		_fireOnlyWeapons = fireOnlyWeapons;
		ShipTarget = shipTarget;
		AimAssistTargetLoc = aimAssistTargetLoc;
	}

	/// <summary>
	/// Creates a new DirectControlCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected DirectControlCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Generates the integrity hash for this Command.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		((byte)Flags).GetIntegrityHash(iHash);
		(DesiredRotation ?? Direction.Zero).GetIntegrityHash(iHash);
		(AimWeaponsAtShipLoc ?? Vector2.Zero).GetIntegrityHash(iHash);
		FireWeaponsFlags.GetIntegrityHash(iHash);
		(_fireOnlyWeapons?.Count ?? 0).GetIntegrityHash(iHash);
		(AimAssistTargetLoc ?? IntVector2.Zero).GetIntegrityHash(iHash);
		if (ShipTarget != null && ShipTarget.ExistsInSim(Sim))
		{
			ShipTarget.UniqueID.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (base.IsValid())
		{
			return Ship.Commands.CanExecuteCommands;
		}
		return false;
	}

	/// <summary>
	/// Called when the ship's thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		Vector3 desiredSRA = new Vector3(GetLinearSRA(interval), GetRotationalSRA(interval));
		Ship.Thrusters.CalculateDesiredSRA(desiredSRA, interval, Rules.ThrusterSRFFactors, ThrusterManager.ActivationRangeType.Unclamped);
		Ship.Thrusters.CommitActivationLevels(interval);
	}

	/// <summary>
	/// Returns the origin to use when drawing the path to the next command in the queue.
	/// </summary>
	public override Vector2 GetNextCommandOrigin(Vector2 prevCommandOrigin)
	{
		return Ship.WorldCenter;
	}

	/// <summary>
	/// Returns the current destination of this command.
	/// </summary>
	public override (Vector2 Location, Direction? Rotation) GetDestination()
	{
		return (Location: Ship.DetWorldCenter, Rotation: null);
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
	}

	/// <summary>
	/// Returns the current intended rotation of the commanded ship.
	/// </summary>
	public override Direction? GetCurrentIntendedRotation()
	{
		return Ship.DetRotation;
	}

	/// <summary>
	/// Draws the coverage areas of all the ship's weapons to the screen.
	/// </summary>
	public void DrawWeaponCoverage()
	{
		DrawWeaponCoverage(Ship.WorldCenter, Ship.WorldRotation, showWeapons: true, showShields: false);
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public override bool TryGetIconInfo(out ISprite icon, out float value, out IconValueMode mode)
	{
		icon = Game.Gui.Rules.DirectControlOffIcon;
		value = Ship.Location.DistanceTo(Sim.WorldMouseLoc);
		mode = IconValueMode.Distance;
		return true;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		Part aimAssistTarget = ((ShipTarget != null && Sim != null && ShipTarget.ExistsInSim(Sim) && AimAssistTargetLoc.HasValue) ? ShipTarget.Parts[AimAssistTargetLoc.Value] : null);
		Ship.Weapons.DirectControlInput = (AimWeaponsAtShipLoc.HasValue ? new WeaponDirectControlInput?(new WeaponDirectControlInput(AimWeaponsAtShipLoc.Value, FireWeaponsFlags, FireOnlyWeapons, aimAssistTarget)) : ((WeaponDirectControlInput?)null));
		DirectControlToggle.OnDirectControlActivated(Ship);
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected override void DequeuedConfirmed()
	{
		Ship.Weapons.DirectControlInput = null;
		DirectControlToggle.OnDirectControlDeactivated(Ship);
	}

	/// <summary>
	/// Returns the desired linear ship-relative acceleration.
	/// </summary>
	private Vector2 GetLinearSRA(Time interval)
	{
		Vector2 straightNormal = Vector2.FromAngle(Ship.FlightDirection);
		Vector2 straight = Vector2.Zero;
		if ((Flags & DirectControlFlags.Forward) != 0)
		{
			straight += straightNormal;
		}
		if ((Flags & DirectControlFlags.Reverse) != 0)
		{
			straight -= straightNormal;
		}
		if (straight != Vector2.Zero)
		{
			straight *= Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(straight, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel * Ship.Rules.VelocityCalculateFactor;
		}
		else if ((Flags & DirectControlFlags.AutoBrake) != 0)
		{
			straight = -Ship.Thrusters.GetCurrentSRV().XY.VectorProjectOnto(in straightNormal) * Ship.Rules.RetroVelocityCalculateFactor;
		}
		Vector2 strafeNormal = straightNormal.Perp();
		Vector2 strafe = Vector2.Zero;
		if ((Flags & DirectControlFlags.StrafeLeft) != 0)
		{
			strafe -= strafeNormal;
		}
		if ((Flags & DirectControlFlags.StrafeRight) != 0)
		{
			strafe += strafeNormal;
		}
		if (strafe != Vector2.Zero)
		{
			strafe *= Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(strafe, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel * Ship.Rules.VelocityCalculateFactor;
		}
		else if ((Flags & DirectControlFlags.AutoBrake) != 0)
		{
			strafe = -Ship.Thrusters.GetCurrentSRV().XY.VectorProjectOnto(in strafeNormal) * Ship.Rules.RetroVelocityCalculateFactor;
		}
		return straight + strafe;
	}

	/// <summary>
	/// Returns the desired rotational ship-relative acceleration.
	/// </summary>
	private float GetRotationalSRA(Time interval)
	{
		Angle smartRotOffset;
		if (DesiredRotation.HasValue && (Flags & DirectControlFlags.RotateEither) == 0)
		{
			return GetDesiredRotationalSRA(interval, DesiredRotation.Value, out smartRotOffset);
		}
		float rotate = 0f;
		if ((Flags & DirectControlFlags.RotateLeft) != 0)
		{
			rotate--;
		}
		if ((Flags & DirectControlFlags.RotateRight) != 0)
		{
			rotate++;
		}
		if (!rotate.Equals(0f))
		{
			rotate *= Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(new Vector3(0f, 0f, rotate), interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel * Ship.Rules.AngularVelocityCalculateFactor;
		}
		else if ((Flags & DirectControlFlags.AutoBrake) != 0)
		{
			rotate = (0f - Ship.Physics.Body.AngularVelocity) * Ship.Rules.RetroAngularVelocityCalculateFactor;
		}
		return rotate;
	}

	/// <summary>
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected override float GetPredictedArrivalTime(Command whoIsAsking)
	{
		return 0f;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new DirectControlCommand(Ship, newID, Flags, DesiredRotation, AimWeaponsAtShipLoc, FireWeaponsFlags, _fireOnlyWeapons, ShipTarget, AimAssistTargetLoc);
	}
}
