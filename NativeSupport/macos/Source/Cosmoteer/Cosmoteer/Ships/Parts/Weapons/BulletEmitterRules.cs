using Cosmoteer.Bullets;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// The rules for a weapon emitter that emits bullets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BulletEmitter")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletEmitterRules : EmitterRules
{
	[Serialize]
	[PortableHash]
	public BulletRules Bullet;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TargetLeadPrediction = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableAngle> Spread = new Range<ModifiableAngle>(0f);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool EvenSpread;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? AntiPhasingRaycastDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AntiPhasingRaycastIgnoreLowCollisions;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableAngle>? PelletSpread;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool EvenPelletSpread;

	/// <summary>
	/// Whether the emitter fakes an emission time offset using the value from the <see cref="F:Cosmoteer.Ships.Parts.Weapons.EmitterRules.FireTrigger" />.
	/// </summary>
	/// <remarks>In cases of multiple triggers per fixed update interval, this allows spacing out the emitted bullets.</remarks>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerValueIsShotOffsetTime;

	/// <summary>
	/// Reads a new BulletEmitterRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BulletEmitterRules(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new BulletEmitter(this);
	}

	/// <summary>
	/// Returns the maximum effective range of the emitted armament.
	/// </summary>
	public override float GetRange<TStatusValue>(in ValueModificationData<TStatusValue> data)
	{
		return Bullet.Range.GetValue(in data);
	}

	/// <summary>
	/// Returns the ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public override float GetIdealRange<TStatusValue>(float targetRadius, in ValueModificationData<TStatusValue> data)
	{
		return Bullet.GetIdealRange(targetRadius, in data);
	}
}
