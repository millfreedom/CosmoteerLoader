using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets multiple weapon direct control bindings.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetWeaponBindings")]
internal class MPSetWeaponBindingsInput : MPInput
{
	/// <summary>
	/// A dictionary mapping weapons to their direct control bindings.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(Weapon?, int?)> Bindings { get; } = new List<(Weapon, int?)>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Bindings.Count == 0;

	/// <summary>
	/// Creates a new MPSetWeaponBindingsInput.
	/// </summary>
	public MPSetWeaponBindingsInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetWeaponBindingsInput that sets the specified weapon to the specified binding.
	/// </summary>
	public MPSetWeaponBindingsInput(Weapon weapon, int? binding)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		Bindings.Add((weapon, binding));
	}

	/// <summary>
	/// Creates a new MPSetWeaponBindingsInput that sets the specified weapons to the specified bindings.
	/// </summary>
	public MPSetWeaponBindingsInput(IDictionary<Weapon, int?> bindings)
	{
		if (bindings == null)
		{
			throw new ArgumentNullException("bindings");
		}
		foreach (KeyValuePair<Weapon, int?> kvp in bindings)
		{
			Bindings.Add((kvp.Key, kvp.Value));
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
		foreach (var (weapon, binding) in Bindings)
		{
			if (weapon != null && (force || (weapon.Ship != null && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed && weapon.Rules.AllowDirectControl && weapon.Ship.Commands.IsCommandableBy(playerIndex))))
			{
				weapon.DirectControlBinding = binding;
			}
		}
	}
}
