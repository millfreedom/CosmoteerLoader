using System;
using Cosmoteer.Crew;
using Halfling;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the name of a single crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewName")]
internal class MPSetCrewNameInput : MPInput
{
	/// <summary>
	/// Gets the crew whose name is being modified.
	/// </summary>
	[Serialize]
	public CrewSoul Crew { get; private set; }

	/// <summary>
	/// The new name for the crew.
	/// </summary>
	[Serialize]
	public string Name { get; private set; }

	/// <summary>
	/// Creates a new MPSetCrewNameInput that sets the name of the specified crew.
	/// </summary>
	public MPSetCrewNameInput(CrewSoul crew, string name)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Crew = crew;
		Name = name;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Crew.Name = Name.Substring(0, Mathx.Min(Name.Length, 30));
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Crew?.HomeShip != null && Crew.HomeShip.ExistsInSim(game.Sim) && Crew.HomeShip.Commands.IsCommandableBy(playerIndex))
		{
			Crew.Name = Name.Substring(0, Mathx.Min(Name.Length, 30));
		}
	}
}
