using System;
using Cosmoteer.Crew;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the hair color of a single crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewHairColor")]
internal class MPSetCrewHairColorInput : MPInput
{
	/// <summary>
	/// Gets the crew whose hair color is being modified.
	/// </summary>
	[Serialize]
	public CrewSoul Crew { get; private set; }

	/// <summary>
	/// The index of the hair color to use.
	/// </summary>
	[Serialize]
	public uint HairColorIndex { get; private set; }

	/// <summary>
	/// Creates a new MPSetCrewBodyTypeInput that sets the hair color for the specified crew.
	/// </summary>
	public MPSetCrewHairColorInput(CrewSoul crew, uint hairColorIndex)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Crew = crew;
		HairColorIndex = hairColorIndex;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Crew.HairColorIndex = HairColorIndex;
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
			Crew.HairColorIndex = HairColorIndex;
		}
	}
}
