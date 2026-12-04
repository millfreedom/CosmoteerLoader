using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Enqueues multiple weapon targets for existing weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EnqueueTargets")]
internal class MPEnqueueTargetsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable map of weapons to targets that will be enqueued for those weapons.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(Weapon?, WeaponTarget)> Targets { get; } = new List<(Weapon, WeaponTarget)>();

	/// <summary>
	/// Gets or sets whether all existing targets will be removed before enqueuing new targets.
	/// </summary>
	[Serialize]
	public bool Append { get; private set; }

	/// <summary>
	/// Gets or sets whether a sound effect will be played on the local computer when this input is enqueued.
	/// </summary>
	public bool PlayLocalSound { get; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Targets.Count == 0;

	/// <summary>
	/// Private constructor to allow default initialization of properties during serialization.
	/// </summary>
	private MPEnqueueTargetsInput()
	{
	}

	/// <summary>
	/// Creates a new MPEnqueueTargetsInput that enqueues a list of targets on their respective ships.
	/// </summary>
	/// <param name="append">If true, all existing targets will be removed before enqueuing the new targets.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued.</param>
	public MPEnqueueTargetsInput(bool append, bool playLocalSound)
	{
		Append = append;
		PlayLocalSound = playLocalSound;
	}

	/// <summary>
	/// Creates a new MPEnqueueTargetsInput that enqueues a list of targets on their respective ships.
	/// </summary>
	/// <param name="weapon">The weapon that will be given the target.</param>
	/// <param name="target">The single target to enqueue.</param>
	/// <param name="append">If true, all existing targets will be removed before enqueuing the new targets.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued.</param>
	public MPEnqueueTargetsInput(Weapon weapon, WeaponTarget target, bool append, bool playLocalSound)
		: this(append, playLocalSound)
	{
		Targets.Add((weapon, target));
	}

	/// <summary>
	/// Creates a new MPEnqueueTargetsInput that enqueues a list of targets on their respective ships.
	/// </summary>
	/// <param name="targets">The targets to enqueue.</param>
	/// <param name="append">If true, all existing targets will be removed before enqueuing the new targets.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued.</param>
	public MPEnqueueTargetsInput(IDictionary<Weapon, WeaponTarget> targets, bool append, bool playLocalSound)
		: this(append, playLocalSound)
	{
		foreach (KeyValuePair<Weapon, WeaponTarget> kvp in targets)
		{
			Targets.Add((kvp.Key, kvp.Value));
		}
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		foreach (var (weapon, target) in Targets)
		{
			if (weapon?.Ship != null && weapon.Ship.ExistsInSim(game.Sim) && !weapon.Part.IsDestroyed)
			{
				target.PlayerTimeGiven = App.Clock.Time;
				weapon.ExplicitTargets.EnqueueTarget(target, Append, confirmed: false);
			}
		}
		if (PlayLocalSound)
		{
			App.Audio.Play(GameApp.Rules.Commands.WeaponTarget.IssueSound, AudioGroups.Interface);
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
		foreach (var (weapon, target) in Targets)
		{
			if (weapon == null || (!force && (weapon.Ship == null || !weapon.Ship.Commands.CanExecuteCommandsFrom(playerIndex) || !weapon.Ship.ExistsInSim(game.Sim) || weapon.Part.IsDestroyed)))
			{
				continue;
			}
			if (!Append)
			{
				weapon.ExplicitTargets.ClearConfirmed();
			}
			WeaponTarget localMatching = weapon.ExplicitTargets[target.UniqueID];
			if (localMatching != null)
			{
				if (force || (localMatching.IsValid(weapon, requireSight: true) && target.IsValid(weapon, requireSight: true)))
				{
					weapon.ExplicitTargets.SetConfirmed(localMatching, confirmed: true);
				}
				else
				{
					weapon.ExplicitTargets.RemoveTarget(localMatching);
				}
			}
			else if (force || target.IsValid(weapon, requireSight: true))
			{
				weapon.ExplicitTargets.EnqueueTarget(target, append: true, confirmed: true);
			}
		}
	}
}
