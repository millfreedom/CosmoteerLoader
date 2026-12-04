using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies statuses to emitters of shields within an area. 
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "AreaShieldStatusApplication")]
internal class AreaShieldStatusApplicationEffectRules : BaseStatusApplicationEffectRules
{
	private struct EffectData
	{
		public required HitEffectParams EffectParams;

		public required Circle WorldCircle;

		public required float SqrRadius;

		public required float InnerRadius;

		public required float SqrInnerRadius;

		public required float Chance;

		public required float ChanceFalloff;

		public required float ValueFalloff;

		public required float DurationFalloff;
	}

	private struct AffectedShieldData
	{
		public required ArcShield Shield;

		public required float Chance;

		public required float Value;

		public required float MaxValue;

		public required float Duration;

		public required float? InitialDuration;
	}

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? ExclusionRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChanceFalloff = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValueFalloff = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ApplyFalloffToMaxStatusValue = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DurationFalloff = 0f;

	/// <summary>
	/// Whether <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusChance" /> will be scaled by the proportion of the shield's arc that is within the effect radius.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ScaleChanceByShieldArea;

	/// <summary>
	/// Whether <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusValue" /> will be scaled by the proportion of the shield's arc that is within the effect radius.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ScaleValueByShieldArea;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ScaleMaxValueByShieldArea;

	/// <summary>
	/// Whether <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusDuration" /> will be scaled by the proportion of the shield's arc that is within the effect radius.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ScaleDurationByShieldArea;

	/// <summary>
	/// Whether the maximum chance, duration, and value will be used for the directly hit shield, regardless of radius.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseMaxValuesForHitShield;

