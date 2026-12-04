using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores information about a specified part target given to a weapon.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class WeaponTarget : TargetManager.IWeaponTarget
{
	/// <summary>
	/// Gets the object that is being targeted.
	/// </summary>
	[Serialize]
	public ITarget? Target { get; private set; }

	/// <summary>
	/// Gets whether this target is allowed to remaining even if it becomes friendly.
	/// </summary>
	[Serialize]
	public bool AllowFriendly { get; private set; }

	/// <summary>
	/// Gets or sets an identifier that uniquely identifies this WeaponTarget within the game.
	/// </summary>
	[Serialize]
	public CommandID UniqueID { get; private set; }

	/// <summary>
	/// Gets or sets the time at which this target was given by the player.
	/// </summary>
	public Time PlayerTimeGiven { get; set; } = -10000f;

	/// <summary>
	/// Gets whether this target is "confirmed" and thus will have an effect on the simulation.
	/// </summary>
	public bool IsConfirmed { get; private set; }

	/// <summary>
	/// Gets or sets whether this target is "confirmed" and thus will have an effect on the simulation.
	/// </summary>
	bool TargetManager.IWeaponTarget.IsConfirmed
	{
		get
		{
			return IsConfirmed;
		}
		set
		{
			IsConfirmed = value;
		}
	}

	/// <summary>
	/// Gets whether this target should be displayed to the player and be adjustable.
	/// </summary>
	public bool IsDisplayed { get; private set; }

	/// <summary>
	/// Gets or sets whether this target should be displayed to the player and be adjustable.
	/// </summary>
	bool TargetManager.IWeaponTarget.IsDisplayed
	{
		get
		{
			return IsDisplayed;
		}
		set
		{
			IsDisplayed = value;
		}
	}

	/// <summary>
	/// Creates a new WeaponTarget.
	/// </summary>
	/// <param name="target">The part that is being targeted.</param>
	/// <param name="uniqueID">An identifier that uniquely identifies this WeaponTarget within the game.</param>
	/// <param name="allowFriendly">Whether this target is allowed to be a friendly target, or null to automatically determine.</param>
	public WeaponTarget(Weapon weapon, ITarget target, CommandID uniqueID, bool? allowFriendly = null)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		Target = target;
		bool? flag = allowFriendly;
		bool allowFriendly2;
		if (!flag.HasValue)
		{
			Ship? ship = target.Ship;
			allowFriendly2 = ship == null || !ship.IsEnemiesWith(weapon.Ship);
		}
		else
		{
			allowFriendly2 = flag == true;
		}
		AllowFriendly = allowFriendly2;
		UniqueID = uniqueID;
	}

	/// <summary>
	/// Generates the integrity hash for this WeaponTarget.
	/// </summary>
	public void GetIntegrityHash(Weapon weapon, IntegrityHash iHash)
	{
		((Target?.Ship)?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
		if (Target != null && Target.ExistsInSim(weapon.Sim))
		{
			Target.DetWorldCenter.GetIntegrityHash(iHash);
		}
		else
		{
			Vector2.Zero.GetIntegrityHash(iHash);
		}
		AllowFriendly.GetIntegrityHash(iHash);
		UniqueID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this target is currently valid for the specified weapon.
	/// </summary>
	[MemberNotNullWhen(true, "Target")]
	public bool IsValid(Weapon weapon, bool requireSight)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		if (Target != null && Target.ExistsInSim(weapon.Sim) && Target.CanBeAttackedBy(weapon.Ship, allowSelfTarget: true) && (!requireSight || Target.IsWithinSightOfTeam(weapon.Ship.Metadata.Team)))
		{
			if (!AllowFriendly)
			{
				return Target.IsEnemiesWith(weapon.Ship);
			}
			return true;
		}
		return false;
	}
}
