using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command that causes the ship to hold its position.
/// </summary>
internal class NullCommand : Command
{
	/// <summary>
	/// Gets the rules for this Command.
	/// </summary>
	public override BaseCommandRules Rules => GameApp.Rules.Commands.Move;

	/// <summary>
	/// Private constructor to enforce singleton pattern.
	/// </summary>
	public NullCommand(Ship ship)
		: base(ship, default, isTentative: false)
	{
	}

	/// <summary>
	/// Returns whether this command has been sufficiently satisfied so that the next command in the queue may be executed.
	/// </summary>
	public override bool IsSatisfied()
	{
		throw new NotSupportedException();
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
		dests.Add((Ship.WorldCenter, Ship.Rotation, PlayerTimeGiven, Settings.GetCurrentPlayerColor()));
	}

	/// <summary>
	/// Called when the ship's thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		Ship.Thrusters.CalculateDesiredSRV(Vector3.Zero, interval, Rules.ThrusterSRFStrafeFactors);
		Ship.Thrusters.CommitActivationLevels(interval);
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
		throw new NotSupportedException();
	}
}
