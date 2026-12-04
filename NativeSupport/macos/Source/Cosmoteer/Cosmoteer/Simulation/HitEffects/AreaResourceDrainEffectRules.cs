using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Drains resources from parts in an area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaResourceDrain")]
[ReflectivePortableHashing(Explicit = true)]
internal class AreaResourceDrainEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt AmountPerPart = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat FractionPerPart = 0f;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Falloff = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffectsOnDrain;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override async void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		int amountPerPart = AmountPerPart.GetValue(effectParams);
		float fractionPerPart = FractionPerPart.GetValue(effectParams);
		float radius = Radius.GetValue(effectParams);
		if ((amountPerPart == 0 && fractionPerPart.Equals(0f)) || radius <= 0f)
		{
			return;
		}
		using (effectParams.Retain())
		{
			Circle worldCircle = new Circle(await DoDelay(Delay.GetValue(effectParams), effectParams.WorldPoint, effectParams.HitShip, effectParams.Sim), radius);
			using TempList<Ship> ships = TempList<Ship>.Alloc();
			effectParams.Sim.Ships.DetFindIntersectingWith(worldCircle, ships);
			foreach (Ship ship in ships)
			{
				if (Filter.ValidateHitShip(ship, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
				{
					Circle shipCircle = ship.DetTransformShapeFromWorld(worldCircle);
					using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
					{
						DrainResourcesFrom(effectParams.Sim, ship, shipCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, amountPerPart, fractionPerPart, Falloff.GetValue(effectParams), effectParams.Buffs);
					}
				}
			}
		}
	}

	/// <summary>
	/// Drains resources from parts of the specified ship.
	/// </summary>
	private void DrainResourcesFrom(SimRoot sim, Ship ship, Circle shipCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, int amountPerPart, float fractionPerPart, float falloff, Dictionary<BuffType, float> buffs)
	{
		int xMin = (int)Mathx.Floor(shipCircle.Center.X - shipCircle.Radius);
		int xMax = (int)Mathx.Floor(shipCircle.Center.X + shipCircle.Radius);
		int yMin = (int)Mathx.Floor(shipCircle.Center.Y - shipCircle.Radius);
		int yMax = (int)Mathx.Floor(shipCircle.Center.Y + shipCircle.Radius);
		float sqrRadius = shipCircle.Radius.Squared();
		using TempDictionary<Part, int> partsToDrain = TempDictionary<Part, int>.Alloc();
		for (int y = yMin; y <= yMax; y++)
		{
			for (int x = xMin; x <= xMax; x++)
			{
				float sqrDist = new Vector2((float)x + 0.5f, (float)y + 0.5f).DistanceSquaredTo(in shipCircle.Center);
				if (!(sqrDist < sqrRadius))
				{
					continue;
				}
				Part p = ship.Parts[x, y, PartRectType.Physical];
				if (p == null || !Filter.ValidateHitShipAndPart(ship, p, sourceShip, sourcePlayerIndex, targetShip, flags))
				{
					continue;
				}
				float dist = Mathx.Sqrt(sqrDist);
				float t = Mathx.Pow(Mathx.InverseLerp(shipCircle.Radius, 0f, dist), falloff);
				int drain = (int)((float)amountPerPart * t * sim.Mode.GetResourceDrainFactor(sourceShip, ship));
				if (!fractionPerPart.Equals(0f))
				{
					foreach (ISimpleResourceStorage resourceStorage in BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(ResourceType, p))
					{
						if (resourceStorage.IsDrainable)
						{
							drain += (int)(fractionPerPart * t * (float)resourceStorage.MaxResources);
						}
					}
				}
				if (drain != 0)
				{
					partsToDrain.TryGetValue(p, out var totalDrain);
					partsToDrain[p] = ((drain >= 0) ? Mathx.Max(drain, totalDrain) : Mathx.Min(drain, totalDrain));
				}
			}
		}
		foreach (var (part2, originalAmount) in partsToDrain)
		{
			int amount = originalAmount;
			foreach (ISimpleResourceStorage resourceStorage2 in BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(ResourceType, part2))
			{
				if (!resourceStorage2.IsDrainable)
				{
					continue;
				}
				if (originalAmount >= 0)
				{
					int toDrain = Mathx.Min(amount, resourceStorage2.Resources);
					resourceStorage2.AddResources(-toDrain);
					amount -= toDrain;
					if (amount <= 0)
					{
						break;
					}
				}
				else
				{
					int toDrain2 = Mathx.Max(amount, resourceStorage2.Resources - resourceStorage2.MaxResources);
					resourceStorage2.AddResources(-toDrain2);
					amount -= toDrain2;
					if (amount >= 0)
					{
						break;
					}
				}
			}
			if (amount != originalAmount && MediaEffectsOnDrain != null)
			{
				Vector2 partCenter = ship.TransformPointToWorld(((Rect)part2.Rect).Center);
				Direction partRot = ship.TransformRotationToWorld(part2.Direction);
				MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(MediaEffectsOnDrain, ship.Sim, partCenter, partRot, ship.WorldUniformScale);
				fx.Parameters.AddBuffs(buffs);
				fx.Parameters.FrameOfReference = ship.Physics.Body.GetLinearVelocityFromWorldPoint(partCenter);
				fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
				fx.Parameters.Intensity = 1f - (float)amount / (float)originalAmount;
				fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
				fx.Parameters.HitShip = ship;
				fx.Parameters.SourceLocation = ship.TransformPointToWorld(shipCircle.Center);
				fx.Parameters.SourceShip = sourceShip;
				fx.Parameters.HitPart = part2;
				fx.PlayOneShot();
			}
		}
	}
}
