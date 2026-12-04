using System;
using Cosmoteer.Crew;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the skin color of a single crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewSkinColor")]
internal class MPSetCrewSkinColorInput : MPInput
{
	/// <summary>
	/// Gets the crew whose skin color is being modified.
	/// </summary>
	[Serialize]
	public CrewSoul Crew { get; private set; }

	/// <summary>
	/// The index of the skin color to use.
	/// </summary>
	[Serialize]
	public uint SkinColorIndex { get; private set; }

	/// <summary>
	/// Creates a new MPSetCrewSkinColorInput that sets the skin color for the specified crew.
	/// </summary>
	public MPSetCrewSkinColorInput(CrewSoul crew, uint skinColorIndex)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Crew = crew;
		SkinColorIndex = skinColorIndex;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Crew.SkinColorIndex = SkinColorIndex;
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
			Crew.SkinColorIndex = SkinColorIndex;
		}
	}
}
