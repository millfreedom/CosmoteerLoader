using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for oscillator components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Oscillator")]
[ReflectivePortableHashing(Explicit = true)]
internal class OscillatorRules : OperationalChainablePartComponentRules
{
	[Serialize]
	[PortableHash]
	public Angle Angle;

	[Serialize]
	[PortableHash]
	public Time Interval;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Interpolate;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ResetWhenOperational;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ResetWhenNonOperational;

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new Oscillator(this);
	}
}
