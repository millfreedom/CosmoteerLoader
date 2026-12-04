using System;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the custom coverage of a weapon.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetWeaponCoverage")]
internal class MPSetWeaponCoverageInput : MPInput
{
	/// <summary>
	/// Gets the weapon whose custom coverage will be changed.
	/// </summary>
	[Serialize]
	public Weapon? Weapon { get; private set; }

	/// <summary>
	/// Gets the weapon's new custom coverage.
	/// </summary>
	[Serialize]
	public WeaponCoverage Coverage { get; private set; }

	/// <summary>
	/// Gets whether this command is being invoked from build mode.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsBuildMode { get; private set; }

	/// <summary>
	/// Creates a new MPSetWeaponCoverageInput that sets the specified weapon's custom coverage.
	/// </summary>
	public MPSetWeaponCoverageInput(Weapon weapon, WeaponCoverage coverage, bool isBuildMode)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		Weapon = weapon;
		Coverage = coverage;
		IsBuildMode = isBuildMode;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Weapon != null && Weapon.Ship != null && Weapon.Part != null && Weapon.CanApplyCustomCoverage(Coverage))
		{
			PartSaveData part = new PartSaveData(Weapon.Part);
			if (Weapon.Ship.Metadata.CustomWeaponCoverages.TryGetValue((part, Weapon.Rules.ID), out var coverage))
			{
				coverage.Displayed = Coverage;
				Weapon.Ship.Metadata.CustomWeaponCoverages[(part, Weapon.Rules.ID)] = coverage;
			}
			else
			{
				Weapon.Ship.Metadata.CustomWeaponCoverages.Add((part, Weapon.Rules.ID), new MPValue<WeaponCoverage>(Coverage, default));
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
		if (Weapon == null || Weapon.Ship == null || Weapon.Part == null)
		{
			return;
		}
		PartSaveData part = new PartSaveData(Weapon.Part);
		ID<PartComponentRules> componentID = Weapon.Rules.ID;
		if (Weapon.Ship.ExistsInSim(game.Sim) && !Weapon.Part.IsDestroyed && Weapon.CanApplyCustomCoverage(Coverage) && (force || Weapon.CanPlayerEditCustomCoverage(playerIndex, IsBuildMode)))
		{
			if (Coverage == default(WeaponCoverage))
			{
				Weapon.Ship.Metadata.CustomWeaponCoverages.Remove((part, componentID));
			}
			else
			{
				Weapon.Ship.Metadata.CustomWeaponCoverages[(part, componentID)] = new MPValue<WeaponCoverage>(Coverage);
			}
		}
	}
}
