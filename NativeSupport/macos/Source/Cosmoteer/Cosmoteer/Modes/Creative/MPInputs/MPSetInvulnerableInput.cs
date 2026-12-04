using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Sets the invulnerability status of specified ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetInvulnerable")]
internal class MPSetInvulnerableInput : MPInput
{
	/// <summary>
	/// Gets a modifiable collection of the ships whose invulnerability should be set.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Ship?> Ships { get; } = new List<Ship>();

	/// <summary>
	/// Gets whether the ships should be made invulnerable or vulnerable.
	/// </summary>
	[Serialize]
	public bool Invulnerable { get; private set; }

	/// <summary>
	/// Creates a new MPSetInvulnerableInput.
	/// </summary>
	public MPSetInvulnerableInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetInvulnerableInput.
	/// </summary>
	public MPSetInvulnerableInput(IEnumerable<Ship> ships, bool invulnerable)
	{
		Ships.AddRange(ships);
		Invulnerable = invulnerable;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		foreach (Ship ship in Ships)
		{
			if (ship != null)
			{
				ship.SelfInvulnerable = Invulnerable;
			}
		}
	}
}
