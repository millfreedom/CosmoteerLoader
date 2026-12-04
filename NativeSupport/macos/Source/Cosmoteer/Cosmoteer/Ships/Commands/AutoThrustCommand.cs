using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Thrusters;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command to auto-fire certain thrusters on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AutoThrust")]
internal class AutoThrustCommand : Command
{
	private readonly HashSet<Part> _thrusters;

	/// <summary>
	/// Gets the rules for this Command.
	/// </summary>
	public override BaseCommandRules Rules => GameApp.Rules.Commands.Move;

	/// <summary>
	/// Gets the collection of thrusters that will be auto-fired.
	/// This collection may contain thrusters that have been destroyed or separated onto a different ship.
	/// </summary>
	public IReadOnlyCollection<Part> Thrusters => _thrusters;

	/// <summary>
	/// Creates a new AutoThrustCommand where the specified thrusters will automatically thrust at full force.
	/// </summary>
	public AutoThrustCommand(Ship ship, CommandID id, IEnumerable<Part> thrusters, bool isTentative)
		: base(ship, id, isTentative)
	{
		_thrusters = new HashSet<Part>(thrusters);
	}

	/// <summary>
	/// Reads a new AutoThrustCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected AutoThrustCommand(GenericSerialReader reader)
		: base(reader)
	{
		_thrusters = new HashSet<Part>();
		List<Part> thrusters = reader.ReadFromPath<List<Part>>("Thrusters");
		foreach (Part part in thrusters)
		{
			if (part != null && part.Ship == Ship)
			{
				_thrusters.Add(part);
			}
		}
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
	/// Returns the current intended rotation of the commanded ship.
	/// </summary>
	public override Direction? GetCurrentIntendedRotation()
	{
		return Ship.DetRotation;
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
		CullInvalidThrusters();
		foreach (Thruster t in Ship.Thrusters)
		{
			if (t.Rules.AllowAutoFire && _thrusters.Contains(t.Part) && t.IsSoftOperational)
			{
				t.UncomittedActivationLevel = t.MaxActivation;
			}
			else
			{
				t.UncomittedActivationLevel = 0f;
			}
		}
		Ship.Thrusters.CommitActivationLevels(interval);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// ReflectiveWrite will be called on this Command.
	/// </summary>
	protected override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		CullInvalidThrusters();
		writer.WriteToPath("Thrusters", _thrusters);
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		Ship.StructureContiguity.ShipSplit += OnShipSplit;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected override void DequeuedConfirmed()
	{
		Ship.StructureContiguity.ShipSplit -= OnShipSplit;
	}

	/// <summary>
	/// Removes any thrusters that are no longer valid.
	/// </summary>
	private void CullInvalidThrusters()
	{
		_thrusters.RemoveWhere((Part t) => t.Ship != Ship);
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
		return new AutoThrustCommand(Ship, newID, _thrusters, isTentative: false);
	}

	/// <summary>
	/// Called when the ship has split in two.
	/// </summary>
	private void OnShipSplit(Ship oldShip, Ship newShip)
	{
		AutoThrustCommand cmd = new AutoThrustCommand(newShip, newShip.Commands.AllocGlobalCommandID(), Thrusters, isTentative: false);
		newShip.Commands.EnqueueCommand(cmd, append: false, confirmed: true);
	}
}
