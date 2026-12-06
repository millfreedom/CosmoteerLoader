using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Logging;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew;

/// <summary>
/// Represents a single crew on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType]
internal class ShipCrew : CrewSoul.ICrewForm, IFocusTarget, ShipCrewManager.IShipCrewMembers, IGenericSerializable, IGeometryRefreshable
{
	/// <summary>
	/// Flags that indicate updates that need to be performed.
	/// </summary>
	[Flags]
	private enum UpdateFlags
	{
		UpdateQuads = 1,
		UpdateStaticQuads = 2,
		UnassignJob = 4,
		RegisterPath = 8,
		Arrived = 0x10,
		Stunned = 0x20
	}

	/// <summary>
	/// Specifies how a crew should be animated.
	/// </summary>
	private enum CrewAnimation
	{
		Walk,
		Carry,
		Operate,
		Idle
	}

	/// <summary>
	/// Stores data that needs to be passed between crew update functions but doesn't need to actually be persisted in the crew object.
	/// </summary>
	public struct CrewUpdateData
	{
		public Halfling.Geometry.Vector2 NewLocation;

		public Direction NewRotation;

		public TravelDirection TravelDirection;

		public float AnimationSpeedFactor;
	}

	/// <summary>
	/// Contains methods of ShipCrewManager that should only be called by crew.
	/// </summary>
	public interface IShipCrewManagerMembers
	{
		/// <summary>
		/// Should be called by the crew when its current cell has changed.
		/// </summary>
		void OnCrewCellChanged(ShipCrew c, IntVector2 oldCell, IntVector2 newCell);
	}

	/// <summary>
	/// Contains methods of Part that should only be called by ShipCrew.
	/// </summary>
	public interface IPartMembers
	{
		/// <summary>
		/// Should be called ONLY BY A crew when that crew enters this part.
		/// </summary>
		void OnCrewEntered(ShipCrew crew);

		/// <summary>
		/// Should be called ONLY BY A crew when that crew leaves this part.
		/// </summary>
		void OnCrewLeft(ShipCrew crew);
	}

	/// <summary>
	/// Contains members of Door that should only be called by ShipCrew.
	/// </summary>
	public interface IDoorMembers
	{
		/// <summary>
		/// Increases the number of crew holding this door open by one.
		/// If that number is at least one then the door will be rendered as open.
		/// </summary>
		void OpenDoor();

		/// <summary>
		/// Decreases the number of crew holding this door open by one.
		/// If that number is zero then the door will be rendered as closed.
		/// </summary>
		void CloseDoor();
	}

	/// <summary>
	/// Compares crew update times.
	/// </summary>
	public class UpdateTimeComparer : IComparer<ShipCrew>
	{
		public static readonly UpdateTimeComparer Instance = new UpdateTimeComparer();

		private UpdateTimeComparer()
		{
		}

		public int Compare(ShipCrew? x, ShipCrew? y)
		{
			int ret = x.NextUpdateAt.CompareTo(y.NextUpdateAt);
			if (ret == 0)
			{
				return x.Soul.UniqueID.CompareTo(y.Soul.UniqueID);
			}
			return ret;
		}
	}

	private static readonly ConditionalWeakTable<ShipCrew, Wrapper<Time>> s_airlockTransferDelays = new ConditionalWeakTable<ShipCrew, Wrapper<Time>>();

	private static readonly ConditionalWeakTable<ShipCrew, Wrapper<Time>> s_stunDelays = new ConditionalWeakTable<ShipCrew, Wrapper<Time>>();

	private CrewAnimation _curAnim = CrewAnimation.Idle;

	private float _curAnimSpeed = 1f;

	private float _curAnimStartTime;

	private Halfling.Geometry.Vector2 _prevLoc;

	private Direction _prevRot;

	private int _quadsStartIndex;

	private CrewPath? _path;

	private UpdateFlags _updateFlags;

	private Ship? p_ship;

	private Halfling.Geometry.Vector2 p_location;

	private Direction p_rotation;

	/// <summary>
	/// Gets the CrewSoul object for this crew.
	/// </summary>
	public CrewSoul Soul { get; }

	/// <summary>
	/// Gets the rules for the crew.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets the Ship on which this ShipCrew exists.
	/// </summary>
	public Ship? Ship => p_ship;

	/// <summary>
	/// Sets the Ship on which this ShipCrew exists.
	/// </summary>
	Ship? ShipCrewManager.IShipCrewMembers.Ship
	{
		set
		{
			if (value != p_ship)
			{
				if (p_ship != null)
				{
					OnDetaching();
				}
				if (value != null)
				{
					OnAttaching(value);
				}
				p_ship = value;
				if (p_ship != null)
				{
					OnAttached();
				}
			}
		}
	}

	/// <summary>
	/// Gets the SimRoot containing this ShipCrew.
	/// </summary>
	public SimRoot? Sim => Ship?.Sim;

	/// <summary>
	/// Gets the GameRoot containing this ShipCrew.
	/// </summary>
	public GameRoot? Game => Ship?.Game;

	/// <summary>
	/// Gets the ship-relative location of this crew.
	/// </summary>
	public Halfling.Geometry.Vector2 Location => p_location;

	/// <summary>
	/// Gets the ship-relative rotation of this crew.
	/// </summary>
	public Direction Rotation => p_rotation;

	/// <summary>
	/// Gets the deterministic world-relative location of this crew.
	/// </summary>
	public Halfling.Geometry.Vector2 DetWorldLocation => Ship.DetTransformPointToWorld(Location);

	/// <summary>
	/// Gets the deterministic world-relative rotation of this crew.
	/// </summary>
	public Direction DetWorldRotation => Ship.DetTransformRotationToWorld(Rotation);

