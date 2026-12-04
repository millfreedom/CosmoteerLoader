using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Clears the targets for multiple weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ClearTargets")]
internal class MPClearTargetsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of weapons whose targets will be cleared.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Weapon?> Weapons { get; } = new List<Weapon>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Weapons.Count == 0;

	/// <summary>
	/// Creates a new MPClearTargetsInput.
	/// </summary>
	public MPClearTargetsInput()
	{
	}

	/// <summary>
	/// Creates a new MPClearTargetsInput that clears the targets of the specified weapon.
	/// </summary>
	public MPClearTargetsInput(Weapon weapon)
	{
		Weapons.Add(weapon);
	}

	/// <summary>
	/// Creates a new MPClearTargetsInput that clears the targets of the specified weapons.
	/// </summary>
	public MPClearTargetsInput(IEnumerable<Weapon> weapons)
	{
		Weapons.AddRange(weapons);
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Weapons.Count == 0)
		{
			throw new Exception("Expected at least one weapon.");
		}
		for (int i = 0; i < Weapons.Count; i++)
		{
			Weapon weapon = Weapons[i];
			if (weapon?.Ship != null && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed)
			{
				weapon.ExplicitTargets.SetAllDisplayed(displayed: false);
			}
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
		if (Weapons.Count == 0)
		{
			throw new Exception("Expected at least one weapon.");
		}
		for (int i = 0; i < Weapons.Count; i++)
		{
			Weapon weapon = Weapons[i];
			if (weapon != null && (force || (weapon.Ship != null && weapon.Ship.Commands.CanExecuteCommandsFrom(playerIndex) && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed)))
			{
				weapon.ExplicitTargets.ClearConfirmed();
			}
		}
	}
}
