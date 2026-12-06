using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Thrusters;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for a command given to a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
internal abstract class Command : CommandManager.ICommandMembers, IGenericSerializable
{
	/// <summary>
	/// Stores information needed to cache pathfinding results.
	/// </summary>
	protected struct PathfindCache
	{
		public TriCoord? CachedAtTri;

		public bool Success;

		public Vector2? NextDestination;
	}

	/// <summary>
	/// Stores information about an object that should be avoided.
	/// </summary>
	private record struct AvoidanceObstacle
	{
		public readonly Circle TheirCircle;

		public readonly Ship? TheirShip;

		public readonly float TheirMass;

		public readonly Vector2 TheirVelocity;

		public readonly bool IsDoodad;

		public readonly bool IsNebula;

		public AvoidanceObstacle(Circle theirCircle, Ship? theirShip, float theirMass, Vector2 theirVelocity, bool isDoodad, bool isNebula)
		{
			TheirCircle = theirCircle;
			TheirShip = theirShip;
			TheirMass = theirMass;
			TheirVelocity = theirVelocity;
			IsDoodad = isDoodad;
			IsNebula = isNebula;
		}
	}

	/// <summary>
	/// Stores parameters for collision avoidance.
	/// </summary>
	private record struct AvoidanceParameters
	{
		public Arc AvoidArc;

		public float AvoidExtentNear;

		public float AvoidExtentFar;

		public Vector2 AvoidArcNearObjCenter;

		public Vector2 AvoidArcFarObjCenter;

		public float? AvoidArcNearObjRadius;

		public float? AvoidArcFarObjRadius;

		public float? FirstCollisionTime;
	}

	private readonly List<CommandWidget> _widgets = new List<CommandWidget>();

	private float _avgForwardThrustRatio = 1f;

	private float _totalForwardThrustRatio;

	private readonly Queue<float> _forwardThrustRatios = new Queue<float>();

	private readonly Ship? p_ship;

	/// <summary>
	/// Gets the rules for this Command.
	/// </summary>
	public abstract BaseCommandRules Rules { get; }

	/// <summary>
	/// Gets the ship to which this command was or is being given.
	/// Will throw an exception if this command has no ship. (Call HasShip first to determine.)
	/// </summary>
	public Ship Ship
	{
		get
		{
			return p_ship ?? throw new InvalidOperationException("This command does not have a ship.");
		}
		private init
		{
			p_ship = value;
		}
	}

	/// <summary>
	/// Gets whether this command is associated with a ship.
	/// </summary>
	[MemberNotNullWhen(true, "p_ship")]
	public bool HasShip
	{
		[MemberNotNullWhen(true, "p_ship")]
		get
		{
			return p_ship != null;
		}
	}

	/// <summary>
	/// Gets the game that contains this command.
	/// </summary>
	public GameRoot? Game => p_ship?.Game;

	/// <summary>
	/// Gets the game simulation that contains this command.
	/// </summary>
	public SimRoot? Sim => p_ship?.Sim;

	/// <summary>
	/// Gets an identifier that uniquely identifies this Command within the game.
	/// </summary>
	[Serialize]
	public CommandID UniqueID { get; private set; }

	/// <summary>
	/// Gets or sets the player-relative time at which this command was given.
	/// </summary>
	public Time PlayerTimeGiven { get; set; }

	/// <summary>
	/// Gets or sets the adjustment for this command.
	/// </summary>
	public Command? AdjustmentCommand { get; set; }

	/// <summary>
	/// Gets or sets the command to which the ship will revert if this command is automatically removed and was the last command in the queue.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableCommandBinarySerializer), OverrideDeserializer = typeof(NullableCommandBinarySerializer))]
	public Command? RevertToCommand { get; set; }

	/// <summary>
	/// Gets the modifiable list of ship commands of which the commanded ship should try to match arrival times.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Dictionary<ObjectID, CommandID> MatchArrivalTimesOf { get; } = new Dictionary<ObjectID, CommandID>();

	/// <summary>
	/// Gets or sets whether the commanded ship should try to match arrival times of its formation followers.
	/// </summary>
	[Serialize(Optional = true)]
	public bool MatchArrivalTimesOfFormationFollowers { get; set; }

	/// <summary>
	/// Gets whether this command is "confirmed" and thus will have an effect on the simulation.
	/// </summary>
	public bool IsConfirmed { get; private set; }

	/// <summary>
	/// Gets or sets whether this command is "confirmed" and thus will have an effect on the simulation.
	/// </summary>
	bool CommandManager.ICommandMembers.IsConfirmed
	{
		get
		{
			return IsConfirmed;
		}
		set
		{
			IsConfirmed = value;
		}
	}

	/// <summary>
	/// Gets whether this command should be displayed to the player and be adjustable.
	/// </summary>
	public bool IsDisplayed { get; private set; }

	/// <summary>
	/// Gets or sets whether this command should be displayed to the player and be adjustable.
	/// </summary>
	bool CommandManager.ICommandMembers.IsDisplayed
	{
		get
		{
			return IsDisplayed;
		}
		set
		{
			IsDisplayed = value;
		}
	}

	/// <summary>
	/// Gets or sets the time at which this command started being adjusted by the player.
	/// </summary>
	public Time? AdjustingSince { get; set; }

