using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command to spool up the FTL drives and initiate a jump to a local system jump point.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlLocalJump")]
internal class FtlLocalJumpCommand : Command, ICrewWaitableCommand
{
	private static readonly ConditionalWeakTable<SimRoot, List<Ship>> s_jumpingShips = new ConditionalWeakTable<SimRoot, List<Ship>>();

	private IDisposable? _preloadDisposer;

	/// <summary>
	/// Gets the rules for this FtlLocalJumpCommand.
	/// </summary>
	public override FtlLocalJumpCommandRules Rules => GameApp.Rules.Commands.FtlLocalJump;

	/// <summary>
	/// Gets the ID of ship or stasis spawner to which the owning ship will jump.
	/// </summary>
	[Serialize]
	public ObjectID DestinationID { get; private init; }

	/// <summary>
	/// Gets or sets whether this command should wait for all off-ship crew to return before flying to the destination.
	/// </summary>
	[Serialize(Optional = true)]
	public bool WaitForCrew { get; set; }

	/// <summary>
	/// Returns whether a jump is currently in-progress.
	/// </summary>
	public bool IsDoingJump { get; private set; }

	/// <summary>
	/// Gets the distance from this command to its destination.
	/// </summary>
	public float DistToFinalDest => MetaShip.GetInSim(Sim, DestinationID)?.DetWorldCenter.DistanceTo(Ship.DetWorldCenter) ?? 0f;

	/// <summary>
	/// Creates a new FtlLocalJumpCommand for the specified ship.
	/// </summary>
	public FtlLocalJumpCommand(Ship ship, CommandID id, ObjectID destinationID, bool waitForCrew = false)
		: base(ship, id, isTentative: false)
	{
		DestinationID = destinationID;
		WaitForCrew = waitForCrew;
	}