	[GenericConstructor]
	protected AreaShieldStatusApplicationEffectRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	public override void DoEffect(HitEffectParams effectParams)
	{
		float statusChance = StatusChance.GetValue(effectParams);
		float radius = Radius.GetValue(effectParams);
		if (statusChance <= 0f || radius <= 0f)
		{
			return;
		}
		float innerRadius = ExclusionRadius?.GetValue(effectParams) ?? 0f;
		EffectData data = new EffectData
		{
			EffectParams = effectParams,
			WorldCircle = new Circle(effectParams.WorldPoint, radius),
			SqrRadius = radius.Squared(),
			InnerRadius = innerRadius,
			SqrInnerRadius = ((innerRadius > 0f) ? innerRadius.Squared() : (-1f)),
			Chance = statusChance,
			ChanceFalloff = ChanceFalloff.GetValue(effectParams),
			ValueFalloff = ValueFalloff.GetValue(effectParams),
			DurationFalloff = DurationFalloff.GetValue(effectParams)
		};
		using TempList<AffectedShieldData> shields = GetHitShields(data);
		if (shields == null)
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			switch (StatusType.Layer)
			{
			case StatusLayer.Tile:
				AffectShieldCells(in data, shields);
				break;
			case StatusLayer.Part:
				AffectShieldParts(in data, shields);
				break;
			default:
				throw new InvalidEnumArgumentException("Layer");
			}
		}
	}

	private void AffectShieldCells(in EffectData data, List<AffectedShieldData> shields)
	{
		foreach (AffectedShieldData shield in shields)
		{
			TileStatusHandler handler = shield.Shield.Ship.Statuses.GetTileHandler(StatusType);
			foreach (IntVector2 cell in shield.Shield.Part.GetCells())
			{
				if (handler.CanApplyStatus(cell) && TestApplyChance(shield.Shield.Ship, shield.Chance))
				{
					handler.ApplyStatus(cell, shield.Duration, shield.Value, data.EffectParams.SourceShip, data.EffectParams.SourcePart, data.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, shield.InitialDuration, shield.MaxValue);
				}
			}
		}
	}

	private void AffectShieldParts(in EffectData data, List<AffectedShieldData> shields)
	{
		foreach (AffectedShieldData shield in shields)
		{
			PartStatusHandler handler = shield.Shield.Ship.Statuses.GetPartHandler(StatusType);
			if (handler.CanApplyStatus(shield.Shield.Part) && TestApplyChance(shield.Shield.Ship, shield.Chance))
			{
				handler.ApplyStatus(shield.Shield.Part, shield.Duration, shield.Value, data.EffectParams.SourceShip, data.EffectParams.SourcePart, data.EffectParams.SourcePlayerIndex, null, ignoreResistances: false, shield.InitialDuration, shield.MaxValue);
			}
		}
	}

	private TempList<AffectedShieldData>? GetHitShields(EffectData data)
	{
		AABB aabb = data.WorldCircle.BoundingRect;
		TempList<AffectedShieldData> shields = null;
		data.EffectParams.Sim.PhysicsWorld.QueryAABB(_OnShieldQueryHit, ref aabb, Category.Cat9);
		return shields;
		bool _OnShieldQueryHit(Fixture fixture)
		{
			ArcShield shield = (ArcShield)fixture.UserData;
			if (shield.Sim != data.EffectParams.Sim)
			{
				return true;
			}
			Circle shieldCircle = shield.DetWorldSector.Circle;
			float minDist = shieldCircle.DistanceTo(in data.WorldCircle.Center);
			if (minDist >= data.WorldCircle.Radius)
			{
				return true;
			}
			float maxDist = shieldCircle.Center.DistanceTo(in data.WorldCircle.Center) + shieldCircle.Radius;
			if (maxDist < data.InnerRadius)
			{
				return true;
			}
			if (!Filter.ValidateHitShield(shield, data.EffectParams.SourceShip, data.EffectParams.SourcePlayerIndex, data.EffectParams.TargetShip))
			{
				return true;
			}
			if (TryCalculateShieldData(in data, shield, out var shieldData))
			{
				if (shields == null)
				{
					shields = TempList<AffectedShieldData>.Alloc();
				}
				shields.Add(shieldData);
			}
			return true;
		}
	}

	private bool TryCalculateShieldData(in EffectData effectData, ArcShield shield, out AffectedShieldData shieldData)
	{
		if (effectData.EffectParams.HitShield == shield || (!ScaleChanceByShieldArea && !ScaleValueByShieldArea && !ScaleMaxValueByShieldArea && !ScaleDurationByShieldArea))
		{
			shieldData = new AffectedShieldData
			{
				Shield = shield,
				Chance = effectData.Chance,
				Value = GetValue(effectData.EffectParams),
				MaxValue = GetMaxValue(effectData.EffectParams),
				Duration = GetDuration(effectData.EffectParams),
				InitialDuration = InitialStatusDuration?.GetValue(effectData.EffectParams)
			};
			return true;
		}
		Sector sector = shield.DetWorldSector;
		float arcLength = sector.ArcLength;
		int samples = (int)Mathx.Ceiling(arcLength);
		float anglePerSample = (float)sector.Arc.Width / (float)samples;
		float baseValue = GetValue(effectData.EffectParams);
		float baseMaxValue = GetMaxValue(effectData.EffectParams);
		float baseDuration = GetDuration(effectData.EffectParams);
		float? baseInitialDuration = InitialStatusDuration?.GetValue(effectData.EffectParams);
		float chancePerSample = effectData.Chance / (float)samples;
		float valuePerSample = baseValue / (float)samples;
		float maxValuePerSample = baseMaxValue / (float)samples;
		float durationPerSample = baseDuration / (float)samples;
		float? initialDurationPerSample = baseInitialDuration / (float)samples;
		float totalChance = 0f;
		float totalValue = 0f;
		float totalMaxValue = 0f;
		float totalDuration = 0f;
		float? totalInitialDuration = ((InitialStatusDuration != null) ? new float?(0f) : ((float?)null));
		float falloffRadius = effectData.WorldCircle.Radius - effectData.InnerRadius;
		int hitSampleCount = 0;
		for (int i = 0; i < samples; i++)
		{
			Angle angle = sector.Arc.NearEdge + (float)i * anglePerSample + anglePerSample / 2f;
			float sqrDistance = sector.Circle.FindPointAtDirection(angle).DistanceSquaredTo(in effectData.WorldCircle.Center);
			if (sqrDistance >= effectData.SqrRadius || sqrDistance < effectData.SqrInnerRadius)
			{
				continue;
			}
			hitSampleCount++;
			float falloffDistance = Mathx.Sqrt(sqrDistance) - effectData.InnerRadius;
			if (ScaleChanceByShieldArea)
			{
				totalChance += ApplyFalloff(chancePerSample, falloffRadius, falloffDistance, effectData.ChanceFalloff);
			}
			if (ScaleValueByShieldArea)
			{
				totalValue += ApplyFalloff(valuePerSample, falloffRadius, falloffDistance, effectData.ValueFalloff);
			}
			if (ScaleMaxValueByShieldArea)
			{
				totalMaxValue += ApplyFalloff(maxValuePerSample, falloffRadius, falloffDistance, effectData.ValueFalloff);
			}
			if (ScaleDurationByShieldArea)
			{
				totalDuration += ApplyFalloff(durationPerSample, falloffRadius, falloffDistance, effectData.DurationFalloff);
				if (initialDurationPerSample.HasValue)
				{
					float v = initialDurationPerSample.GetValueOrDefault();
					totalInitialDuration += ApplyFalloff(v, falloffRadius, falloffDistance, effectData.DurationFalloff);
				}
			}
		}
		if (hitSampleCount == 0)
		{
			shieldData = default;
			return false;
		}
		shieldData = new AffectedShieldData
		{
			Shield = shield,
			Chance = (ScaleChanceByShieldArea ? totalChance : effectData.Chance),
			Value = (ScaleValueByShieldArea ? totalValue : baseValue),
			MaxValue = (ScaleMaxValueByShieldArea ? totalMaxValue : baseMaxValue),
			Duration = (ScaleDurationByShieldArea ? totalDuration : baseDuration),
			InitialDuration = (ScaleDurationByShieldArea ? totalInitialDuration : baseInitialDuration)
		};
		return true;
	}

	private static bool TestApplyChance(Ship ship, float chance)
	{
		return ship.Rand.Single() < chance;
	}

	private static float ApplyFalloff(float value, float radius, float distance, float falloff)
	{
		return value * Mathx.Pow(Mathx.InverseLerp(radius, 0f, distance), falloff);
	}
}
