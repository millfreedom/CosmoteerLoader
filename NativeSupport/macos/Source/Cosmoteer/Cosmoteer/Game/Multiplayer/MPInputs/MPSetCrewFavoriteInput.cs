using System;
using Cosmoteer.Crew;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the favorite status of a single crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewFavorite")]
internal class MPSetCrewFavoriteInput : MPInput
{
	/// <summary>
	/// Gets the crew whose favorite status is being modified.
	/// </summary>
	[Serialize]
	public CrewSoul Crew { get; private set; }

	/// <summary>
	/// Whether the crew is a "favorite" of the player or not.
	/// </summary>
	[Serialize]
	public bool IsFavorite { get; private set; }

	/// <summary>
	/// Creates a new MPSetCrewFavoriteInput that sets the favorite status for the specified crew.
	/// </summary>
	public MPSetCrewFavoriteInput(CrewSoul crew, bool isFavorite)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Crew = crew;
		IsFavorite = isFavorite;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Crew.IsFavorite = IsFavorite;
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
			Crew.IsFavorite = IsFavorite;
		}
	}
}
