using System;
using Cosmoteer.Crew;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the appearance seed of a single crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewAppearanceSeed")]
internal class MPSetCrewAppearanceSeedInput : MPInput
{
	/// <summary>
	/// The crew whose appearance is being modified.
	/// </summary>
	[Serialize]
	public CrewSoul Crew { get; private set; }

	/// <summary>
	/// The crew's new appearance seed.
	/// </summary>
	[Serialize]
	public uint AppearanceSeed { get; private set; }

	/// <summary>
	/// Creates a new MPSetCrewAppearanceSeedInput that sets the skin color for the specified crew.
	/// </summary>
	public MPSetCrewAppearanceSeedInput(CrewSoul crew, uint appearanceSeed)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Crew = crew;
		AppearanceSeed = appearanceSeed;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Crew.AppearanceSeed = AppearanceSeed;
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
			Crew.AppearanceSeed = AppearanceSeed;
		}
	}
}
