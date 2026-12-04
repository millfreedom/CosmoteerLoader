using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Removes a set of objects from the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeleteObjects")]
internal class MPDeleteObjectsInput : MPInput
{
	/// <summary>
	/// A modifiable collection of the objects to delete from the game simulation.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<SimObject> Objects { get; } = new List<SimObject>();

	/// <summary>
	/// Creates a new MPDeleteObjectsInput.
	/// </summary>
	public MPDeleteObjectsInput()
	{
	}

	/// <summary>
	/// Creates a new MPDeleteObjectsInput.
	/// </summary>
	public MPDeleteObjectsInput(IEnumerable<SimObject> objects)
	{
		Objects.AddRange(objects);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		SimModeManager mode = game.Sim.Mode;
		foreach (SimObject obj in Objects)
		{
			if (obj is IDeletableSimObject dso && obj.Sim == game.Sim && (!(dso is Ship ship) || mode.AllowCullShip(ship)))
			{
				dso.DeleteSelf();
			}
		}
	}
}
