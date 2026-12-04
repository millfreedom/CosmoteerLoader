using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets whether a ship should "strip salvage" all parts on other ships/asteroids regardless of whether they provide desired resources.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetStripSalvage")]
internal class MPSetStripSalvageInput : MPInput
{
	/// <summary>
	/// Gets the ship whose strip salvage setting is being changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets or sets the new strip salvage setting.
	/// </summary>
	[Serialize]
	public bool StripSalvage { get; private set; }

	/// <summary>
	/// Required for deserialization.
	/// </summary>
	protected MPSetStripSalvageInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetStripSalvageInput.
	/// </summary>
	public MPSetStripSalvageInput(Ship ship, bool stripSalvage)
	{
		Ship = ship;
		StripSalvage = stripSalvage;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Execute(game, game.LocalPlayerIndex, game.NetManager.LocalPlayerID);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && (Ship.Commands.IsCommandableBy(playerIndex) | force))
		{
			Ship.Metadata.StripSalvage = StripSalvage;
		}
	}
}
