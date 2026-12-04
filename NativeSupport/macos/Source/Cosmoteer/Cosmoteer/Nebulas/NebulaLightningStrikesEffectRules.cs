using System;
using System.Collections.Generic;
using System.Numerics;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Stores rules for a nebula active effect that strikes ships with random bolts of lightning.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "LightningStrikes")]
internal class NebulaLightningStrikesEffectRules : NebulaActiveEffectRules
{
	[Serialize]
	[PortableHash]
	public float LightningChancePerTilePerTick;

	[Serialize]
	[PortableHash]
	public Range<float> OriginDistanceFromShip;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? HitEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	/// <summary>
	/// Called every tick to handle the nebula's active effects.
	/// </summary>
	public override void DoEffects(SimRoot sim, SimNebulasManager nebulas, NebulaTypeRules nebulaType, ref object? effectsState)
	{
		if (LightningChancePerTilePerTick <= 0f)
		{
			return;
		}
		IReadOnlyList<Ship> ships = nebulas.GetShipsInNebula(nebulaType.ID);
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i];
			if (ship.Rules.ImmuneToEnvDamage)
			{
				continue;
			}
			IntRect? boundingRect = ship.Parts.BoundingRect;
			if (!boundingRect.HasValue)
			{
				continue;
			}
			IntRect bounds = boundingRect.GetValueOrDefault();
			int tiles = bounds.Area;
			if (tiles <= 0)
			{
				continue;
			}
			float fractionalHits = (float)tiles * LightningChancePerTilePerTick * ship.Nebulas.GetNebulaStrength(nebulaType.ID);
			int wholeHits = (int)fractionalHits;
			fractionalHits -= (float)wholeHits;
			if (fractionalHits > 0f && sim.Rand.Single() < fractionalHits)
			{
				wholeHits++;
			}
			for (int j = 0; j < wholeHits; j++)
			{
				IntVector2 tile = sim.Rand.PointInside(bounds);
				Part targetPart = ship.Parts[tile];
				if (targetPart != null)
				{
					Halfling.Geometry.Vector2 targetWorldLoc = ship.DetTransformPointToWorld((Halfling.Geometry.Vector2)tile + Halfling.Geometry.Vector2.Half);
					DoLightningStrike(sim, nebulas, nebulaType, ship, targetPart, targetWorldLoc);
				}
			}
		}
	}

	/// <summary>
	/// Performs a lightning strike on the specified part.
	/// </summary>
	private void DoLightningStrike(SimRoot sim, SimNebulasManager nebulas, NebulaTypeRules nebulaType, Ship ship, Part targetPart, Halfling.Geometry.Vector2 targetWorldLoc)
	{
		float originDist = sim.Rand.Single(OriginDistanceFromShip) + ship.WorldBoundingRadius;
		Halfling.Geometry.Vector2 originDir = sim.Rand.Normal();
		Halfling.Geometry.Vector2 v = ship.DetWorldCenter;
		Halfling.Geometry.Vector2 worldOrigin = v + originDir * originDist;
		if (nebulas.GetInsideStrength(worldOrigin, nebulaType.ID) <= 0f || sim.Ships.DetHasIntersectingWith(new Circle(in worldOrigin, OriginDistanceFromShip.Min), approximate: true))
		{
			return;
		}
		Category partCategory = targetPart.Rules.HealthType switch
		{
			HealthType.Operational => Category.Cat2, 
			HealthType.Structural => Category.Cat2 | Category.Cat3, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		Fixture f = sim.PhysicsWorld.RayCastFirst(worldOrigin, targetWorldLoc, out var hitPoint, out v, partCategory | Category.Cat9, 0f, _ValidateFixture);
		if (!(f?.Body.UserData is Ship hitShip))
		{
			return;
		}
		Part hitPart = hitShip.Physics.GetContactPart(f, hitPoint, out BaseCollider hitCollider);
		ArcShield hitShield = f.UserData as ArcShield;
		Halfling.Geometry.Vector2 velocity = hitShip.Physics.Body?.GetLinearVelocityFromWorldPoint(hitPoint) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
		if (MediaEffects != null)
		{
			Halfling.Geometry.Vector2 visualHitPoint = hitShip.ConvertWorldPointFromDeterministic(hitPoint);
			MultiMediaEffectNode n = MultiMediaEffectNode.Alloc(MediaEffects, sim, visualHitPoint);
			n.Parameters.WorldVelocity = velocity;
			n.Parameters.FrameOfReference = velocity;
			n.Parameters.SourceLocation = worldOrigin;
			n.Parameters.TargetShip = ship;
			n.Parameters.HitShip = hitShip;
			n.Parameters.HitPart = hitPart ?? hitShield?.Part;
			n.Parameters.HitShield = hitShield;
			n.PlayOneShot();
		}
		if (HitEffects == null)
		{
			return;
		}
		using (HitEffectParams p = HitEffectParams.Alloc(sim, hitPoint))
		{
			p.WorldVelocity = velocity;
			p.FrameOfReference = velocity;
			p.Target = targetPart;
			p.TargetShip = ship;
			p.HitShip = hitShip;
			p.HitPart = hitPart ?? hitShield?.Part;
			p.HitShield = hitShield;
			p.HitCollider = hitCollider;
			HitEffects.DoEffect(p);
		}
		bool _ValidateFixture(Fixture fixture, Halfling.Geometry.Vector2 v2)
		{
			if (fixture.UserData is ArcShield shield)
			{
				Halfling.Geometry.Vector2 offset = targetWorldLoc - worldOrigin;
				Halfling.Geometry.Vector2 shipVel = (shield.Ship?.Physics.Body?.GetLinearVelocityFromWorldPoint(v2)).GetValueOrDefault();
				return shield.ValidateShieldHit(v2, offset + shipVel);
			}
			return true;
		}
	}
}
