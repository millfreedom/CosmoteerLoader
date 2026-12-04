using System.Collections.Generic;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Removes single targets from multiple weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RemoveTargets")]
internal class MPRemoveTargetsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable map of weapons to targets to remove.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(Weapon?, CommandID)> Targets { get; } = new List<(Weapon, CommandID)>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Targets.Count == 0;

	/// <summary>
	/// Creates a new MPRemoveTargetsInput.
	/// </summary>
	public MPRemoveTargetsInput()
	{
	}

	/// <summary>
	/// Creates a new MPRemoveTargetsInput.
	/// </summary>
	/// <param name="weapon">The weapon from which the target will be removed.</param>
	/// <param name="target">The single target to remove.</param>
	public MPRemoveTargetsInput(Weapon weapon, CommandID target)
	{
		Targets.Add((weapon, target));
	}

	/// <summary>
	/// Creates a new MPRemoveTargetsInput.
	/// </summary>
	/// <param name="targets">The targets to remove.</param>
	public MPRemoveTargetsInput(IDictionary<Weapon, CommandID> targets)
	{
		foreach (KeyValuePair<Weapon, CommandID> kvp in targets)
		{
			Targets.Add((kvp.Key, kvp.Value));
		}
	}

	/// <summary>
	/// Creates a new MPRemoveTargetsInput.
	/// </summary>
	/// <param name="weapon">The weapon from which the target will be removed.</param>
	/// <param name="target">The single target to remove.</param>
	public MPRemoveTargetsInput(Weapon weapon, WeaponTarget target)
	{
		Targets.Add((weapon, target.UniqueID));
	}

	/// <summary>
	/// Creates a new MPRemoveTargetsInput.
	/// </summary>
	/// <param name="targets">The targets to remove.</param>
	public MPRemoveTargetsInput(IDictionary<Weapon, WeaponTarget> targets)
	{
		foreach (KeyValuePair<Weapon, WeaponTarget> kvp in targets)
		{
			Targets.Add((kvp.Key, kvp.Value.UniqueID));
		}
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		foreach (var (weapon, id) in Targets)
		{
			if (weapon?.Ship != null && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed)
			{
				WeaponTarget target = weapon.ExplicitTargets[id];
				if (target != null)
				{
					weapon.ExplicitTargets.SetDisplayed(target, displayed: false);
				}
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
		foreach (var (weapon, id) in Targets)
		{
			if (weapon != null && (force || (weapon.Ship != null && weapon.Ship.Commands.CanExecuteCommandsFrom(playerIndex) && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed)))
			{
				WeaponTarget target = weapon.ExplicitTargets[id];
				if (target != null)
				{
					weapon.ExplicitTargets.RemoveTarget(target);
				}
			}
		}
	}
}
