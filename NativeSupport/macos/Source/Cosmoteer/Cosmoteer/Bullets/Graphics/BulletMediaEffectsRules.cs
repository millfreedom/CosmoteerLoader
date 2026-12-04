using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Attaches continuous media effects to a bullet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MediaEffects")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletMediaEffectsRules : BulletComponentRules
{
	[Serialize]
	public MultiMediaEffectRules MediaEffects;

	[Serialize(Optional = true)]
	public Vector2 Offset;

	[Serialize(Optional = true)]
	public Direction Rotation;

	[Serialize(Optional = true)]
	public ModifiableFloat MediaEffectsScale = 1f;

	[Serialize(Optional = true)]
	public ID<BulletComponentRules>? FactorEffectsWith;

	[Serialize(Optional = true)]
	public float FactorEffectsExponent = 1f;

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		if (MediaEffects.Effects.Length == 0)
		{
			return;
		}
		MultiMediaEffectNode mediaEffect = MultiMediaEffectNode.Alloc(MediaEffects, b, Offset, Rotation);
		mediaEffect.Parameters.AddBuffs(b.Buffs);
		float baseIntensity = MediaEffectsScale.GetValue(b, b.EffectScale);
		mediaEffect.Parameters.Intensity = baseIntensity;
		mediaEffect.Parameters.SourceBullet = b;
		mediaEffect.Activated += delegate
		{
			mediaEffect.PlayContinuous();
		};
		IBulletComponentFactor factorEffectsWith;
		if (FactorEffectsWith.HasValue)
		{
			factorEffectsWith = (IBulletComponentFactor)b.ComponentsByID[FactorEffectsWith.Value];
		}
		else
		{
			factorEffectsWith = null;
		}
		b.Physics.AfterFixedUpdate += delegate
		{
			mediaEffect.Parameters.WorldVelocity = b.Physics.LinearVelocity;
			mediaEffect.Parameters.FrameOfReference = b.Physics.FrameOfReference;
			if (factorEffectsWith != null)
			{
				mediaEffect.Parameters.Intensity = baseIntensity * factorEffectsWith.Factor;
			}
		};
	}
}
