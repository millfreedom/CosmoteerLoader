using System;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for a fixed-direction weapon part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FixedWeapon")]
[ReflectivePortableHashing(Explicit = true)]
internal class FixedWeaponRules : WeaponRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle? TargetingArc;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? TargetingRange;

	[Serialize]
	[PortableHash]
	public WeaponAutoTargetRules AutoTarget;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowFireInFogOfWar;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ChainFireToggleComponent;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time TargetSearchInterval = 1.0;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? AutoExplicitTargetPartsFilter;

	/// <summary>
	/// Reads a FixedWeaponRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FixedWeaponRules(GenericSerialReader reader)
		: base(reader)
	{
		if (AutoTarget.TargetType != WeaponTargetType.ShipParts)
		{
			throw new Exception("FixedWeapon currently only supports 'ShipParts' as an auto-target TargetType.");
		}
		if (!reader.HasPath("AllowEnemyStructureAutoTargeting"))
		{
			AllowEnemyStructureAutoTargeting = true;
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new FixedWeapon(this);
	}

	/// <summary>
	/// Returns whether the weapon should automatically target the specified target.
	/// </summary>
	public bool ShouldAutoExplicitSelfTarget(Ship sourceShip, ITarget? curTarget)
	{
		if (AutoExplicitTargetPartsFilter == null)
		{
			return false;
		}
		if (!(curTarget is Part part))
		{
			return false;
		}
		return AutoExplicitTargetPartsFilter.ValidateHitShipAndPart(part.Ship, part, sourceShip, null, part.Ship);
	}

	/// <summary>
	/// Returns the default direct control binding for a weapon of this class.
	/// </summary>
	protected override int? GetDefaultDirectControlBinding()
	{
		return 1;
	}
}