	/// <summary>
	/// Initializes a new Command.
	/// </summary>
	protected Command(Ship ship, CommandID id, bool isTentative)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		UniqueID = id;
		PlayerTimeGiven = (isTentative ? Time.MaxValue : Time.MinValue);
	}

	/// <summary>
	/// Initializes a new Command from the specified GenericSerialReader.
	/// ReflectiveRead will be called on this Command.
	/// </summary>
	protected Command(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Ship = reader.ReadFromPath<Ship>("Ship");
		PlayerTimeGiven = Time.MinValue;
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for this Command.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		UniqueID.GetIntegrityHash(iHash);
		RevertToCommand?.GetIntegrityHash(iHash);
		_avgForwardThrustRatio.GetIntegrityHash(iHash);
		MatchArrivalTimesOfFormationFollowers.GetIntegrityHash(iHash);
		MatchArrivalTimesOf.Count.GetIntegrityHash(iHash);
		if (MatchArrivalTimesOf.Count <= 0)
		{
			return;
		}
		using TempList<KeyValuePair<ObjectID, CommandID>> sorted = TempList<KeyValuePair<ObjectID, CommandID>>.Alloc(MatchArrivalTimesOf);
		sorted.Sort((KeyValuePair<ObjectID, CommandID> kvp1, KeyValuePair<ObjectID, CommandID> kvp2) =>
		{
			int num = kvp1.Key.CompareTo(kvp2.Key);
			return (num == 0) ? kvp1.Value.CompareTo(kvp2.Value) : num;
		});
		for (int i = 0; i < sorted.Count; i++)
		{
			sorted[i].Key.GetIntegrityHash(iHash);
			sorted[i].Value.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public virtual bool IsValid()
	{
		return HasShip;
	}

	/// <summary>
	/// Returns whether this command has been sufficiently satisfied so that the next command in the queue may be executed.
	/// </summary>
	public virtual bool IsSatisfied()
	{
		return false;
	}

	/// <summary>
	/// Returns the command that should replace this command when it becomes invalid.
	/// </summary>
	public virtual Command? GetInvalidReplacementCommand()
	{
		return null;
	}

	/// <summary>
	/// Returns the origin to use when drawing the path to the next command in the queue.
	/// </summary>
	public abstract Vector2 GetNextCommandOrigin(Vector2 prevCommandOrigin);

	/// <summary>
	/// Returns the current destination of this command.
	/// </summary>
	public abstract (Vector2 Location, Direction? Rotation) GetDestination();

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public abstract void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin);

	/// <summary>
	/// Returns the current intended rotation of the commanded ship.
	/// </summary>
	public virtual Direction? GetCurrentIntendedRotation()
	{
		return GetDestination().Rotation;
	}

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	public void DrawUnderlay(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode, bool isPending)
	{
		if (AdjustmentCommand != null)
		{
			AdjustmentCommand.DrawUnderlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending: true);
		}
		else
		{
			DrawUnderlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending);
		}
	}

	/// <summary>
	/// Draws the overlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	public void DrawOverlay(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode, bool isPending)
	{
		if (AdjustmentCommand != null)
		{
			AdjustmentCommand.DrawOverlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending: true);
		}
		else
		{
			DrawOverlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending);
		}
		for (int i = 0; i < _widgets.Count; i++)
		{
			CommandWidget widget = _widgets[i];
			if (widget.ShouldShowWidget(widgetMode))
			{
				widget.Draw(pixelToWorldScale, origin);
			}
		}
	}

	/// <summary>
	/// Allows this command to handle extra user input after it has been issued.
	/// </summary>
	/// <returns>Whether this command reacted to player input.</returns>
	public bool Input(Vector2 origin, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2? originScreenMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode, bool appendMode, ref Command? replacementCommand, bool reacted)
	{
		for (int i = 0; i < _widgets.Count; i++)
		{
			CommandWidget widget = _widgets[i];
			if (!reacted && widget.ShouldShowWidget(widgetMode))
			{
				reacted |= widget.Input(pixelToWorldScale, origin, worldMouseLoc, ref replacementCommand, reacted);
			}
			else
			{
				widget.Reset();
			}
		}
		if (!reacted)
		{
			InputImpl(origin, worldMouseLoc, screenMouseLoc, originScreenMouseLoc, cameraScale, pixelToWorldScale, appendMode, ref replacementCommand);
		}
		return reacted;
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	public void Update(ref Command replacementCommand)
	{
		_avgForwardThrustRatio = ((_forwardThrustRatios.Count > 0) ? (_totalForwardThrustRatio / (float)_forwardThrustRatios.Count) : float.NaN);
		UpdateImpl(ref replacementCommand);
	}

	/// <summary>
	/// Will be called when the player clicks-and-drags the command to adjust it.
	/// </summary>
	public virtual void HoldClickAdjust(Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
	}

	/// <summary>
	/// Called when the ship's thruster activation levels should be set.
	/// </summary>
	public virtual void SetThrusterActivations(Time interval)
	{
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	/// <param name="newID">The CommandID for the new command.</param>
	public Command Clone(CommandID newID)
	{
		Command clone = CloneSubclass(newID);
		clone.PlayerTimeGiven = PlayerTimeGiven;
		clone.MatchArrivalTimesOf.AddRange(MatchArrivalTimesOf);
		clone.MatchArrivalTimesOfFormationFollowers = MatchArrivalTimesOfFormationFollowers;
		return clone;
	}

	/// <summary>
	/// Will be called by a ship's CommandManager when the ship's parts have changed.
	/// </summary>
	/// <param name="centerAdjust">The amount by which the ship's center moved.</param>
	public virtual void OnShipPartsChanged(Vector2 centerAdjust)
	{
	}

	/// <summary>
	/// Returns whether this command already satisfies the specified command context and thus a new command should not be issued.
	/// </summary>
	public virtual bool AlreadySatisfiesContext(CommandContext context)
	{
		return false;
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public virtual bool TryGetIconInfo([MaybeNullWhen(false)] out ISprite icon, out float value, out IconValueMode mode)
	{
		icon = null;
		value = 0f;
		mode = IconValueMode.None;
		return false;
	}

	/// <summary>
	/// Called by the CommandManager when this command is added to the ship's command queue.
	/// The command may not yet be confirmed, so this method should not affect the game simulation.
	/// </summary>
	void CommandManager.ICommandMembers.Enqueued()
	{
		Enqueued();
	}

	/// <summary>
	/// Called by the CommandManger when this command is removed from the ship's command queue.
	/// The command may have already been de-confirmed, so this method should not affect the game simulation.
	/// </summary>
	void CommandManager.ICommandMembers.Dequeued()
	{
		Dequeued();
	}

	/// <summary>
	/// Called by the CommandManager when this command becomes enqueued and confirmed.
	/// </summary>
	void CommandManager.ICommandMembers.EnqueuedConfirmed()
	{
		EnqueuedConfirmed();
	}

	/// <summary>
	/// Called by the CommandManager when this command is no longer enqueued and confirmed.
	/// </summary>
	void CommandManager.ICommandMembers.DequeuedConfirmed()
	{
		DequeuedConfirmed();
	}

	/// <summary>
	/// Separates the specified commands away from each other so that their destinations don't overlap.
	/// </summary>
	public static void SeparateCommands(IEnumerable<Command> commands, Vector2 center)
	{
		if (commands == null)
		{
			throw new ArgumentNullException("commands");
		}
		MoveCommand.SeparateMoveCommands(commands.OfType<MoveCommand>(), center);
	}

	/// <summary>
	/// Returns the collision avoidance flags that should be used given the current settings.
	/// </summary>
	public static CollisionAvoidanceFlags GetDesiredCollisionAvoidanceFlags()
	{
		CollisionAvoidanceFlags flags = CollisionAvoidanceFlags.None;
		if (Settings.EnableCollisionAvoidance != (bool)Inputs.Game.InvertCollisionAvoidance)
		{
			flags |= CollisionAvoidanceFlags.Ships;
		}
		if (Settings.EnableHazardAvoidance != (bool)Inputs.Game.InvertHazardAvoidance)
		{
			flags |= CollisionAvoidanceFlags.Doodads | CollisionAvoidanceFlags.Nebulas;
		}
		return flags;
	}

	/// <summary>
	/// Called by the CommandManager when this command is added to the ship's command queue.
	/// The command may not yet be confirmed, so this method should not affect the game simulation.
	/// </summary>
	protected virtual void Enqueued()
	{
	}

	/// <summary>
	/// Called by the CommandManger when this command is removed from the ship's command queue.
	/// The command may have already been de-confirmed, so this method should not affect the game simulation.
	/// </summary>
	protected virtual void Dequeued()
	{
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected virtual void EnqueuedConfirmed()
	{
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected virtual void DequeuedConfirmed()
	{
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// ReflectiveWrite will be called on this Command.
	/// </summary>
	protected virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Ship", Ship, typeof(Ship));
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected abstract Command CloneSubclass(CommandID newID);

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	protected virtual void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
	}

	/// <summary>
	/// Draws the overlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	protected virtual void DrawOverlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
	}

	/// <summary>
	/// Draws the coverage areas of all the ship's weapons to the screen.
	/// </summary>
	protected void DrawWeaponCoverage(Vector2 destLoc, Direction destRot, bool showWeapons = true, bool showShields = true, Circle? localTargetCircle = null)
	{
		float t = (AdjustingSince.HasValue ? Mathx.InverseLerp(AdjustingSince.Value, AdjustingSince.Value + Rules.WeaponCoverageFadeInDuration, App.Clock.Time) : 1f);
		if (showShields)
		{
			Color color = Settings.GetCurrentEnemyColor();
			color.A *= t;
			using (App.Graphics.PushTransformMultiply(Matrix.Translation(in destLoc) * Matrix.RotationZ(destRot) * Matrix.Scaling(Ship.WorldScale) * Matrix.Translation(-Ship.Parts.LocalCenter)))
			{
				foreach (ArcShield shield in ArcShield.GetAllOnShip(Ship))
				{
					shield.DrawCoverageArc(color);
				}
			}
		}
		if (!showWeapons)
		{
			return;
		}
		foreach (Weapon weapon in Ship.Weapons)
		{
			if (weapon.Rules.AlwaysShowCoverage || weapon.ShouldEstimateFirepower)
			{
				Color color2 = Settings.GetCurrentEnemyColor();
				if (!localTargetCircle.HasValue || !weapon.IsInCoverage(localTargetCircle.Value, WeaponCoverageMode.Displayed, checkLOS: true, null))
				{
					color2 *= Rules.WeaponOutOfCoverageColorFactor;
				}
				color2.A *= t;
				weapon.DrawCoverageArea(destLoc, destRot, color2);
			}
		}
	}

	/// <summary>
	/// Allows this command to handle extra user input after it has been issued.
	/// </summary>
	/// <returns>Whether this command reacted to player input.</returns>
	protected virtual void InputImpl(Vector2 origin, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2? originScreenMouseLoc, float cameraScale, float pixelToWorldScale, bool appendMode, ref Command? replacementCommand)
	{
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	protected virtual void UpdateImpl(ref Command replacementCommand)
	{
	}

	/// <summary>
	/// Sets the ship's thruster activations to move the ship to the specified desired location and rotation.
	/// </summary>
	protected void SetThrusterActivations(Time interval, Vector2 originalDesiredLoc, Vector2 adjustedDesiredLoc, Direction? desiredRot, ref bool adjustPosition, ref bool adjustRotation, Vector2 overrideSRV = default(Vector2), float overrideFactor = 0f, Vector2 extraSRV = default(Vector2), bool allowOvershoot = false, bool orbiting = false)
	{
		Vector2 originalWRPOffset = originalDesiredLoc - Ship.DetWorldCenter;
		Vector2 adjustedWRPOffset = adjustedDesiredLoc - Ship.DetWorldCenter;
		Direction? actualDesiredRot;
		if (adjustPosition)
		{
			actualDesiredRot = ((!adjustRotation) ? ((Direction?)null) : desiredRot);
		}
		else
		{
			actualDesiredRot = ((!(adjustedWRPOffset != Vector2.Zero)) ? new Direction?(originalWRPOffset.Direction - (Angle)Ship.FlightDirection) : new Direction?(adjustedWRPOffset.Direction - (Angle)Ship.FlightDirection));
		}
		float desiredRotSRA = GetDesiredRotationalSRA(interval, actualDesiredRot, out var smartRotOffset);
		Vector3 desiredSRA = new Vector3(GetDesiredLinearSRA(interval, adjustedWRPOffset, smartRotOffset, adjustPosition, out var curSRV, overrideSRV, overrideFactor, extraSRV, allowOvershoot, desiredRotSRA != 0f, orbiting), desiredRotSRA);
		Ship.Thrusters.CalculateDesiredSRA(desiredSRA, interval, adjustPosition ? Rules.ThrusterSRFStrafeFactors : Rules.ThrusterSRFFactors);
		Ship.Thrusters.CommitActivationLevels(interval);
		float shipSize = Ship.WorldBoundingRadius * 2f;
		float sqrDist = originalWRPOffset.LengthSquared;
		if (!adjustPosition)
		{
			if (sqrDist <= (shipSize * Ship.Rules.TargetReachedDistanceSizeRatio).Squared())
			{
				adjustPosition = true;
				if (curSRV.Length <= Ship.Rules.AdjustRotationVelocity)
				{
					adjustRotation = true;
				}
			}
		}
		else if (sqrDist >= (shipSize * Ship.Rules.TargetResetDistanceSizeRatio).Squared())
		{
			adjustPosition = false;
			adjustRotation = false;
		}
		else if (curSRV.Length <= Ship.Rules.AdjustRotationVelocity)
		{
			adjustRotation = true;
		}
	}

	/// <summary>
	/// Returns the desired rotational ship-relative acceleration for the specified desired rotation.
	/// </summary>
	protected float GetDesiredRotationalSRA(Time interval, Direction? desiredRot, out Angle smartRotOffset)
	{
		float curSRV = Ship.Physics.Body.AngularVelocity;
		float desiredSRV;
		if (desiredRot.HasValue)
		{
			Direction desRot = desiredRot.GetValueOrDefault();
			Angle rotOffset1 = Ship.DetRotation.PositiveAngleTo(desRot);
			Angle rotOffset2 = (float)rotOffset1 - (float)Angle.ThreeSixty;
			float rampUpTime;
			float rampDownTime;
			float decel;
			if (!curSRV.Equals(0f))
			{
				(decel, rampUpTime, rampDownTime) = Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(new Vector3(0f, 0f, -Mathx.Sign(curSRV)), interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Deceleration);
			}
			else
			{
				decel = 0f;
				rampUpTime = 0f;
				rampDownTime = 0f;
			}
			float sign = Mathx.Sign(curSRV);
			decel *= 0f - sign;
			IAngularDragSolver dragSolver = Ship.Physics.Body?.AngularDragSolver;
			float nebulaDampingFactor = Ship.Nebulas.AngularDampingFactor;
			float curAccel = Ship.Thrusters.AngularAcceleration;
			float rotDecalOffset = CalculateDecelerationDistance(curSRV * sign, decel * sign, rampUpTime, curAccel * sign, rampDownTime, dragSolver, nebulaDampingFactor, 0f) * sign;
			Angle smartRotOffset2 = (float)rotOffset1 - rotDecalOffset;
			Angle smartRotOffset3 = (float)rotOffset2 - rotDecalOffset;
			smartRotOffset = ((Mathx.Abs(smartRotOffset2) <= Mathx.Abs(smartRotOffset3)) ? smartRotOffset2 : smartRotOffset3);
			desiredSRV = (float)smartRotOffset * Ship.Rules.AngularVelocityCalculateFactor;
		}
		else
		{
			desiredSRV = 0f;
			smartRotOffset = Angle.Zero;
		}
		float desiredSRA = desiredSRV - curSRV * Ship.Rules.RetroAngularVelocityCalculateFactor;
		return Mathx.Clamp(desiredSRA, 0f - Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(new Vector3(0f, 0f, -1f), interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel, Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(new Vector3(0f, 0f, 1f), interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel);
	}

	/// <summary>
	/// Returns the desired linear ship-relative acceleration for the specified world-relative position offset.
	/// </summary>
	protected Vector2 GetDesiredLinearSRA(Time interval, Vector2 wrpOffset, Angle smartRotOffset, bool adjustPosition, out Vector2 curSRV, Vector2 overrideSRV = default(Vector2), float overrideFactor = 0f, Vector2 extraSRV = default(Vector2), bool allowOvershoot = false, bool prioritizeRotation = true, bool orbiting = false)
	{
		float shipRot = 0f - (float)Ship.DetRotation;
		Mathx.SinCos(shipRot, out var sinShipRot, out var cosShipRot);
		Vector2 srpOffset = new Vector2(wrpOffset.X * cosShipRot - wrpOffset.Y * sinShipRot, wrpOffset.X * sinShipRot + wrpOffset.Y * cosShipRot);
		Vector2 curWRV = Ship.Physics.Body.LinearVelocity;
		curSRV = new Vector2(curWRV.X * cosShipRot - curWRV.Y * sinShipRot, curWRV.X * sinShipRot + curWRV.Y * cosShipRot);
		curSRV -= extraSRV;
		Vector2 forwardDir;
		if (adjustPosition)
		{
			forwardDir = ((!orbiting && srpOffset.LengthSquared != 0f) ? srpOffset.Normalize() : new Vector2(0f, -1f));
		}
		else
		{
			forwardDir = Vector2.FromAngle(Ship.FlightDirection);
		}
		Vector2 lateralDir = forwardDir.Perp();
		float curForwardSRV = curSRV.ScalarProjectOnto(in forwardDir);
		float curLateralSRV = curSRV.ScalarProjectOnto(in lateralDir);
		float srpOffsetForward = srpOffset.ScalarProjectOnto(in forwardDir);
		float srpOffsetLateral = srpOffset.ScalarProjectOnto(in lateralDir);
		if (!allowOvershoot)
		{
			float rampUpTimeForward;
			float rampDownTimeForward;
			float decelForward;
			if (!curForwardSRV.Equals(0f))
			{
				(decelForward, rampUpTimeForward, rampDownTimeForward) = Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached((float)(-Mathx.Sign(curForwardSRV)) * forwardDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Deceleration);
			}
			else
			{
				decelForward = 0f;
				rampUpTimeForward = 0f;
				rampDownTimeForward = 0f;
			}
			decelForward *= (float)(-Mathx.Sign(curForwardSRV));
			float rampUpTimeLateral;
			float rampDownTimeLateral;
			float decelLateral;
			if (!curLateralSRV.Equals(0f))
			{
				(decelLateral, rampUpTimeLateral, rampDownTimeLateral) = Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached((float)(-Mathx.Sign(curLateralSRV)) * lateralDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Deceleration);
			}
			else
			{
				decelLateral = 0f;
				rampUpTimeLateral = 0f;
				rampDownTimeLateral = 0f;
			}
			decelLateral *= (float)(-Mathx.Sign(curLateralSRV));
			ILinearDragSolver dragSolver = Ship.Physics.Body?.LinearDragSolver;
			float nebulaDampingFactor = Ship.Nebulas.LinearDampingFactor;
			Vector2 curAccel = Ship.Thrusters.WorldLinearAcceleration.RotateAroundOrigin(0f - (float)Ship.DetRotation);
			float curForwardAccel = curAccel.ScalarProjectOnto(in forwardDir);
			float curLateralAccel = curAccel.ScalarProjectOnto(in lateralDir);
			float targetVelForward = Mathx.Min(extraSRV.ScalarProjectOnto(in forwardDir), 0f);
			float targetVelLateral = Mathx.Min(extraSRV.ScalarProjectOnto(in lateralDir), 0f);
			srpOffsetForward -= CalculateDecelerationDistance(curForwardSRV, decelForward, rampUpTimeForward, curForwardAccel, rampDownTimeForward, dragSolver, nebulaDampingFactor, targetVelForward);
			srpOffsetLateral -= CalculateDecelerationDistance(curLateralSRV, decelLateral, rampUpTimeLateral, curLateralAccel, rampDownTimeLateral, dragSolver, nebulaDampingFactor, targetVelLateral);
		}
		float overrideForwardSRV = overrideSRV.ScalarProjectOnto(in forwardDir);
		float overrideLateralSRV = overrideSRV.ScalarProjectOnto(in lateralDir);
		float offsetForwardSRV = srpOffsetForward * Ship.Rules.VelocityCalculateFactor + extraSRV.ScalarProjectOnto(in forwardDir);
		float offsetLateralSRV = srpOffsetLateral * Ship.Rules.VelocityCalculateFactor + extraSRV.ScalarProjectOnto(in lateralDir);
		float desiredForwardSRV = Mathx.Lerp(offsetForwardSRV, overrideForwardSRV, overrideFactor);
		float desiredLateralSRV = Mathx.Lerp(offsetLateralSRV, overrideLateralSRV, overrideFactor);
		float angleSatisfiedFactor = (prioritizeRotation ? Mathx.InverseLerp(Ship.Rules.AngleSatisfiedThreshold.Max, Ship.Rules.AngleSatisfiedThreshold.Min, Mathx.Abs(smartRotOffset)) : 1f);
		float lateralSatisfiedFactor;
		if (!adjustPosition)
		{
			float horizontalVel = curSRV.ScalarProjectOnto(in lateralDir);
			lateralSatisfiedFactor = Mathx.InverseLerp(Ship.Rules.HorizontalSatisfiedThreshold.Max, Ship.Rules.HorizontalSatisfiedThreshold.Min, Mathx.Abs(horizontalVel) / Mathx.Abs(srpOffsetForward));
			if (float.IsNaN(lateralSatisfiedFactor))
			{
				lateralSatisfiedFactor = 1f;
			}
		}
		else
		{
			lateralSatisfiedFactor = 1f;
		}
		desiredForwardSRV *= Mathx.Min(angleSatisfiedFactor, lateralSatisfiedFactor);
		desiredLateralSRV *= angleSatisfiedFactor * (adjustPosition ? 1f : (1f - lateralSatisfiedFactor));
		float minForwardAccel = 0f - Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(-forwardDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel;
		float maxForwardAccel = Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(forwardDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel;
		float minLateralAccel = 0f - Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(-lateralDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel;
		float maxLateralAccel = Ship.Thrusters.CalculateMaximumAccelerationAndRampTimeCached(lateralDir, interval, Rules.ThrusterSRFStrafeFactors, ThrusterManager.ActivationRangeType.Unclamped).Accel;
		float desiredForwardSRA = Mathx.Clamp(desiredForwardSRV - curForwardSRV * Ship.Rules.RetroVelocityCalculateFactor, minForwardAccel, maxForwardAccel);
		float desiredLateralSRA = Mathx.Clamp(desiredLateralSRV - curLateralSRV * Ship.Rules.RetroVelocityCalculateFactor, minLateralAccel, maxLateralAccel);
		if (!adjustPosition && desiredForwardSRA > 0f && !float.IsNaN(_avgForwardThrustRatio))
		{
			float f = GetArrivalTimeMatchFactor();
			desiredForwardSRA *= Mathx.Max(f, _avgForwardThrustRatio - Sim.FixedUpdater.Interval / Ship.Rules.ArrivalTimeRampDown);
		}
		RecordForwardThrustRatio(desiredForwardSRA, maxForwardAccel);
		return desiredForwardSRA * forwardDir + desiredLateralSRA * lateralDir;
	}

	/// <summary>
	/// Returns the distance it will take to decelerate the ship to a stop.
	/// </summary>
	private float CalculateDecelerationDistance(float curSpeed, float deceleration, float decelerationRampUpTime, float acceleration, float accelerationRampDownTime, IScalarDragSolver? dragSolver, float nebulaDampingFactor, float targetsVelocity)
	{
		if (deceleration >= 0f)
		{
			return 0f;
		}
		float dt = Mathx.Clamp(curSpeed * Ship.Rules.DecelerationDistanceDtSpeedRatio, Ship.Rules.DecelerationDistanceDtRange);
		float distance = curSpeed * dt;
		float time = 0f;
		while (curSpeed > 0.01f)
		{
			float decelRampT = ((decelerationRampUpTime > 0f) ? Mathx.InverseLerp(0f, decelerationRampUpTime, time) : 1f);
			curSpeed += deceleration * decelRampT * dt;
			float accelRampT = ((accelerationRampDownTime > 0f) ? Mathx.InverseLerp(accelerationRampDownTime, 0f, time) : 0f);
			curSpeed += acceleration * accelRampT * dt;
			if (curSpeed < 0f)
			{
				curSpeed = 0f;
			}
			else if (dragSolver != null)
			{
				curSpeed = dragSolver.SolveScalarDrag(dt, curSpeed, nebulaDampingFactor);
			}
			distance += curSpeed * dt;
			time += dt;
		}
		return distance - targetsVelocity * time;
	}

	/// <summary>
	/// Adjusts the specified desired location and rotation so that we avoid any ships in the way.
	/// </summary>
	/// <returns>Whether an obstacle is being avoided.</returns>
	protected bool AdjustDesiredDestForAvoidance(ref Vector2 desiredLoc, ref Direction? desiredRot, ref Vector2 overrideSRV, out float overrideFactor, ref bool adjustPosition, CollisionAvoidanceFlags flags, bool adjustRotation, bool isExplicitLoc, HashSet<Circle>? avoidableNebulas, Ship? ignoreShip = null)
	{
		bool ret = false;
		overrideFactor = 0f;
		Circle ourCircle = Ship.DetWorldBoundingCircle;
		Circle destCircle = new Circle(in desiredLoc, Ship.WorldBoundingRadius);
		float extraFormationRadius = GetExtraFormationRadius(ourCircle);
		if ((flags & CollisionAvoidanceFlags.Ships) != 0)
		{
			ret = AdjustDesiredDestForTooClose(ref desiredRot, ref overrideSRV, ref overrideFactor, ref adjustPosition, flags, adjustRotation, isExplicitLoc, ignoreShip, ourCircle, destCircle, extraFormationRadius, ret);
		}
		if (flags != CollisionAvoidanceFlags.None)
		{
			Circle ourAvoidCircle = ourCircle;
			ourAvoidCircle.Radius += Rules.AvoidRadiusBuffer;
			float distToDesiredLoc = ourAvoidCircle.Center.DistanceTo(in desiredLoc);
			Circle searchCircle = new Circle(in ourAvoidCircle.Center, distToDesiredLoc + ourAvoidCircle.Radius);
			using TempList<AvoidanceObstacle> found = TempList<AvoidanceObstacle>.Alloc();
			GetAvoidanceObjects(found, searchCircle, extraFormationRadius, alwaysDoMassCheck: false, ignoreShip, flags, avoidableNebulas);
			bool settledOnAvoidance = false;
			float? soonestCollision = null;
			while (!settledOnAvoidance)
			{
				AvoidanceParameters avoidParams = GetAvoidanceParameters(desiredLoc, isExplicitLoc, ourAvoidCircle, ourCircle, found);
				if ((float)avoidParams.AvoidArc.Width <= 0f || !avoidParams.FirstCollisionTime.HasValue || (soonestCollision.HasValue && avoidParams.FirstCollisionTime >= soonestCollision))
				{
					settledOnAvoidance = true;
					continue;
				}
				soonestCollision = avoidParams.FirstCollisionTime;
				bool preferNearEdge;
				if (adjustPosition || _ObjRadius() >= _Threshold())
				{
					preferNearEdge = avoidParams.AvoidExtentNear < avoidParams.AvoidExtentFar;
				}
				else
				{
					Direction flightDir = Ship.DetWorldFlightDirection;
					preferNearEdge = (float)avoidParams.AvoidArc.NearEdge.AngularDistanceTo(flightDir) <= (float)avoidParams.AvoidArc.FarEdge.AngularDistanceTo(flightDir);
				}
				Vector2 avoidanceLoc;
				Vector2 extendedAvoidanceLoc;
				if (preferNearEdge)
				{
					avoidanceLoc = new Line(in ourCircle.Center, in avoidParams.AvoidArc.NearEdge).FindClosestPoint(in avoidParams.AvoidArcNearObjCenter);
					avoidanceLoc += (avoidanceLoc - ourCircle.Center).Normalize() * (avoidParams.AvoidArcNearObjRadius.GetValueOrDefault() * Rules.AvoidSlowdownAroundRadiusFactor);
					extendedAvoidanceLoc = ourCircle.Center + Vector2.FromAngle(avoidParams.AvoidArc.NearEdge) * distToDesiredLoc;
				}
				else
				{
					avoidanceLoc = new Line(in ourCircle.Center, avoidParams.AvoidArc.FarEdge).FindClosestPoint(in avoidParams.AvoidArcFarObjCenter);
					avoidanceLoc += (avoidanceLoc - ourCircle.Center).Normalize() * (avoidParams.AvoidArcFarObjRadius.GetValueOrDefault() * Rules.AvoidSlowdownAroundRadiusFactor);
					extendedAvoidanceLoc = ourCircle.Center + Vector2.FromAngle(avoidParams.AvoidArc.FarEdge) * distToDesiredLoc;
				}
				Direction d1 = ourCircle.Center.DirectionTo(in desiredLoc);
				Direction d2 = ourCircle.Center.DirectionTo(in avoidanceLoc);
				Angle a = d1.AngularDistanceTo(d2);
				float t = Mathx.InverseLerp(Rules.AvoidSlowdownAroundRadiusAngleRange.Min, Rules.AvoidSlowdownAroundRadiusAngleRange.Max, a);
				desiredLoc = Vector2.Lerp(in extendedAvoidanceLoc, in avoidanceLoc, t);
				Sim.Mode.ClampAIDestination(Ship, ref desiredLoc);
				if (!adjustRotation)
				{
					desiredRot = null;
				}
				ret = true;
				float _ObjRadius()
				{
					return Mathx.Min(avoidParams.AvoidArcNearObjRadius ?? float.PositiveInfinity, avoidParams.AvoidArcFarObjRadius ?? float.PositiveInfinity);
				}
			}
		}
		return ret;
		float _Threshold()
		{
			return Ship.Physics.Body.LinearVelocity.Length() * Rules.AvoidModeVelocityFactorThreshold;
		}
	}

	private AvoidanceParameters GetAvoidanceParameters(Vector2 desiredLoc, bool isExplicitLoc, Circle ourAvoidCircle, Circle ourCircle, List<AvoidanceObstacle> found)
	{
		AvoidanceParameters avoidParams = default;
		Circle destCircle = new Circle(in desiredLoc, Ship.WorldBoundingRadius);
		Vector2 desiredLocDelta = desiredLoc - ourAvoidCircle.Center;
		Vector2 perpNrmlToDesiredLoc = desiredLocDelta.Perp().Normalize();
		float speed = Ship.Physics.Body.LinearVelocity.Length();
		Vector2 ourProjectedVel = (destCircle.Center - ourCircle.Center).Normalize() * speed;
		Direction dirToDesiredLoc = ourAvoidCircle.Center.DirectionTo(in desiredLoc);
		float timeToDesiredLoc = desiredLocDelta.Length / speed;
		avoidParams.AvoidArc = new Arc(dirToDesiredLoc, Angle.Zero);
		avoidParams.AvoidArcNearObjCenter = desiredLoc;
		avoidParams.AvoidArcFarObjCenter = desiredLoc;
		for (int i = 0; i < found.Count; i++)
		{
			Circle theirCircle = found[i].TheirCircle;
			Circle theirAvoidCircle = theirCircle;
			theirAvoidCircle.Radius = Mathx.Min(theirAvoidCircle.Radius, theirAvoidCircle.Center.DistanceTo(in ourAvoidCircle) - 0.01f);
			Ship theirShip = found[i].TheirShip;
			if (isExplicitLoc || found[i].IsDoodad)
			{
				if (ourCircle.DistanceTo(in destCircle) <= ourCircle.DistanceTo(in theirAvoidCircle))
				{
					continue;
				}
				if (!found[i].IsNebula && destCircle.IntersectsWith(in theirAvoidCircle))
				{
					if (theirShip == null)
					{
						continue;
					}
					Circle c = new Circle(in destCircle.Center, destCircle.Radius + Rules.AvoidRadiusBuffer);
					if (theirShip.Parts.DetWorldConvexHullIntersectsWith(c))
					{
						continue;
					}
				}
			}
			AvoidanceObstacle avoidanceObstacle = found[i];
			if ((avoidanceObstacle.TheirCircle.Center - ourAvoidCircle.Center).Dot(in desiredLocDelta) < 0f)
			{
				continue;
			}
			Vector2 theirVel = found[i].TheirVelocity;
			if (!Circle.FindCollisionTime(in theirAvoidCircle, in theirVel, in ourAvoidCircle, in ourProjectedVel, out var t) || !(t > 0f) || !(t < Rules.IgnoreCollisionTimeThreshold) || !(t < timeToDesiredLoc))
			{
				continue;
			}
			if (!avoidParams.FirstCollisionTime.HasValue || t < avoidParams.FirstCollisionTime)
			{
				avoidParams.FirstCollisionTime = t;
			}
			using TempList<AvoidanceObstacle> merged = TempList<AvoidanceObstacle>.Alloc();
			MergeAvoidanceObjects(found, ref i, merged, ourAvoidCircle.Radius * 2f, t);
			for (int j = 0; j < merged.Count; j++)
			{
				Circle mergedAvoidCircle = merged[j].TheirCircle;
				mergedAvoidCircle.Radius = Mathx.Min(mergedAvoidCircle.Radius, mergedAvoidCircle.Center.DistanceTo(in ourAvoidCircle) - 0.01f);
				ref Vector2 center = ref mergedAvoidCircle.Center;
				avoidanceObstacle = merged[j];
				center += avoidanceObstacle.TheirVelocity * t;
				Ship mergedShip = merged[j].TheirShip;
				if (mergedShip != null)
				{
					PartsManager parts = mergedShip.Parts;
					ref Vector2 center2 = ref ourAvoidCircle.Center;
					avoidanceObstacle = merged[j];
					Arc? detWorldConvexHullTangents = parts.GetDetWorldConvexHullTangents(center2 - avoidanceObstacle.TheirVelocity * t, out var nearWorldVertex, out var farWorldVertex, ourAvoidCircle.Radius);
					Arc tangentArc;
					if (detWorldConvexHullTangents.HasValue)
					{
						tangentArc = detWorldConvexHullTangents.GetValueOrDefault();
					}
					else
					{
						tangentArc = Arc.CenteredOn(ourAvoidCircle.Center.DirectionTo(in mergedAvoidCircle.Center), Angle.OneEighty);
						nearWorldVertex = mergedAvoidCircle.Center;
						farWorldVertex = mergedAvoidCircle.Center;
					}
					BoundArcsWithPoints(in avoidParams.AvoidArc, in tangentArc, out avoidParams.AvoidArc, in avoidParams.AvoidArcNearObjCenter, in avoidParams.AvoidArcFarObjCenter, in nearWorldVertex, in farWorldVertex, out avoidParams.AvoidArcNearObjCenter, out avoidParams.AvoidArcFarObjCenter, avoidParams.AvoidArcNearObjRadius, avoidParams.AvoidArcFarObjRadius, mergedAvoidCircle.Radius, mergedAvoidCircle.Radius, out avoidParams.AvoidArcNearObjRadius, out avoidParams.AvoidArcFarObjRadius);
				}
				else
				{
					mergedAvoidCircle.Radius += ourAvoidCircle.Radius;
					Arc tangentArc2 = Arc.FromCircleTangents(in ourAvoidCircle.Center, in mergedAvoidCircle) ?? Arc.CenteredOn(ourAvoidCircle.Center.DirectionTo(in mergedAvoidCircle.Center), Angle.OneEighty);
					BoundArcsWithPoints(in avoidParams.AvoidArc, in tangentArc2, out avoidParams.AvoidArc, in avoidParams.AvoidArcNearObjCenter, in avoidParams.AvoidArcFarObjCenter, in mergedAvoidCircle.Center, in mergedAvoidCircle.Center, out avoidParams.AvoidArcNearObjCenter, out avoidParams.AvoidArcFarObjCenter, avoidParams.AvoidArcNearObjRadius, avoidParams.AvoidArcFarObjRadius, mergedAvoidCircle.Radius, mergedAvoidCircle.Radius, out avoidParams.AvoidArcNearObjRadius, out avoidParams.AvoidArcFarObjRadius);
				}
				float centerDist = (mergedAvoidCircle.Center - ourAvoidCircle.Center).Dot(in perpNrmlToDesiredLoc);
				float nearSide = centerDist - mergedAvoidCircle.Radius;
				float farSide = centerDist + mergedAvoidCircle.Radius;
				avoidParams.AvoidExtentNear = Mathx.Max(avoidParams.AvoidExtentNear, 0f - nearSide);
				avoidParams.AvoidExtentNear = Mathx.Max(avoidParams.AvoidExtentNear, 0f - farSide);
				avoidParams.AvoidExtentFar = Mathx.Max(avoidParams.AvoidExtentFar, nearSide);
				avoidParams.AvoidExtentFar = Mathx.Max(avoidParams.AvoidExtentFar, farSide);
			}
		}
		return avoidParams;
	}

	private bool AdjustDesiredDestForTooClose(ref Direction? desiredRot, ref Vector2 overrideSRV, ref float overrideFactor, ref bool adjustPosition, CollisionAvoidanceFlags flags, bool adjustRotation, bool isExplicitLoc, Ship? ignoreShip, Circle ourCircle, Circle destCircle, float extraFormationRadius, bool ret)
	{
		Circle ourTooCloseCircle = ourCircle;
		ourTooCloseCircle.Radius *= Rules.RepulseRadiusBufferMult;
		Vector2 blendDir = Vector2.Zero;
		using TempList<AvoidanceObstacle> found = TempList<AvoidanceObstacle>.Alloc();
		GetAvoidanceObjects(found, ourTooCloseCircle, extraFormationRadius, alwaysDoMassCheck: true, ignoreShip, flags, null);
		foreach (AvoidanceObstacle item in found)
		{
			AvoidanceObstacle ao = item;
			if (!ourTooCloseCircle.IntersectsWith(in ao.TheirCircle) || (ao.TheirShip != null && !ao.TheirShip.Parts.DetWorldConvexHullIntersectsWith(ourTooCloseCircle)))
			{
				continue;
			}
			if ((isExplicitLoc || ao.IsDoodad) && !ao.IsNebula && destCircle.IntersectsWith(in ao.TheirCircle))
			{
				if (ao.TheirShip == null)
				{
					continue;
				}
				Circle c = new Circle(in destCircle.Center, destCircle.Radius * Rules.RepulseRadiusBufferMult);
				if (ao.TheirShip.Parts.DetWorldConvexHullIntersectsWith(c))
				{
					continue;
				}
			}
			float desiredSqrDist = (ourTooCloseCircle.Radius + ao.TheirCircle.Radius).Squared();
			float actualSqrDist = ourTooCloseCircle.Center.DistanceSquaredTo(in ao.TheirCircle.Center);
			if (actualSqrDist < desiredSqrDist)
			{
				float dist = ourCircle.Center.DistanceTo(in ao.TheirCircle.Center);
				float nearDist = ourCircle.Radius + ao.TheirCircle.Radius;
				float farDist = ourTooCloseCircle.Radius + ao.TheirCircle.Radius;
				float distT = Mathx.InverseLerp(farDist, nearDist, dist);
				float massT = 1f - Ship.Physics.Body.Mass / (Ship.Physics.Body.Mass + ao.TheirMass);
				float t = distT * massT;
				blendDir += (ourTooCloseCircle.Center - ao.TheirCircle.Center).Normalize() * t;
				overrideFactor = Mathx.Max(overrideFactor, t);
			}
		}
		if (blendDir != Vector2.Zero)
		{
			overrideSRV = blendDir.RotateAroundOrigin(0f - (float)Ship.DetRotation) * Ship.Rules.TooCloseVelocityOverrideStrength;
			adjustPosition = true;
			if (!adjustRotation)
			{
				desiredRot = null;
			}
			ret = true;
		}
		return ret;
	}

	private float GetExtraFormationRadius(Circle ourCircle)
	{
		using TempList<FollowCommand> followers = TempList<FollowCommand>.Alloc();
		GetFormationFollowers(followers);
		Circle formationCircle = ourCircle;
		for (int i = 0; i < followers.Count; i++)
		{
			FollowCommand fc = followers[i];
			(Vector2, Direction?) destination = fc.GetDestination();
			Circle theirCircle = new Circle(in destination.Item1, fc.Ship.WorldBoundingRadius);
			float radius = ourCircle.Center.DistanceTo(in theirCircle.Center) + theirCircle.Radius;
			formationCircle.Radius = Mathx.Max(formationCircle.Radius, radius);
		}
		return formationCircle.Radius - ourCircle.Radius;
	}

	/// <summary>
	/// Gets a list of objects that should be avoided.
	/// </summary>
	private void GetAvoidanceObjects(List<AvoidanceObstacle> found, Circle searchCircle, float extraFormationRadius, bool alwaysDoMassCheck, Ship? ignoreShip, CollisionAvoidanceFlags flags, HashSet<Circle>? avoidableNebulas)
	{
		if ((flags & CollisionAvoidanceFlags.Ships) != 0)
		{
			using TempList<Ship> foundShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			Circle shipSearchCircle = new Circle(in searchCircle.Center, Mathx.Min(searchCircle.Radius, Ship.Sensors.RadarRadius));
			Sim.Ships.DetFindIntersectingWith(shipSearchCircle, foundShips, approximate: true);
			foreach (Ship ship in foundShips)
			{
				if (!_ShouldSkipAvoidanceWith(ship))
				{
					found.Add(new AvoidanceObstacle(ship.DetWorldBoundingCircle, ship, ship.Physics.Body.Mass, ship.Physics.Body.LinearVelocity, isDoodad: false, isNebula: false));
				}
			}
		}
		if ((flags & CollisionAvoidanceFlags.Doodads) != 0)
		{
			for (int i = 0; i < Sim.Doodads.AvoidableDoodads.Count; i++)
			{
				IAvoidableDoodad doodad = Sim.Doodads.AvoidableDoodads[i];
				if (doodad.MatchesTags(Rules.AvoidableDoodadTags))
				{
					Circle theirCircle = doodad.WorldCircle;
					if (searchCircle.IntersectsWith(in theirCircle))
					{
						found.Add(new AvoidanceObstacle(theirCircle.Inflate(extraFormationRadius), null, doodad.Mass, doodad.LinearVelocity, isDoodad: true, isNebula: false));
					}
				}
			}
		}
		if ((flags & CollisionAvoidanceFlags.Nebulas) == 0 || avoidableNebulas == null)
		{
			return;
		}
		foreach (Circle avoidableNebula in avoidableNebulas)
		{
			found.Add(new AvoidanceObstacle(avoidableNebula.Inflate(extraFormationRadius), null, float.PositiveInfinity, Vector2.Zero, isDoodad: false, isNebula: true));
		}
		bool _ShouldSkipAvoidanceWith(Ship ship2)
		{
			if (ship2 == Ship || ship2 == ignoreShip)
			{
				return true;
			}
			float insignificantMassThreshold = Ship.Physics.Body.Mass * Rules.AvoidInsignificantMassFactor;
			if ((alwaysDoMassCheck || ship2.IsJunk || ship2.IsEnemiesWith(Ship) || !ship2.IsSignificant) && ship2.Physics.Body.Mass < insignificantMassThreshold)
			{
				return true;
			}
			if (ship2.Commands.CurConfirmedCommand is FollowCommand fc && fc.IsFollowingConfirmed(Ship))
			{
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Fills the specified merged list with all objects from the candidates list that should be "merged" together and avoided as a whole.
	/// </summary>
	private void MergeAvoidanceObjects(List<AvoidanceObstacle> candidates, ref int rootIndex, List<AvoidanceObstacle> merged, float separatingDist, float time)
	{
		merged.Add(candidates[rootIndex]);
		candidates.RemoveAt(rootIndex--);
		for (int i = 0; i < merged.Count; i++)
		{
			AvoidanceObstacle root = merged[i];
			for (int j = candidates.Count - 1; j >= 0; j--)
			{
				AvoidanceObstacle avoidanceObstacle = candidates[j];
				if (!((avoidanceObstacle.TheirVelocity - root.TheirVelocity).LengthSquared > Rules.AvoidanceMergeSpeedThreshold.Squared()))
				{
					ref readonly Circle theirCircle = ref root.TheirCircle;
					avoidanceObstacle = candidates[j];
					if (!(theirCircle.DistanceTo(in avoidanceObstacle.TheirCircle) > separatingDist))
					{
						avoidanceObstacle = candidates[j];
						Vector2 axisNrml = (avoidanceObstacle.TheirCircle.Center - root.TheirCircle.Center).Normalize();
						Range<float> rootExtents = _GetConvexHullExtents(axisNrml, root.TheirCircle, root.TheirShip);
						Range<float> otherExtents = _GetConvexHullExtents(axisNrml, candidates[j].TheirCircle, candidates[j].TheirShip);
						bool merge = false;
						if (rootExtents.Min > otherExtents.Max)
						{
							if (rootExtents.Min - otherExtents.Max < separatingDist)
							{
								merge = true;
							}
						}
						else if (rootExtents.Max < otherExtents.Min)
						{
							if (rootExtents.Max - otherExtents.Min < separatingDist)
							{
								merge = true;
							}
						}
						else
						{
							merge = true;
						}
						if (merge)
						{
							merged.Add(candidates[j]);
							candidates.RemoveAt(j);
							if (j <= rootIndex)
							{
								rootIndex--;
							}
						}
					}
				}
			}
		}
		static Range<float> _GetConvexHullExtents(Vector2 v, Circle circle, Ship? theirShip)
		{
			if (theirShip != null)
			{
				return theirShip.Parts.GetDetWorldConvexHullExtents(v);
			}
			float center = circle.Center.ScalarProjectOnto(in v);
			return new Range<float>(center - circle.Radius, center + circle.Radius);
		}
	}

	/// <summary>
	/// Returns the smallest Arc that contains the specified Arcs.
	/// </summary>
	private static void BoundArcsWithPoints(in Arc arc1, in Arc arc2, out Arc newArc, in Vector2 arc1NearPoint, in Vector2 arc1FarPoint, in Vector2 arc2NearPoint, in Vector2 arc2FarPoint, out Vector2 newNearPoint, out Vector2 newFarPoint, float? arc1NearRadius, float? arc1FarRadius, float? arc2NearRadius, float? arc2FarRadius, out float? newNearRadius, out float? newFarRadius)
	{
		if ((float)arc1.NearEdge.PositiveAngleTo(arc2.NearEdge) <= (float)arc1.Width)
		{
			if ((float)arc1.NearEdge.PositiveAngleTo(arc2.FarEdge) <= (float)arc1.Width)
			{
				newArc = arc1;
				newNearPoint = arc1NearPoint;
				newFarPoint = arc1FarPoint;
				newNearRadius = arc1NearRadius;
				newFarRadius = arc1FarRadius;
			}
			else
			{
				newArc = Arc.FromEdges(arc1.NearEdge, arc2.FarEdge);
				newNearPoint = arc1NearPoint;
				newFarPoint = arc2FarPoint;
				newNearRadius = arc1NearRadius;
				newFarRadius = arc2FarRadius;
			}
			return;
		}
		if ((float)arc2.NearEdge.PositiveAngleTo(arc1.NearEdge) <= (float)arc2.Width)
		{
			if ((float)arc2.NearEdge.PositiveAngleTo(arc1.FarEdge) <= (float)arc2.Width)
			{
				newArc = arc2;
				newNearPoint = arc2NearPoint;
				newFarPoint = arc2FarPoint;
				newNearRadius = arc2NearRadius;
				newFarRadius = arc2FarRadius;
			}
			else
			{
				newArc = Arc.FromEdges(arc2.NearEdge, arc1.FarEdge);
				newNearPoint = arc2NearPoint;
				newFarPoint = arc1FarPoint;
				newNearRadius = arc2NearRadius;
				newFarRadius = arc2FarRadius;
			}
			return;
		}
		Arc candidate1 = Arc.FromEdges(arc1.NearEdge, arc2.FarEdge);
		Arc candidate2 = Arc.FromEdges(arc2.NearEdge, arc1.FarEdge);
		if ((float)candidate1.Width <= (float)candidate2.Width)
		{
			newArc = candidate1;
			newNearPoint = arc1NearPoint;
			newFarPoint = arc2FarPoint;
			newNearRadius = arc1NearRadius;
			newFarRadius = arc2FarRadius;
		}
		else
		{
			newArc = candidate2;
			newNearPoint = arc2NearPoint;
			newFarPoint = arc1FarPoint;
			newNearRadius = arc2NearRadius;
			newFarRadius = arc1FarRadius;
		}
	}

	/// <summary>
	/// Fills the specified set with all of the nebula coordinates from the ship's current location to the specified destination.
	/// </summary>
	protected void GetAvoidableNebulasOnPath(Vector2 dest, HashSet<Circle> nebulas)
	{
		float nebSizeFactor = Sim.Mode.GetNebulaSizeFactor();
		Vector2 start = Ship.DetWorldCenter;
		Vector2 raytraceOffset = (dest - start).Normalize() * (Ship.WorldBoundingRadius + Sim.Nebulas.Rules.MaxDefaultAvoidDistance * nebSizeFactor);
		Vector2 raytracePerpOffset = raytraceOffset.Perp();
		using TempHashSet<TriCoord> coords = TempHashSet<TriCoord>.Alloc();
		Sim.Nebulas.Raytrace(start + raytracePerpOffset, dest + raytraceOffset + raytracePerpOffset, coords);
		Sim.Nebulas.Raytrace(start - raytracePerpOffset, dest + raytraceOffset - raytracePerpOffset, coords);
		bool onlyIfExplored = Ship.IsHumanPlayerShip;
		NebulaTypeRules curType = Ship.Nebulas.DominantType;
		NebulaTypeRules destType = Sim.Nebulas.GetDominantInsideType(dest, NebulaFeatherType.LogicalFeather, 0f, onlyIfExplored)?.TypeRules;
		foreach (TriCoord tri in coords)
		{
			NebulaTypeRules type = Sim.Nebulas.GetTypeAt(tri, onlyIfExplored);
			if (type != null && type != curType && type != destType)
			{
				float? defaultAvoidDistance = type.DefaultAvoidDistance;
				if (defaultAvoidDistance.HasValue)
				{
					float defaultAvoidDist = defaultAvoidDistance.GetValueOrDefault();
					Circle c = Sim.Nebulas.GetAvoidanceCircle(tri, type.ID, start, dest);
					c.Radius += defaultAvoidDist * nebSizeFactor;
					nebulas.Add(c);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether any of the nebulas between the ship's current location and the destination should be avoided.
	/// </summary>
	protected bool HasAvoidableNebulasOnPath(Vector2 dest, NebulaTypeRules? destType, bool onlyIfExplored, bool checkAvoidableDoodads)
	{
		float nebSizeFactor = Sim.Mode.GetNebulaSizeFactor();
		Vector2 start = Ship.DetWorldCenter;
		Vector2 raytraceOffset = (dest - start).Normalize() * (Ship.WorldBoundingRadius + Sim.Nebulas.Rules.MaxDefaultAvoidDistance * nebSizeFactor);
		Vector2 raytracePerpOffset = raytraceOffset.Perp();
		using TempHashSet<TriCoord> coords = TempHashSet<TriCoord>.Alloc();
		Sim.Nebulas.Raytrace(start + raytracePerpOffset, dest + raytraceOffset + raytracePerpOffset, coords);
		Sim.Nebulas.Raytrace(start - raytracePerpOffset, dest + raytraceOffset - raytracePerpOffset, coords);
		float triSize = Sim.Nebulas.TriangleSize;
		foreach (TriCoord tri in coords)
		{
			NebulaTypeRules type = Sim.Nebulas.GetTypeAt(tri, onlyIfExplored);
			if (type != null && type != destType && type.DefaultAvoidDistance.HasValue)
			{
				return true;
			}
			if (checkAvoidableDoodads)
			{
				Vector2 center = tri.Center * triSize;
				if (Sim.Doodads.ShouldAvoidLocation(center, Rules.AvoidableDoodadTags))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Adjusts the specified desired destination to navigate around nebulas as necessary.
	/// </summary>
	/// <returns>Whether the destination was adjusted.</returns>
	protected bool AdjustDesiredDestForNebulaPathfinding(ref Vector2 desiredDest, out bool success, ref PathfindCache cache)
	{
		TriCoord startTri = Sim.Nebulas.GetCoordUnderWorldPoint(Ship.DetWorldCenter);
		TriCoord value = startTri;
		TriCoord? cachedAtTri = cache.CachedAtTri;
		if (value == cachedAtTri)
		{
			success = cache.Success;
			if (success)
			{
				Vector2? nextDestination = cache.NextDestination;
				if (nextDestination.HasValue)
				{
					Vector2 nextDest = nextDestination.GetValueOrDefault();
					desiredDest = nextDest;
					return true;
				}
			}
			return false;
		}
		cache.CachedAtTri = startTri;
		bool onlyIfExplored = Ship.IsHumanPlayerShip;
		NebulaTypeRules destType = Sim.Nebulas.GetDominantInsideType(desiredDest, NebulaFeatherType.LogicalFeather, 0f, onlyIfExplored)?.TypeRules;
		if (!HasAvoidableNebulasOnPath(desiredDest, destType, onlyIfExplored, checkAvoidableDoodads: true))
		{
			cache.Success = true;
			cache.NextDestination = null;
			success = true;
			return false;
		}
		using TempHashSet<NebulaTypeRules> treatAsPassable = TempHashSet<NebulaTypeRules>.Alloc();
		if (destType != null)
		{
			treatAsPassable.Add(destType);
		}
		using TempList<TriCoord> path = TempList<TriCoord>.Alloc();
		Vector2 ourLoc = Ship.DetWorldCenter;
		success = !float.IsPositiveInfinity(Sim.Nebulas.FindShortestPath(ourLoc, desiredDest, path, out var avoidedNebulas, onlyIfExplored, treatAsPassable, Rules.AvoidableDoodadTags));
		if (!success || path.Count <= 2)
		{
			cache.Success = success;
			cache.NextDestination = null;
			return false;
		}
		int index = 1;
		float triSize = Sim.Nebulas.TriangleSize;
		for (; index + 1 < path.Count; index++)
		{
			Vector2 center = path[index + 1].Center * triSize;
			if (HasAvoidableNebulasOnPath(center, destType, onlyIfExplored, avoidedNebulas))
			{
				break;
			}
		}
		cache.Success = true;
		if (index < path.Count)
		{
			TriCoord nextTri = path[Mathx.Min(index, path.Count - 1)];
			TriCoord ourTri = Sim.Nebulas.GetCoordUnderWorldPoint(ourLoc);
			if (nextTri != ourTri)
			{
				cache.NextDestination = (desiredDest = nextTri.Center * triSize);
				return true;
			}
			cache.NextDestination = null;
		}
		return false;
	}

	/// <summary>
	/// Records the specified ratio of the ship's current forward thrust compared to its maximum forward thrust.
	/// </summary>
	private void RecordForwardThrustRatio(float thrust, float maxThrust)
	{
		if (maxThrust <= 0.01f)
		{
			_forwardThrustRatios.Clear();
			_totalForwardThrustRatio = 0f;
			return;
		}
		float factor = Mathx.Clamp(thrust / maxThrust, 0.05f, 1f);
		if (_forwardThrustRatios.Count >= Ship.Rules.ForwardThrustRatioHistoryCount)
		{
			_totalForwardThrustRatio -= _forwardThrustRatios.Dequeue();
		}
		_forwardThrustRatios.Enqueue(factor);
		_totalForwardThrustRatio += factor;
	}

	/// <summary>
	/// Returns the value that should be multiplied with the ship's forward acceleration to slow it down
	/// for the purpose of matching arrival times with other ships.
	/// </summary>
	private float GetArrivalTimeMatchFactor()
	{
		if (float.IsNaN(_avgForwardThrustRatio))
		{
			return 1f;
		}
		float ourArrivalTime = GetPredictedArrivalTime(this);
		if (float.IsPositiveInfinity(ourArrivalTime))
		{
			return 1f;
		}
		ourArrivalTime *= _avgForwardThrustRatio;
		using TempList<Command> matches = TempList<Command>.Alloc();
		GetArrivalTimeMatches(matches);
		if (matches.Count == 0)
		{
			return 1f;
		}
		float worstArrivalTime = 0f;
		foreach (Command c in matches)
		{
			if (c == null)
			{
				return 0f;
			}
			float theirRatio = c._avgForwardThrustRatio;
			if (!float.IsNaN(theirRatio))
			{
				float theirArrivalTime = c.GetPredictedArrivalTime(this);
				if (float.IsPositiveInfinity(theirArrivalTime))
				{
					return 0f;
				}
				theirArrivalTime *= theirRatio;
				worstArrivalTime = Mathx.Max(worstArrivalTime, theirArrivalTime - Ship.Rules.ArrivalTimeOptimisticBuffer);
			}
		}
		return Mathx.Clamp01(ourArrivalTime / worstArrivalTime);
	}

	/// <summary>
	/// Fills the specified list with the commands whose arrival times should be matched by this command.
	/// </summary>
	private void GetArrivalTimeMatches(List<Command?> matches)
	{
		foreach (var (shipID, commandID2) in MatchArrivalTimesOf)
		{
			Ship ship = Sim.Ships[shipID];
			if (ship == null || ship.Metadata.Team != Ship.Metadata.Team || !Ship.Commands.CanExecuteCommands)
			{
				continue;
			}
			Command c = ship.Commands.CurConfirmedCommand;
			if (c != null)
			{
				if (c.UniqueID == commandID2)
				{
					matches.Add(c);
				}
				else if (ship.Commands.GetConfirmedCommand(commandID2) != null)
				{
					matches.Clear();
					matches.Add(null);
					return;
				}
			}
		}
		if (!MatchArrivalTimesOfFormationFollowers)
		{
			return;
		}
		using TempList<FollowCommand> follows = TempList<FollowCommand>.Alloc();
		FollowCommand.GetFollowsForShip(Ship, follows);
		foreach (FollowCommand fc in follows)
		{
			if (fc.Ship.Metadata.Team == Ship.Metadata.Team && fc.IsFormation && Ship.Commands.CanExecuteCommands && fc.Ship.Commands.CurConfirmedCommand == fc)
			{
				matches.Add(fc);
			}
		}
	}

	/// <summary>
	/// Fills the specified list with the ships that are following this ship in formation.
	/// </summary>
	protected void GetFormationFollowers(List<FollowCommand> followers)
	{
		using TempList<FollowCommand> follows = TempList<FollowCommand>.Alloc();
		FollowCommand.GetFollowsForShip(Ship, follows);
		foreach (FollowCommand fc in follows)
		{
			if (fc.Ship.Metadata.Team == Ship.Metadata.Team && fc.IsFormation && Ship.Commands.CanExecuteCommands && fc.Ship.Commands.CurConfirmedCommand == fc)
			{
				followers.Add(fc);
			}
		}
	}

	/// <summary>
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected abstract float GetPredictedArrivalTime(Command whoIsAsking);

	/// <summary>
	/// Adds an adjustment widget to this command.
	/// </summary>
	protected void AddWidget(CommandWidget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		_widgets.Add(widget);
	}
}
