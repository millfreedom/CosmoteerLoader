using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// Base class for rules describing custom part colliders.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BaseColliderRules : OperationalChainablePartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float? Density;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsHigh;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<DamageType>, Range<ModifiableFloat>>? DamageResistances;

	/// <summary>
	/// The collider's base resistances to status types, interpolated by the current <see cref="P:Cosmoteer.Ships.Parts.Part.DamageFraction" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<StatusType>, StatusResistance>? StatusResistances;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat>? InitialPenetrationResistance;

	/// <summary>
	/// Initializes this BaseColliderRules.
	/// </summary>
	protected BaseColliderRules()
	{
		IncludeWhenUnderConstruction = true;
	}

	/// <summary>
	/// Returns the weight of this collider.
	/// </summary>
	public abstract float GetWeight();
}