	/// <summary>
	/// If not null, determines the location at which this crew will be rendered.
	/// </summary>
	public Halfling.Geometry.Vector2? OverrideApparentLocation
	{
		get;
		set
		{
			Halfling.Geometry.Vector2? vector = value;
			Halfling.Geometry.Vector2? vector2 = field;
			if (vector.HasValue != vector2.HasValue || (vector.HasValue && vector.GetValueOrDefault() != vector2.GetValueOrDefault()))
			{
				field = value;
				SetNeedsUpdateQuads(updateStatic: false, Ship != null);
			}
		}
	}

	/// <summary>
	/// If not null, determines that rotation at which this crew will be rendered.
	/// </summary>
	public Direction? OverrideApparentRotation
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				SetNeedsUpdateQuads(updateStatic: false, Ship != null);
			}
		}
	}

	/// <summary>
	/// Gets the current ship cell on which this crew is standing.
	/// </summary>
	public IntVector2 CurrentCell => Cosmoteer.Ships.Ship.GetCellFromShipLoc(Location);

	/// <summary>
	/// Gets the part in which this crew is currently standing.
	/// </summary>
	public Part? CurrentPart
	{
		get;
		private set
		{
			if (field != value)
			{
				((IPartMembers)field)?.OnCrewLeft(this);
				field = value;
				((IPartMembers)field)?.OnCrewEntered(this);
			}
		}
	}

	/// <summary>
	/// Gets the door that is currently being held open by this crew.
	/// </summary>
	public Door? CurrentOpenedDoor
	{
		get;
		private set
		{
			if (field != value)
			{
				((IDoorMembers)field)?.CloseDoor();
				field = value;
				((IDoorMembers)field)?.OpenDoor();
			}
		}
	}

	/// <summary>
	/// Gets the direction in which this crew is currently traveling.
	/// </summary>
	public TravelDirection TravelDirection { get; private set; }

	/// <summary>
	/// Tracks the "time" (as tracked by the ShipCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
	/// </summary>
	public double NextUpdateAt { get; private set; } = double.NaN;

	/// <summary>
	/// Tracks the "time" (as tracked by the ShipCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
	/// </summary>
	double ShipCrewManager.IShipCrewMembers.NextUpdateAt
	{
		get
		{
			return NextUpdateAt;
		}
		set
		{
			NextUpdateAt = value;
		}
	}

	/// <summary>
	/// Gets the ship-relative interpolated location of this crew.
	/// This is NOT deterministic!
	/// </summary>
	public Halfling.Geometry.Vector2 InterpolatedLocation
	{
		get
		{
			float startTime = Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex].V1.CrewTime;
			float t = (float)Mathx.InverseLerp(startTime, startTime + 1f, Ship.Crew.InterpolatedCrewTime);
			return Halfling.Geometry.Vector2.Lerp(in _prevLoc, Location, t);
		}
	}

	/// <summary>
	/// Gets the world-relative interpolated location of this crew.
	/// This is NOT deterministic!
	/// </summary>
	public Halfling.Geometry.Vector2 InterpolatedWorldLocation => Ship.TransformPointToWorld(InterpolatedLocation);

	/// <summary>
	/// Gets the ship-relative "implicit" location of this crew that is somewhere between its current and previous Location. Should be used for some calculations that need a more precise location.
	/// </summary>
	public Halfling.Geometry.Vector2 ImplicitLocation
	{
		get
		{
			float t = (float)Mathx.InverseLerp(NextUpdateAt - 1.0, NextUpdateAt, Ship.Crew.CrewTime);
			return Halfling.Geometry.Vector2.Lerp(in _prevLoc, Location, t);
		}
	}

	/// <summary>
	/// Gets the ship-relative interpolated rotation of this crew.
	/// This is NOT deterministic!
	/// </summary>
	public Direction InterpolatedRotation
	{
		get
		{
			float startTime = Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex].V1.CrewTime;
			float t = (float)Mathx.InverseLerp(startTime, startTime + 1f, Ship.Crew.InterpolatedCrewTime);
			return Direction.Lerp(_prevRot, Rotation, t);
		}
	}

	/// <summary>
	/// Gets the world-relative interpolated rotation of this crew.
	/// This is NOT deterministic!
	/// </summary>
	public Direction InterpolatedWorldRotation => Ship.TransformRotationToWorld(InterpolatedRotation);

	/// <summary>
	/// Gets the current visual location of this crew, taking into consideration interpolation and overriding.
	/// This is NOT deterministic!
	/// </summary>
	public Halfling.Geometry.Vector2 VisualLocation => OverrideApparentLocation ?? InterpolatedLocation;

	/// <summary>
	/// Gets the current visual rotation of this crew, taking into consideration interpolation and overriding.
	/// This is NOT deterministic!
	/// </summary>
	public Direction VisualRotation => OverrideApparentRotation ?? InterpolatedRotation;

	/// <summary>
	/// Gets the world-relative visual location of this crew.
	/// </summary>
	public Halfling.Geometry.Vector2 WorldVisualLocation => Ship.TransformPointToWorld(VisualLocation);

	/// <summary>
	/// Gets the world-relative visual rotation of this crew.
	/// </summary>
	public Direction WorldVisualRotation => Ship.TransformRotationToWorld(VisualRotation);

	/// <summary>
	/// Gets whether this crew currently has a path.
	/// </summary>
	[MemberNotNullWhen(true, "_path")]
	public bool HasPath
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		[MemberNotNullWhen(true, "_path")]
		get
		{
			if (_path != null)
			{
				return _path.Crew == this;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the approximate length of remaining path to travel, or 0 if there is no path set.
	/// </summary>
	public float RemainingPathLength
	{
		get
		{
			if (!HasPath)
			{
				return 0f;
			}
			return _path.RemainingLength;
		}
	}

	/// <summary>
	/// Gets whether this crew is currently on board its home ship.
	/// </summary>
	public bool IsOnHomeShip
	{
		get
		{
			if (Soul.HomeShip != null)
			{
				return Ship == Soul.HomeShip;
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether there is an exit airlock accessible by this crew.
	/// </summary>
	public bool HasAirlockAccess
	{
		get
		{
			if (CurrentPart != null)
			{
				return Airlock.HasContiguousWith(CurrentPart, CurrentCell);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the ObjectID that should be used for enqueuing deterministic callbacks for this crew.
	/// </summary>
	ObjectID CrewSoul.ICrewForm.EnqueueDeterministicID => Ship.UniqueID;

	/// <summary>
	/// Gets the world-relative velocity of this crew.
	/// </summary>
	Halfling.Geometry.Vector2 CrewSoul.ICrewForm.WorldVelocity => Ship.Physics.Body.GetLinearVelocityFromLocalPoint(Location);

	/// <summary>
	/// Gets the parent node of this crew.
	/// </summary>
	SceneNode? CrewSoul.ICrewForm.Parent => Ship;

	/// <summary>
	/// Gets the random number generator that can be used from the crew's current thread.
	/// </summary>
	FastRand CrewSoul.ICrewForm.Rand => Ship?.Rand ?? throw new InvalidOperationException("Not attached to a ship.");

	Halfling.Geometry.Vector2 IFocusTarget.WorldCenter => WorldVisualLocation;

	Halfling.Geometry.Vector2 IFocusTarget.WorldVelocity => Ship.Physics.Body.GetLinearVelocityFromLocalPoint(InterpolatedLocation);

	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Creates a new ShipCrew.
	/// </summary>
	public ShipCrew(CrewSoul soul, Halfling.Geometry.Vector2 loc, Direction rot)
	{
		if (soul == null)
		{
			throw new ArgumentNullException("soul");
		}
		Soul = soul;
		UpdateAnimation(0f);
		SetLocation(loc, lerpFromPrevious: false, queueGeometryRefresh: false, clearPath: false);
		SetRotation(rot, lerpFromPrevious: false, queueGeometryRefresh: false);
	}

	/// <summary>
	/// Reads a new ShipCrew from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ShipCrew(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<CrewSoul>(), reader.ReadFromPath<Halfling.Geometry.Vector2>("Location"), reader.ReadFromPath<Direction>("Rotation"))
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<Time>("StunDelay", out var delay))
		{
			s_stunDelays.Add(this, new Wrapper<Time>(delay));
			_updateFlags |= UpdateFlags.Stunned;
		}
	}

	/// <summary>
	/// Generates the integrity hash for this crew.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Soul.GetIntegrityHash(iHash);
		Location.GetIntegrityHash(iHash);
		Rotation.GetIntegrityHash(iHash);
		NextUpdateAt.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Sets the location of this crew.
	/// </summary>
	/// <param name="lerpFromPrevious">If true, this crew's graphics will be lerped from its previous location.</param>
	public void SetLocation(Halfling.Geometry.Vector2 value, bool lerpFromPrevious, bool queueGeometryRefresh, bool clearPath)
	{
		if (lerpFromPrevious)
		{
			_prevLoc = p_location;
		}
		else
		{
			_prevLoc = value;
		}
		if (!(value != p_location))
		{
			return;
		}
		IntVector2 oldCell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(p_location);
		p_location = value;
		IntVector2 newCell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(value);
		if (newCell != oldCell && Ship != null)
		{
			((IShipCrewManagerMembers)Ship.Crew).OnCrewCellChanged(this, oldCell, newCell);
			UpdateCurrentPart();
			if (CurrentPart == null)
			{
				Logger.Log("Current cell: " + CurrentCell);
				Logger.Log("Current location: " + Location);
				throw new Exception("Internal error: Unexpectedly not standing on a part.");
			}
		}
		if (clearPath && HasPath)
		{
			Ship.Paths.ReleasePath(_path, releaseLists: false);
			_path = null;
		}
		SetNeedsUpdateQuads(updateStatic: false, queueGeometryRefresh);
	}

	/// <summary>
	/// Sets the current rotation of this crew.
	/// </summary>
	/// <param name="lerpFromPrevious">If true, this crew's graphics will be lerped from its previous rotation.</param>
	public void SetRotation(Direction value, bool lerpFromPrevious, bool queueGeometryRefresh)
	{
		if (lerpFromPrevious)
		{
			_prevRot = p_rotation;
		}
		else
		{
			_prevRot = value;
		}
		if (value != p_rotation)
		{
			p_rotation = value;
			SetNeedsUpdateQuads(updateStatic: false, queueGeometryRefresh);
		}
	}

	/// <summary>
	/// Should be called when the current part may have changed so that it can be updated.
	/// </summary>
	public void UpdateCurrentPart()
	{
		CurrentPart = Ship?.Parts[CurrentCell];
	}

	/// <summary>
	/// Converts this ShipCrew to a SpaceCrew, removing it from the ship and adding it to the simulation.
	/// </summary>
	public SpaceCrew ConvertToSpaceCrew()
	{
		Halfling.Geometry.Vector2 loc = Ship.DetTransformPointToWorld(Location);
		Direction rot = Ship.DetTransformRotationToWorld(Rotation);
		SimRoot sim = Sim;
		Halfling.Geometry.Vector2 velocity = Ship.Physics.Body?.GetLinearVelocityFromWorldPoint(loc) ?? default(System.Numerics.Vector2);
		Ship.Crew.RemoveCrew(this, unregisterWithSim: false);
		Soul.Form = null;
		SpaceCrew sc = new SpaceCrew(Soul, loc, rot);
		Soul.Form = sc;
		sim.Crew.AddSpaceCrew(sc, registerWithSim: false);
		sc.Physics.Body.LinearVelocity = velocity;
		return sc;
	}

	/// <summary>
	/// Stuns this crew for the specified amount of time.
	/// </summary>
	/// <param name="cumulative">If true, the new delay will be added to any existing delay. If false, the larger of the existing and new delay will be used.</param>
	public void Stun(Time delay, bool cumulative)
	{
		if ((_updateFlags & UpdateFlags.Stunned) != 0)
		{
			if (!s_stunDelays.TryGetValue(this, out Wrapper<Time> remaining))
			{
				throw new Exception("ShipCrew was stunned but no delay registered.");
			}
			if (cumulative)
			{
				remaining.Value += delay;
			}
			else
			{
				remaining.Value = Mathx.Max((double)delay, (double)remaining.Value);
			}
		}
		else
		{
			s_stunDelays.Add(this, new Wrapper<Time>(delay));
			_updateFlags |= UpdateFlags.Stunned;
		}
	}

	/// <summary>
	/// Will be called by the ShipRenderer when this crew receives a new quads start index.
	/// </summary>
	public void OnNewQuadsStartIndex(int newStartIndex)
	{
		_quadsStartIndex = newStartIndex;
	}

	/// <summary>
	/// Fills the specified collection with any remaining path cells.
	/// </summary>
	public void GetRemainingPath(ICollection<Halfling.Geometry.Vector2> path)
	{
		if (HasPath)
		{
			_path.GetRemainingPath(path);
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Location", Location);
		writer.WriteToPath("Rotation", Rotation);
		writer.ReflectiveWrite(this);
		if ((_updateFlags & UpdateFlags.Stunned) != 0)
		{
			if (!s_stunDelays.TryGetValue(this, out Wrapper<Time> remaining))
			{
				throw new Exception("ShipCrew was stunned but no delay registered.");
			}
			writer.WriteToPath("StunDelay", remaining.Value);
		}
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		if (callingShip == Ship && (_updateFlags & UpdateFlags.UpdateQuads) != 0)
		{
			UpdateQuads((float)(NextUpdateAt - 1.0));
		}
	}

	/// <summary>
	/// Returns the string representation of this crew.
	/// </summary>
	public override string ToString()
	{
		return $"{{ShipCrew {Soul.UniqueID} at {Location}}}";
	}

	/// <summary>
	/// Removes this crew from the game.
	/// </summary>
	void CrewSoul.ICrewForm.Remove()
	{
		Ship.Crew.RemoveCrew(this);
	}

	/// <summary>
	/// Returns the visual location of this crew in the specified ship's frame of reference.
	/// </summary>
	Halfling.Geometry.Vector2 CrewSoul.ICrewForm.GetVisualLocationOnShip(Ship ship)
	{
		if (Ship == ship)
		{
			return VisualLocation;
		}
		return ship.TransformPointFrom(VisualLocation, Ship);
	}

	/// <summary>
	/// Returns the visual rotation of this crew in the specified ship's frame of reference.
	/// </summary>
	Direction CrewSoul.ICrewForm.GetVisualRotationOnShip(Ship ship)
	{
		if (Ship == ship)
		{
			return VisualRotation;
		}
		return ship.TransformRotationFrom(VisualRotation, Ship);
	}

	/// <summary>
	/// Outputs the quad information for this crew.
	/// </summary>
	void CrewSoul.ICrewForm.GetQuad(out CrewQuadCombined quad)
	{
		quad = new CrewQuadCombined(Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex], Ship.Renderer.CrewQuadsStatic[_quadsStartIndex]);
	}

	/// <summary>
	/// Should be called when something external has changed such that this crew needs to refresh its graphics.
	/// </summary>
	void CrewSoul.ICrewForm.OnGraphicsRefreshNeeded()
	{
		SetNeedsUpdateQuads(updateStatic: true, queueGeometryRefresh: true);
	}

	/// <summary>
	/// Will be called when the CrewSoul's destination has changed.
	/// </summary>
	void CrewSoul.ICrewForm.OnDestinationChanged()
	{
		if (HasPath)
		{
			if ((_updateFlags & UpdateFlags.RegisterPath) == 0)
			{
				Ship.Paths.ReleasePath(_path, releaseLists: false);
			}
			_path = null;
		}
	}

	/// <summary>
	/// Called asynchronously to update this crew's destination and path.
	/// </summary>
	void ShipCrewManager.IShipCrewMembers.UpdateDestinationAsync()
	{
		Destination dest = Soul.Destination;
		if (!dest.HasDestination || HasPath)
		{
			return;
		}
		_path = null;
		Ship destShip = dest.Ship;
		if (destShip != null && destShip == Ship)
		{
			Halfling.Geometry.Vector2? specificPoint = dest.SpecificPoint;
			if (specificPoint.HasValue)
			{
				Halfling.Geometry.Vector2 finalPoint = specificPoint.GetValueOrDefault();
				if (Location == finalPoint)
				{
					return;
				}
			}
		}
		if (dest.SpacePoint.HasValue || (dest.Part.ExistsInSim(Sim) && !_IsDestinationContiguous()))
		{
			Airlock airlock = Airlock.GetNearestContiguousWith(Ship, CurrentCell);
			if (airlock != null)
			{
				_path = Ship.Paths.FindPath(CurrentCell, new Destination(airlock.Part, airlock.LocalEnterExitPoint), useTraffic: true);
			}
			else
			{
				_path = null;
			}
		}
		else if (dest.Part.ExistsInSim(Sim))
		{
			_path = Ship.Paths.FindPath(CurrentCell, dest, useTraffic: true);
		}
		if (_path == null)
		{
			Soul.Destination = default;
			_updateFlags |= UpdateFlags.UnassignJob;
		}
		else
		{
			_path.Crew = this;
			_path.MoveNext();
			_updateFlags |= UpdateFlags.RegisterPath;
		}
		bool _IsDestinationContiguous()
		{
			IntVector2? shipCell = dest.ShipCell;
			if (!shipCell.HasValue)
			{
				return CurrentPart.HasPathTo(CurrentCell, dest.Part);
			}
			IntVector2 cell = shipCell.GetValueOrDefault();
			return CurrentPart.HasPathTo(CurrentCell, dest.Part, cell);
		}
	}

	/// <summary>
	/// Called asynchronously to update this crew's movement.
	/// </summary>
	void ShipCrewManager.IShipCrewMembers.UpdateMovementAsync(float dt, ref CrewUpdateData updateData)
	{
		if ((_updateFlags & UpdateFlags.Stunned) != 0)
		{
			if (!s_stunDelays.TryGetValue(this, out Wrapper<Time> remaining))
			{
				throw new Exception("ShipCrew was stunned but no delay registered.");
			}
			remaining.Value -= (Time)dt;
			if (remaining.Value <= Time.Zero)
			{
				_updateFlags &= ~UpdateFlags.Stunned;
				s_stunDelays.Remove(this);
			}
			updateData.NewLocation = Location;
			updateData.NewRotation = Rotation;
			updateData.TravelDirection = TravelDirection.None;
			updateData.AnimationSpeedFactor = 0f;
			return;
		}
		Halfling.Geometry.Vector2 originalLoc = Location;
		Halfling.Geometry.Vector2 newLoc = originalLoc;
		Halfling.Geometry.Vector2 targetLoc = GetNextCrewLocation(newLoc, out var arrived);
		Halfling.Geometry.Vector2 targetDelta = targetLoc - newLoc;
		TravelDirection travelDir = DirectionFromVector(targetDelta);
		bool congested = travelDir != TravelDirection.None && IsCongested(targetDelta, travelDir);
		float crewSpeedFactor = ((travelDir != TravelDirection.None) ? CurrentPart.GetCrewSpeedFactor(congested, travelDir, CurrentCell) : 0f);
		CarriedResource carried = Soul.CarriedResource;
		if (carried.Quantity > 0)
		{
			crewSpeedFactor *= carried.Type.GetResourceRules().CarrySpeed;
		}
		float distCanMove = Rules.BaseSpeed * dt * crewSpeedFactor;
		while (newLoc != targetLoc && !arrived)
		{
			float distToTarget = targetDelta.Length;
			if (distToTarget < distCanMove)
			{
				newLoc = targetLoc;
				distCanMove -= distToTarget;
				targetLoc = GetNextCrewLocation(newLoc, out arrived);
				targetDelta = targetLoc - newLoc;
				continue;
			}
			newLoc += targetDelta.Normalize() * distCanMove;
			break;
		}
		if (arrived)
		{
			_updateFlags |= UpdateFlags.Arrived;
		}
		updateData.NewLocation = newLoc;
		updateData.NewRotation = ((targetDelta != Halfling.Geometry.Vector2.Zero) ? targetDelta.Direction : Rotation);
		updateData.TravelDirection = DirectionFromVector(targetDelta);
		updateData.AnimationSpeedFactor = ((originalLoc != targetLoc) ? Mathx.Min(crewSpeedFactor, 1f) : 0f);
	}

	/// <summary>
	/// Called synchronously after UpdateMovementAsync() to handle any threading-sensitive updates.
	/// </summary>
	void ShipCrewManager.IShipCrewMembers.UpdatePostMovement(ref CrewUpdateData updateData)
	{
		TravelDirection = updateData.TravelDirection;
		SetLocation(updateData.NewLocation, lerpFromPrevious: true, queueGeometryRefresh: false, clearPath: false);
		SetRotation(updateData.NewRotation, lerpFromPrevious: true, queueGeometryRefresh: false);
		DoorLocation? heldDoorLoc = GetHeldDoor(TravelDirection, Location, Rules.DoorOpenDistance, Rules.DoorCloseDistance);
		CurrentOpenedDoor = (heldDoorLoc.HasValue ? Ship.Doors[heldDoorLoc.Value] : null);
		if ((_updateFlags & UpdateFlags.UnassignJob) != 0)
		{
			if (IsOnHomeShip)
			{
				Soul.Job?.UnassignCrew(Soul);
			}
			else
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, Soul, (object? data) =>
				{
					CrewSoul crewSoul = (CrewSoul)data;
					crewSoul.Job?.UnassignCrew(crewSoul);
				});
			}
		}
		if ((_updateFlags & UpdateFlags.Arrived) != 0)
		{
			if ((_updateFlags & UpdateFlags.RegisterPath) != 0)
			{
				_path.Crew = null;
				_updateFlags &= ~UpdateFlags.RegisterPath;
			}
			Part destPart = Soul.Destination.Part;
			if (destPart != null && CurrentPart == destPart)
			{
				Job job = Soul.Job;
				if (job?.Ship != null)
				{
					if (IsOnHomeShip)
					{
						Time dt = 1.0 / (double)Rules.CrewUpdatesPerSecond;
						job.OnCrewArrived(Soul, dt, out var newDest);
						Soul.Destination = newDest;
					}
					else
					{
						Sim.EnqueueDeterministic(Ship.UniqueID, Soul, (object? data) =>
						{
							CrewSoul crewSoul = (CrewSoul)data;
							Time dt2 = 1.0 / (double)crewSoul.Rules.CrewUpdatesPerSecond;
							crewSoul.Job.OnCrewArrived(crewSoul, dt2, out var newDest2);
							crewSoul.Destination = newDest2;
						});
					}
				}
				else
				{
					Soul.Destination = default;
				}
			}
			else
			{
				Airlock a = Airlock.GetOnPart(CurrentPart);
				if (a != null)
				{
					if (!s_airlockTransferDelays.TryGetValue(this, out Wrapper<Time> delayTime) || delayTime.Value < Sim.LogicalTime - Rules.AirlockExitTime)
					{
						s_airlockTransferDelays.AddOrUpdate(this, new Wrapper<Time>(Sim.LogicalTime + Rules.AirlockExitTime));
						CrewDestinationProximityToggle.GetOnPart(CurrentPart)?.OpenForDuration(Rules.AirlockExitOpenTime);
					}
					else if (Sim.LogicalTime >= delayTime.Value)
					{
						s_airlockTransferDelays.Remove(this);
						_ExitAirlock(this, a);
					}
				}
				else
				{
					Soul.Destination = default;
				}
			}
		}
		if ((_updateFlags & UpdateFlags.RegisterPath) != 0 && _path != null)
		{
			Ship.Paths.RegisterPath(_path);
		}
		_updateFlags &= ~(UpdateFlags.UnassignJob | UpdateFlags.RegisterPath | UpdateFlags.Arrived);
		static void _ExitAirlock(ShipCrew sc, Airlock airlock)
		{
			sc.Sim.EnqueueDeterministic(sc.Ship.UniqueID, () =>
			{
				sc.ConvertToSpaceCrew();
				airlock.OnCrewLeave();
			});
		}
	}

	/// <summary>
	/// Called asynchronously to update this crew's quads.
	/// </summary>
	void ShipCrewManager.IShipCrewMembers.UpdateQuadsAsync(double curCrewTime, ref CrewUpdateData updateData)
	{
		UpdateAnimation(updateData.AnimationSpeedFactor);
		if ((_updateFlags & UpdateFlags.UpdateQuads) != 0)
		{
			UpdateQuads((float)curCrewTime);
		}
	}

	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Sim == scene;
	}

	/// <summary>
	/// Returns a TravelDirection from the specified movement vector.
	/// </summary>
	public static TravelDirection DirectionFromVector(Halfling.Geometry.Vector2 v)
	{
		float absX = Mathx.Abs(v.X);
		float absY = Mathx.Abs(v.Y);
		if (absX > absY)
		{
			if (v.X < 0f)
			{
				return TravelDirection.Left;
			}
			if (v.X > 0f)
			{
				return TravelDirection.Right;
			}
			return TravelDirection.None;
		}
		if (v.Y < 0f)
		{
			return TravelDirection.Up;
		}
		if (v.Y > 0f)
		{
			return TravelDirection.Down;
		}
		return TravelDirection.None;
	}

	/// <summary>
	/// Returns a TravelDirection from the specified movement vector.
	/// </summary>
	public static TravelDirection DirectionFromVector(IntVector2 v)
	{
		float absX = Mathx.Abs(v.X);
		float absY = Mathx.Abs(v.Y);
		if (absX > absY)
		{
			if (v.X < 0)
			{
				return TravelDirection.Left;
			}
			if (v.X > 0)
			{
				return TravelDirection.Right;
			}
			return TravelDirection.None;
		}
		if (v.Y < 0)
		{
			return TravelDirection.Up;
		}
		if (v.Y > 0)
		{
			return TravelDirection.Down;
		}
		return TravelDirection.None;
	}

	/// <summary>
	/// Returns whether the two specified TravelDirections can potentially congest each other.
	/// </summary>
	public static bool AreDirectionsCongesting(TravelDirection dir1, TravelDirection dir2)
	{
		switch (dir1)
		{
		case TravelDirection.Left:
		case TravelDirection.Right:
			if (dir2 != TravelDirection.Left)
			{
				return dir2 == TravelDirection.Right;
			}
			return true;
		case TravelDirection.Up:
		case TravelDirection.Down:
			if (dir2 != TravelDirection.Down)
			{
				return dir2 == TravelDirection.Up;
			}
			return true;
		default:
			return false;
		}
	}

	/// <summary>
	/// Sets a flag (and possibly queues a geometry refresh) indicating that our quads need to be updated.
	/// </summary>
	private void SetNeedsUpdateQuads(bool updateStatic, bool queueGeometryRefresh)
	{
		if (updateStatic)
		{
			_updateFlags |= UpdateFlags.UpdateStaticQuads;
		}
		if ((_updateFlags & UpdateFlags.UpdateQuads) == 0)
		{
			_updateFlags |= UpdateFlags.UpdateQuads;
			if (queueGeometryRefresh)
			{
				Ship.Renderer.RegisterGeometryRefresh(this);
			}
		}
	}

	/// <summary>
	/// Returns the next location to which this crew should travel.
	/// </summary>
	private Halfling.Geometry.Vector2 GetNextCrewLocation(Halfling.Geometry.Vector2 curLoc, out bool arrived)
	{
		int num;
		if (!HasPath)
		{
			Destination dest = Soul.Destination;
			Ship destShip = dest.Ship;
			if (destShip != null && destShip == Ship)
			{
				Halfling.Geometry.Vector2? specificPoint = dest.SpecificPoint;
				if (specificPoint.HasValue)
				{
					num = ((curLoc == specificPoint.GetValueOrDefault()) ? 1 : 0);
					goto IL_004d;
				}
			}
			num = 0;
			goto IL_004d;
		}
		if (curLoc == _path.Current)
		{
			arrived = !_path.MoveNext();
			return _path.Current;
		}
		arrived = false;
		return _path.Current;
		IL_004d:
		arrived = (byte)num != 0;
		return curLoc;
	}

	/// <summary>
	/// Returns the location of the door that should be held open by this crew.
	/// </summary>
	private static DoorLocation? GetHeldDoor(TravelDirection travelDir, Halfling.Geometry.Vector2 loc, float openDist, float closeDist)
	{
		switch (travelDir)
		{
		case TravelDirection.Left:
			if (loc.X - Mathx.Floor(loc.X) <= openDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc), DoorOrientation.Vertical);
			}
			if (Mathx.Ceiling(loc.X) - loc.X <= closeDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc) + new IntVector2(1, 0), DoorOrientation.Vertical);
			}
			return null;
		case TravelDirection.Right:
			if (Mathx.Ceiling(loc.X) - loc.X <= openDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc) + new IntVector2(1, 0), DoorOrientation.Vertical);
			}
			if (loc.X - Mathx.Floor(loc.X) <= closeDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc), DoorOrientation.Vertical);
			}
			return null;
		case TravelDirection.Up:
			if (loc.Y - Mathx.Floor(loc.Y) <= openDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc), DoorOrientation.Horizontal);
			}
			if (Mathx.Ceiling(loc.Y) - loc.Y <= closeDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc) + new IntVector2(0, 1), DoorOrientation.Horizontal);
			}
			return null;
		case TravelDirection.Down:
			if (Mathx.Ceiling(loc.Y) - loc.Y <= openDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc) + new IntVector2(0, 1), DoorOrientation.Horizontal);
			}
			if (loc.Y - Mathx.Floor(loc.Y) <= closeDist)
			{
				return new DoorLocation(Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc), DoorOrientation.Horizontal);
			}
			return null;
		default:
			return null;
		}
	}

	/// <summary>
	/// Called when this crew is about to be attached to a ship.
	/// </summary>
	private void OnAttaching(Ship ship)
	{
		CurrentPart = ship.Parts[CurrentCell];
		CarriedResource carried = Soul.CarriedResource;
		if (carried.Quantity > 0)
		{
			ship.Resources.UpdateCarriedResourceTotal(carried.Type, carried.Quantity, Soul.Job);
		}
		_quadsStartIndex = ship.Renderer.AllocCrewQuads(this);
		ship.Renderer.RegisterGeometryRefresh(this);
	}

	/// <summary>
	/// Called when this crew has been attached to a ship.
	/// </summary>
	private void OnAttached()
	{
		SetNeedsUpdateQuads(updateStatic: true, queueGeometryRefresh: false);
	}

	/// <summary>
	/// Called when this crew is about to be detached from a ship.
	/// This method will be called after events are fired.
	/// </summary>
	private void OnDetaching()
	{
		CurrentPart = null;
		CurrentOpenedDoor = null;
		if (HasPath)
		{
			Ship.Paths.ReleasePath(_path, releaseLists: false);
			_path = null;
		}
		CarriedResource carried = Soul.CarriedResource;
		if (carried.Quantity > 0)
		{
			Ship.Resources.UpdateCarriedResourceTotal(carried.Type, -carried.Quantity, Soul.Job);
		}
		Ship.Renderer.ReleaseCrewQuads(_quadsStartIndex);
		Ship.Renderer.UnregisterGeometryRefresh(this);
	}

	/// <summary>
	/// Updates the current animation being displayed according to the current state of this crew.
	/// </summary>
	private void UpdateAnimation(float speedFactor)
	{
		CrewRules.BodyType bodyType = Rules.BodyTypes[Soul.BodyTypeIndex];
		CrewAnimation newAnim;
		float newAnimDuration;
		if (Soul.CarriedResource.Quantity > 0)
		{
			newAnim = CrewAnimation.Carry;
			newAnimDuration = bodyType.CarrySprite.AnimationDuration / speedFactor;
		}
		else if (speedFactor > 0f)
		{
			newAnim = CrewAnimation.Walk;
			newAnimDuration = bodyType.WalkSprite.AnimationDuration / speedFactor;
		}
		else if (Soul.Job is PartCrewJob)
		{
			newAnim = CrewAnimation.Operate;
			speedFactor = 1f;
			newAnimDuration = bodyType.OperateSprite.AnimationDuration;
		}
		else
		{
			newAnim = CrewAnimation.Idle;
			speedFactor = 1f;
			newAnimDuration = bodyType.IdleSprite.AnimationDuration;
		}
		if (newAnim != _curAnim || !_curAnimSpeed.Equals(speedFactor))
		{
			float curTime = Sim?.Clock.Time ?? ((Time)0f);
			float curAnimDuration = _curAnim switch
			{
				CrewAnimation.Walk => bodyType.WalkSprite.AnimationDuration / _curAnimSpeed, 
				CrewAnimation.Carry => bodyType.CarrySprite.AnimationDuration / _curAnimSpeed, 
				CrewAnimation.Operate => bodyType.OperateSprite.AnimationDuration / _curAnimSpeed, 
				CrewAnimation.Idle => bodyType.IdleSprite.AnimationDuration / _curAnimSpeed, 
				_ => throw new NotSupportedException($"Unknown CrewAnimation '{_curAnim}'."), 
			};
			float curAnimFraction = (curTime - _curAnimStartTime) % curAnimDuration / curAnimDuration;
			_curAnimStartTime = curTime - curAnimFraction * newAnimDuration;
			if (float.IsInfinity(_curAnimStartTime) || float.IsNaN(_curAnimStartTime))
			{
				_curAnimStartTime = 0f;
			}
			_curAnim = newAnim;
			_curAnimSpeed = speedFactor;
			SetNeedsUpdateQuads(updateStatic: true, queueGeometryRefresh: false);
		}
	}

	/// <summary>
	/// Updates the crew and resource quads.
	/// </summary>
	private void UpdateQuads(float curCrewTime)
	{
		CarriedResource carried = Soul.CarriedResource;
		if ((_updateFlags & UpdateFlags.UpdateStaticQuads) != 0)
		{
			CrewRules.BodyType bodyType = Rules.BodyTypes[Soul.BodyTypeIndex];
			CrewQuadStatic crewQuad = _curAnim switch
			{
				CrewAnimation.Walk => bodyType.WalkQuadStatic, 
				CrewAnimation.Carry => bodyType.CarryQuadStatic, 
				CrewAnimation.Operate => bodyType.OperateQuadStatic, 
				CrewAnimation.Idle => bodyType.IdleQuadStatic, 
				_ => throw new NotSupportedException($"Unknown CrewAnimation '{_curAnim}'."), 
			};
			Color shirtColor = Soul.ShirtColor;
			crewQuad.V1.ShirtColor = shirtColor;
			crewQuad.V2.ShirtColor = shirtColor;
			crewQuad.V3.ShirtColor = shirtColor;
			crewQuad.V4.ShirtColor = shirtColor;
			Color skinColor = bodyType.SkinColors[Soul.SkinColorSeed % bodyType.SkinColors.Length];
			crewQuad.V1.SkinColor = skinColor;
			crewQuad.V2.SkinColor = skinColor;
			crewQuad.V3.SkinColor = skinColor;
			crewQuad.V4.SkinColor = skinColor;
			Color hairColor = bodyType.HairColors[Soul.HairColorSeed % bodyType.HairColors.Length];
			crewQuad.V1.HairColor = hairColor;
			crewQuad.V2.HairColor = hairColor;
			crewQuad.V3.HairColor = hairColor;
			crewQuad.V4.HairColor = hairColor;
			crewQuad.V1.AnimInterval /= _curAnimSpeed;
			crewQuad.V2.AnimInterval /= _curAnimSpeed;
			crewQuad.V3.AnimInterval /= _curAnimSpeed;
			crewQuad.V4.AnimInterval /= _curAnimSpeed;
			crewQuad.V1.AnimStartTime = _curAnimStartTime;
			crewQuad.V2.AnimStartTime = _curAnimStartTime;
			crewQuad.V3.AnimStartTime = _curAnimStartTime;
			crewQuad.V4.AnimStartTime = _curAnimStartTime;
			Ship.Renderer.CrewQuadsStatic[_quadsStartIndex] = crewQuad;
			int resources = carried.Quantity;
			if (resources > 0)
			{
				ResourceRules resourceRules = carried.Type.GetResourceRules();
				Ship.Renderer.CrewQuadsStatic[_quadsStartIndex + 1] = resourceRules.GetBaseResourceQuad(resources);
			}
			else
			{
				Ship.Renderer.CrewQuadsStatic[_quadsStartIndex + 1] = default;
			}
		}
		Halfling.Geometry.Vector2 loc = OverrideApparentLocation ?? Location;
		Direction rot = OverrideApparentRotation ?? Rotation;
		Halfling.Geometry.Vector2 lerpFromCenterOffset = ((!OverrideApparentLocation.HasValue) ? (_prevLoc - loc) : Halfling.Geometry.Vector2.Zero);
		float lerpFromRotOffset = ((!OverrideApparentRotation.HasValue) ? rot.AngleTo(_prevRot) : ((Angle)0f));
		CrewQuadDynamic cqd = new CrewQuadDynamic(loc, rot, lerpFromCenterOffset, lerpFromRotOffset, curCrewTime, Halfling.Geometry.Vector3.Zero);
		Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex] = cqd;
		if (carried.Quantity > 0)
		{
			Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex + 1] = cqd;
		}
		else
		{
			Ship.Renderer.CrewQuadsDynamic[_quadsStartIndex + 1] = default;
		}
		_updateFlags &= ~(UpdateFlags.UpdateQuads | UpdateFlags.UpdateStaticQuads);
	}

	/// <summary>
	/// Returns whether this crew is currently congested.
	/// </summary>
	private bool IsCongested(Halfling.Geometry.Vector2 nextLocDelta, TravelDirection travelDir)
	{
		float t = (float)Mathx.InverseLerp(NextUpdateAt - 1.0, NextUpdateAt, Ship.Crew.CrewTime);
		Halfling.Geometry.Vector2 loc = Location + nextLocDelta * t;
		IntVector2 cell1 = Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc);
		if (_IsCellCongested(cell1))
		{
			return true;
		}
		IntVector2 cell2 = Cosmoteer.Ships.Ship.GetCellFromShipLoc(loc + nextLocDelta);
		if (cell2 != cell1 && _IsCellCongested(cell2))
		{
			return true;
		}
		return false;
		bool _IsCellCongested(IntVector2 cell3)
		{
			IReadOnlyList<ShipCrew> crew = Ship.Crew.GetCrewAt(cell3);
			int count = crew.Count;
			for (int j = 0; j < count; j++)
			{
				ShipCrew c = crew[j];
				if (c != this && AreDirectionsCongesting(travelDir, c.TravelDirection))
				{
					Halfling.Geometry.Vector2 theirRelPos = c.ImplicitLocation - loc;
					float dot = nextLocDelta.Dot(in theirRelPos);
					if (dot > 0f)
					{
						return true;
					}
				}
			}
			return false;
		}
	}
}
