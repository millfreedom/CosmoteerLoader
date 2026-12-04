using System;
using Cosmoteer.Bullets;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// A hit effect that spawns bullets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SpawnBullets")]
[ReflectivePortableHashing(Explicit = true)]
internal class SpawnBulletsEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public BulletRules Bullet;

	[Serialize]
	[PortableHash]
	public Range<ModifiableInt> Count;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> Distance;

	[Serialize(Optional = true)]
	[PortableHash]
	public Arc Arc = Arc.ThreeSixty;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<Angle> Spread;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InheritVelocity;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RandomizeTarget;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat HealthFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat EffectScale = 1f;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		int count = effectParams.Sim.Rand.Int32(Count.Min.GetValue(effectParams), Count.Max.GetValue(effectParams));
		for (int i = 0; i < count; i++)
		{
			int denom = ((Arc.Width == Angle.ThreeSixty || count == 1) ? count : (count - 1));
			Direction dir = effectParams.WorldDirection + (Angle)Arc.NearEdge + (float)Arc.Width / (float)denom * (float)i;
			dir += (float)effectParams.Sim.Rand.Angle(Spread);
			float dist = effectParams.Sim.Rand.Single(Distance);
			Vector2 loc = effectParams.WorldPoint + Vector2.FromAngle(dir) * dist;
			ITarget target = effectParams.Target;
			if (RandomizeTarget && target is Part { Ship: not null } targetPart)
			{
				target = targetPart.Ship.Parts[effectParams.Sim.Rand.Int32(0, targetPart.Ship.Parts.Count - 1)];
			}
			BulletParams bp = new BulletParams(effectParams.Sim, effectParams.SourceShip, effectParams.SourcePart, effectParams.SourceShipRelativePoint, target, effectParams.TargetShip, loc, dir, InheritVelocity ? effectParams.WorldVelocity : effectParams.FrameOfReference, effectParams.FrameOfReference, effectParams.Sim.LogicalTime, HealthFactor.GetValue(effectParams), EffectScale.GetValue(effectParams));
			Bullet bullet = new Bullet(Bullet, bp, effectParams.Buffs);
			effectParams.Sim.AddOneTimePreFixedUpdateCallback(_AddToSim, bullet);
		}
		static void _AddToSim(FixedUpdater fixedUpdater, SceneRoot root, object? obj)
		{
			((SimRoot)root).Bullets.Add((Bullet)obj);
		}
	}
}
