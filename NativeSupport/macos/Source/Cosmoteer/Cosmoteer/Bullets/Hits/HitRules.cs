using Cosmoteer.Ships;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Stores rules for when a bullet hits, is penetrating, or finishes penetrating a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[TrackMultipleReferences]
internal class HitRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	[Serialize(Optional = true)]
	public ModifiableFloat HitEffectsScale = 1f;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	[Serialize(Optional = true)]
	public ModifiableFloat MediaEffectsScale = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public DamagePoolBulletSplitRules? DamagePoolBulletSplitting;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReduceEffectsByPenetration;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Bounce;

	[Serialize(Optional = true)]
	[PortableHash]
	public BulletFrameOfReference? FrameOfReference;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2 Offset;

	[Serialize(Optional = true)]
	[PortableHash]
	public float StructuralDamageRetentionPerHit;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinStructuralDamageScale;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? MaxStructuralPenetrations;

	/// <summary>
	/// Calculates the damage scale for a structural hit based on the hit number.  Starts at 1 for first hit
	/// Returns the multiplier to apply to damage effects, or null if the max penetrations have been exceeded.
	/// </summary>
	public float? GetStructuralDamageScale(int structuralHitNumber)
	{
		if (MaxStructuralPenetrations.HasValue && structuralHitNumber > MaxStructuralPenetrations.Value)
		{
			return null;
		}
		if (structuralHitNumber == 1)
		{
			return 1f;
		}
		float damageScale = Mathx.Pow(StructuralDamageRetentionPerHit, structuralHitNumber - 1);
		return Mathx.Max(MinStructuralDamageScale, damageScale);
	}
}
