using System;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Death;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "OverrideBulletDistance")]
[ReflectivePortableHashing(Explicit = true)]
internal class OverrideBulletDistanceEffectRules : HitEffectRules
{
	public enum DistanceMode
	{
		Set,
		Min,
		Max
	}

	[Serialize]
	[PortableHash]
	public ID<BulletComponentRules> DistanceComponent;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Distance;

	[Serialize(Optional = true)]
	[PortableHash]
	public DistanceMode Mode;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (effectParams.SourceBullet != null && effectParams.SourceBullet.ComponentsByID.TryGetValue(DistanceComponent, out IBulletComponent bc))
		{
			BulletDeathByDistanceTraveled bdbdt = (BulletDeathByDistanceTraveled)bc;
			float distance = Distance.GetValue(effectParams.SourceBullet, effectParams.EffectScale);
			switch (Mode)
			{
			case DistanceMode.Set:
				bdbdt.DistanceRemaining = distance;
				break;
			case DistanceMode.Min:
				bdbdt.DistanceRemaining = Mathx.Min(bdbdt.DistanceRemaining, distance);
				break;
			case DistanceMode.Max:
				bdbdt.DistanceRemaining = Mathx.Max(bdbdt.DistanceRemaining, distance);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
	}
}
