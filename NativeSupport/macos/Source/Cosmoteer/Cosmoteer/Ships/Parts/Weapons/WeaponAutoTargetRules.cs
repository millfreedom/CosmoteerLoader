using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for how a weapon should auto-target.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class WeaponAutoTargetRules
{
	[Serialize]
	[PortableHash]
	public WeaponTargetType TargetType;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<BulletTargetableRules>[]? BulletTargetCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? Toggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Overridable;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool EnableInDirectControlMode;
}
