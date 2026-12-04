using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for railgun projectiles.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RailgunProjectile")]
[ReflectivePortableHashing(Explicit = true)]
internal class RailgunProjectileRules : OperationalChainablePartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat XStartOffset = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat YStartOffset = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat XEndOffset = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat YEndOffset = 0f;

	[Serialize]
	[PortableHash]
	public ModifiableFloat SpeedStart;

	[Serialize]
	[PortableHash]
	public ModifiableFloat SpeedEnd;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Interpolate;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new RailgunProjectile(this);
	}
}
