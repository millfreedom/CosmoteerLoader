using System;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the conditions under which a ship will help other ships with construction.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetConstructionAssistance")]
internal class MPSetConstructionAssistanceInput : MPInput
{
	/// <summary>
	/// Gets the ship whose value will be changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the conditions under which a ship will help other ships with construction.
	/// </summary>
	[Serialize]
	public ConstructionAssistMode Mode { get; private set; }

	/// <summary>
	/// Creates a new MPSetConstructionAssistanceInput.
	/// </summary>
	public MPSetConstructionAssistanceInput(Ship ship, ConstructionAssistMode mode)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		Mode = mode;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Ship.ExistsInSim(game.Sim))
		{
			MPValue<ConstructionAssistMode> mode = Ship.Metadata.ConstructionAssistance;
			mode.Displayed = Mode;
			Ship.Metadata.ConstructionAssistance = mode;
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && (force || (Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) && Ship.ExistsInSim(game.Sim))))
		{
			Ship.Metadata.ConstructionAssistance = new MPValue<ConstructionAssistMode>(Mode);
		}
	}
}
