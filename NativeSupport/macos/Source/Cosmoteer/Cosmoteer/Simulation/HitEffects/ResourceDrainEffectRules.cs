using System;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Drains resources from a single hit part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceDrain")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceDrainEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize]
	[PortableHash]
	public ModifiableInt Amount;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TreatShieldAsPart;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffectsOnDrain;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (!TreatShieldAsPart && effectParams.HitShield != null)
		{
			return;
		}
		Ship hitShip = effectParams.HitShip;
		if (!Filter.ValidateHitShipAndPart(hitShip, effectParams.HitPart, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags))
		{
			return;
		}
		int originalAmount = (int)((float)Amount.GetValue(effectParams) * effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, hitShip));
		int amount = originalAmount;
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			foreach (ISimpleResourceStorage resourceStorage in BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(ResourceType, effectParams.HitPart))
			{
				if (!resourceStorage.IsDrainable)
				{
					continue;
				}
				if (originalAmount >= 0)
				{
					float resistance = resourceStorage.DrainResistance;
					if (resistance >= 1f)
					{
						amount = 0;
						break;
					}
					float drainFactor = 1f - resistance;
					float effectiveAmount = (float)amount * drainFactor;
					int toDrain = Mathx.Min((int)effectiveAmount, resourceStorage.Resources);
					resourceStorage.AddResources(-toDrain);
					amount -= (int)Math.Ceiling((float)toDrain / drainFactor);
					if (amount <= 0)
					{
						break;
					}
				}
				else
				{
					int toDrain2 = Mathx.Max(amount, resourceStorage.Resources - resourceStorage.MaxResources);
					resourceStorage.AddResources(-toDrain2);
					amount -= toDrain2;
					if (amount >= 0)
					{
						break;
					}
				}
			}
		}
		if (amount != originalAmount && MediaEffectsOnDrain != null)
		{
			Vector2 partCenter = hitShip.TransformPointToWorld(((Rect)effectParams.HitPart.Rect).Center);
			Direction partRot = hitShip.TransformRotationToWorld(effectParams.HitPart.Direction);
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(MediaEffectsOnDrain, effectParams.Sim, partCenter, partRot, hitShip.WorldUniformScale);
			fx.Parameters.AddBuffs(effectParams.Buffs);
			fx.Parameters.FrameOfReference = hitShip.Physics.Body.GetLinearVelocityFromWorldPoint(partCenter);
			fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
			fx.Parameters.Intensity = 1f - (float)amount / (float)originalAmount;
			fx.Parameters.HitShip = hitShip;
			fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
			fx.Parameters.SourceLocation = effectParams.WorldPoint;
			fx.Parameters.SourceShip = effectParams.SourceShip;
			fx.Parameters.HitPart = effectParams.HitPart;
			fx.PlayOneShot();
		}
	}
}