	/// <summary>
	/// Reads an FtlLocalJumpCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public FtlLocalJumpCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (!base.IsValid())
		{
			return false;
		}
		Vector2? jumpDestination = GetJumpDestination(!IsConfirmed);
		if (jumpDestination.HasValue)
		{
			Vector2 dest = jumpDestination.GetValueOrDefault();
			if (Ship.Ftl.HasFtlDrives && !Ship.Nebulas.ProhibitFtlJumpOut && Ship.DetWorldBoundingCircle.DistanceTo(in dest) >= Ship.Rules.LocalJumpMinDistance)
			{
				float dist;
				if (!IsDoingJump)
				{
					return Ship.Ftl.GetFtlLocalJumpFuelCost(dest, out dist) <= Ship.Ftl.GetTotalFuel();
				}
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the origin to use when drawing the path to the next command in the queue.
	/// </summary>
	public override Vector2 GetNextCommandOrigin(Vector2 prevCommandOrigin)
	{
		return Ship.DetWorldCenter;
	}

	/// <summary>
	/// Returns the current destination of this command.
	/// </summary>
	public override (Vector2 Location, Direction? Rotation) GetDestination()
	{
		Vector2 loc = Ship.DetWorldCenter;
		Vector2? jumpDestination = GetJumpDestination();
		Direction rot = ((!jumpDestination.HasValue) ? Ship.DetRotation : (loc.DirectionTo(jumpDestination.GetValueOrDefault()) - (Angle)Ship.FlightDirection));
		return (Location: loc, Rotation: rot);
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
		Vector2 loc = Ship.WorldCenter;
		Vector2? jumpDestination = GetJumpDestination();
		Direction rot = ((!jumpDestination.HasValue) ? Ship.WorldRotation : (loc.DirectionTo(jumpDestination.GetValueOrDefault()) - (Angle)Ship.FlightDirection));
		dests.Add((loc, rot, PlayerTimeGiven, Rules.CommandColor));
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public override bool TryGetIconInfo(out ISprite icon, out float value, out IconValueMode mode)
	{
		icon = Rules.FtlReadinessIcon;
		value = (IsDoingJump ? 1f : Ship.Ftl.FtlReadinessProgress);
		mode = IconValueMode.Percentage;
		return true;
	}

	/// <summary>
	/// Called when the ship's thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		Vector2? jumpDestination = GetJumpDestination();
		if (jumpDestination.HasValue)
		{
			Vector2 dest = jumpDestination.GetValueOrDefault();
			Direction? direction;
			Vector2 curSRV;
			if (Sim == null || !Sim.Mode.ShouldFtlJumpRotate(Ship))
			{
				direction = null;
			}
			else
			{
				curSRV = Ship.DetWorldCenter;
				direction = curSRV.DirectionTo(in dest) - (Angle)Ship.FlightDirection;
			}
			Direction? rot = direction;
			float desiredRotSRA = GetDesiredRotationalSRA(interval, rot, out var _);
			Vector3 desiredSRA = new Vector3(GetDesiredLinearSRA(interval, Vector2.Zero, Angle.Zero, adjustPosition: false, out curSRV), desiredRotSRA);
			Ship.Thrusters.CalculateDesiredSRA(desiredSRA, interval, Rules.ThrusterSRFFactors);
			Ship.Thrusters.CommitActivationLevels(interval);
		}
	}

	/// <summary>
	/// Returns the location of this command's FTL jump destination, if it has a valid destination.
	/// </summary>
	public Vector2? GetJumpDestination(bool checkIsUsable = false)
	{
		if (Sim != null)
		{
			if (Sim[DestinationID] is Ship ship && (!checkIsUsable || ship.IsUsableFtlPointFor(Ship.Metadata.PlayerIndex)) && ship != Ship)
			{
				return ship.DetWorldCenter;
			}
			StasisSpawner ss = Sim.Stasis[DestinationID];
			if (ss != null)
			{
				if (checkIsUsable)
				{
					StasisLandmark? landmark = StasisLandmark.GetLandmark(ss);
					if (landmark == null || !landmark.IsUsableFtlPointFor(Ship.Metadata.PlayerIndex))
					{
						goto IL_00a2;
					}
				}
				return ss.Location;
			}
		}
		goto IL_00a2;
		IL_00a2:
		return null;
	}

	/// <summary>
	/// Returns the ships that are currently doing a local FTL jump within the specified SimRoot.
	/// </summary>
	public static IReadOnlyList<Ship> GetJumpingShips(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		return s_jumpingShips.GetOrCreateValue(sim);
	}

	/// <summary>
	/// Returns whether the specified ObjectID belongs to a jumping ship.
	/// </summary>
	public static bool IsShipJumping(SimRoot sim, ObjectID id)
	{
		foreach (Ship ship in GetJumpingShips(sim))
		{
			if (ship.UniqueID == id)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		if (Ship.IsHumanPlayerShip)
		{
			Vector2? jumpDestination = GetJumpDestination();
			if (jumpDestination.HasValue)
			{
				Vector2 dest = jumpDestination.GetValueOrDefault();
				_preloadDisposer = Sim.Stasis.StartPreloadingNear(dest);
			}
		}
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected override void DequeuedConfirmed()
	{
		_preloadDisposer?.Dispose();
		_preloadDisposer = null;
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	protected override void UpdateImpl(ref Command replacementCommand)
	{
		if (Ship.IsHumanPlayerShip)
		{
			Vector2? jumpDestination = GetJumpDestination();
			if (jumpDestination.HasValue)
			{
				Vector2 dest = jumpDestination.GetValueOrDefault();
				if (_preloadDisposer == null)
				{
					_preloadDisposer = Sim.Stasis.StartPreloadingNear(dest);
				}
			}
		}
		if (IsDoingJump || !Ship.Ftl.IsReadyToJump || !IsValid())
		{
			return;
		}
		if (WaitForCrew)
		{
			if (Ship.Crew.OffShipAssigned.Count > 0)
			{
				return;
			}
			WaitForCrew = false;
		}
		DoJump();
	}

	/// <summary>
	/// Performs the actual FTL jump.
	/// </summary>
	private async void DoJump()
	{
		IsDoingJump = true;
		SimRoot sim = Sim;
		Direction dir;
		bool wasSelected;
		using (Game?.BlockGameSaving())
		{
			await sim.UntilLogicalTimeElapsed(Rules.PreJumpDelay);
			IsDoingJump = false;
			if (!Ship.ExistsInSim(sim) || !IsValid())
			{
				return;
			}
			Vector2? jumpDestination = GetJumpDestination();
			if (!jumpDestination.HasValue)
			{
				return;
			}
			Vector2 dest = jumpDestination.GetValueOrDefault();
			IsDoingJump = true;
			Ship.OnBeforeFtlJump();
			if (Ship.IsLocalPlayerShip)
			{
				ShipsCard.SummonCrew(Ship, playSound: false);
			}
			int cost = Ship.Ftl.GetFtlLocalJumpFuelCost(dest, out var _);
			Ship.Ftl.SubtractFuel(cost);
			Vector2 jumpFrom = Ship.DetWorldCenter;
			Direction rot = Ship.DetRotation;
			dir = jumpFrom.DirectionTo(in dest);
			wasSelected = Ship.IsSelected;
			Ship.Renderer.AnimateFtlJumpOut(dir);
			await sim.UntilLogicalTimeElapsed(Rules.ShipRemoveDelay);
			if (!Ship.ExistsInSim(sim))
			{
				return;
			}
			using (Ship.IsHumanPlayerShip ? sim.Stasis.ForceSpawnsNear(dest) : null)
			{
				sim.Ships.Remove(Ship, dispose: false, handleLostShip: false, doingLocalJump: true);
				List<Ship> jumpingShips = s_jumpingShips.GetOrCreateValue(sim);
				jumpingShips.Add(Ship);
				Circle destCircle = sim.Ships[DestinationID]?.DetWorldBoundingCircle ?? new Circle(in dest, 0f);
				if (wasSelected)
				{
					Vector2 focusPoint = GetJumpInLoc(destCircle, jumpFrom, sim, App.Rand);
					sim.Camera.ViewController.FocusOn(new FixedPointFocusTarget(focusPoint), append: false, playSound: false, cancelOnArrival: true, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
				}
				await sim.UntilLogicalTimeElapsed(Rules.ShipTransitDelay);
				Ship.WorldRotation = rot;
				Ship.WorldCenter = GetJumpInLoc(destCircle, jumpFrom, sim, sim.Rand);
				jumpingShips.Remove(Ship);
			}
			sim.Ships.Add(Ship, giveDefaultCommand: true, reseedShipRand: false, didLocalJump: true);
		}
		await Ship.Renderer.AnimateFtlJumpIn(dir);
		if (Ship.ExistsInSim(sim) && wasSelected)
		{
			sim.PlayerInput.SelectShip(Ship);
		}
	}

	/// <summary>
	/// Returns the location to which the ship should jump in.
	/// </summary>
	private Vector2 GetJumpInLoc(Circle destCircle, Vector2 jumpFrom, SimRoot sim, Rand rand)
	{
		destCircle.Radius += Rules.DestinationDistance;
		Vector2 desiredLoc = destCircle.ClampPoint(in jumpFrom);
		return ShipSpawner.GetSpawnLocation(sim, desiredLoc, Ship.WorldBoundingRadius, rand);
	}

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	protected override void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
		base.DrawUnderlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending);
		Vector2? jumpDestination = GetJumpDestination();
		if (jumpDestination.HasValue)
		{
			Vector2 dest = jumpDestination.GetValueOrDefault();
			Color color = Color.Lerp(in Color.White, in Rules.CourseLinePulseColorFactor, Mathx.Wave(App.Clock.Time, Rules.CourseLinePulseInterval));
			Rules.CourseLine.Draw(Ship.WorldCenter, dest, color, Sim.Camera.UniformScale, (float)(-App.Clock.Time) * Rules.CourseLineUOffsetSpeed * cameraScale);
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new FtlLocalJumpCommand(Ship, newID, DestinationID, WaitForCrew);
	}

	/// <summary>
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected override float GetPredictedArrivalTime(Command whoIsAsking)
	{
		return 0f;
	}
}
