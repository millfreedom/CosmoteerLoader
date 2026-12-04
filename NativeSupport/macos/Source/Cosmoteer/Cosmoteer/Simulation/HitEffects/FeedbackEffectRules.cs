using System;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies contained hit effects to the ship/part that is the source of this hit effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Feedback")]
[ReflectivePortableHashing(Explicit = true)]
internal class FeedbackEffectRules : HitEffectRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		Ship sourceShip = effectParams.SourcePart?.Ship ?? effectParams.SourceShip;
		if (sourceShip == null)
		{
			return;
		}
		Vector2 sourceWorldPoint = sourceShip.DetTransformPointToWorld(effectParams.SourceShipRelativePoint);
		if (HitEffects != null)
		{
			using HitEffectParams newParams = HitEffectParams.Alloc(effectParams.Sim, sourceWorldPoint, effectParams.Buffs);
			newParams.FrameOfReference = sourceShip.Physics.Body.LinearVelocity;
			newParams.WorldDirection = effectParams.WorldDirection;
			if (effectParams.HitShip != null)
			{
				newParams.SourceShip = effectParams.HitShip;
				newParams.SourcePlayerIndex = effectParams.HitShip.Metadata.PlayerIndex;
				newParams.SourceShipRelativePoint = effectParams.HitShip.DetTransformPointFromWorld(effectParams.WorldPoint);
			}
			newParams.SourcePart = effectParams.HitPart;
			newParams.SourceBullet = effectParams.SourceBullet;
			newParams.CurrentActionSourcePlayer = effectParams.CurrentActionSourcePlayer;
			newParams.HitShip = sourceShip;
			newParams.HitPart = effectParams.SourcePart;
			newParams.EffectScale = effectParams.EffectScale;
			HitEffects.DoEffect(newParams);
		}
		if (MediaEffects != null)
		{
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(MediaEffects, effectParams.Sim, sourceWorldPoint, effectParams.WorldDirection, sourceShip.WorldUniformScale);
			fx.Parameters.AddBuffs(effectParams.Buffs);
			fx.Parameters.Intensity = effectParams.EffectScale;
			fx.Parameters.FrameOfReference = sourceShip.Physics.Body.LinearVelocity;
			fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
			fx.Parameters.SourceLocation = effectParams.WorldPoint;
			fx.Parameters.SourceShip = effectParams.HitShip;
			fx.Parameters.HitShip = sourceShip;
			fx.Parameters.HitPart = effectParams.SourcePart;
			fx.PlayOneShot();
		}
	}
}
