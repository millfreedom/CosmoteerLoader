using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Stuns crew in an area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaCrewStun")]
[ReflectivePortableHashing(Explicit = true)]
internal class AreaCrewStunEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public Range<ModifiableTime> Duration;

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
	[PortableHash]
	public bool Cumulative;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool HitShipOnly;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override async void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		Range<Time> duration = new Range<Time>(Duration.Min.GetValue(effectParams), Duration.Max.GetValue(effectParams));
		if (duration.Max <= Time.Zero)
		{
			return;
		}
		float radius = Radius.GetValue(effectParams);
		if (radius <= 0f)
		{
			return;
		}
		using (effectParams.Retain())
		{
			Circle worldCircle = new Circle(await DoDelay(Delay.GetValue(effectParams), effectParams.WorldPoint, effectParams.HitShip, effectParams.Sim), radius);
			if (HitShipOnly)
			{
				if (effectParams.HitShip != null && Filter.ValidateHitShip(effectParams.HitShip, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
				{
					Circle shipCircle = effectParams.HitShip.DetTransformShapeFromWorld(worldCircle);
					StunCrewInside(effectParams.Sim, effectParams.HitShip, shipCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, duration, Falloff.GetValue(effectParams));
				}
				return;
			}
			using TempList<Ship> ships = TempList<Ship>.Alloc();
			effectParams.Sim.Ships.DetFindIntersectingWith(worldCircle, ships);
			foreach (Ship ship in ships)
			{
				if (Filter.ValidateHitShip(ship, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
				{
					Circle shipCircle2 = ship.DetTransformShapeFromWorld(worldCircle);
					using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
					{
						StunCrewInside(effectParams.Sim, ship, shipCircle2, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, duration, Falloff.GetValue(effectParams));
					}
				}
			}
		}
	}

	/// <summary>
	/// Stuns crew inside the specified ship within the specified ship-relative circle.
	/// </summary>
	private void StunCrewInside(SimRoot sim, Ship ship, Circle shipCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, Range<Time> duration, float falloff)
	{
		int xMin = (int)Mathx.Floor(shipCircle.Center.X - shipCircle.Radius);
		int xMax = (int)Mathx.Floor(shipCircle.Center.X + shipCircle.Radius);
		int yMin = (int)Mathx.Floor(shipCircle.Center.Y - shipCircle.Radius);
		int yMax = (int)Mathx.Floor(shipCircle.Center.Y + shipCircle.Radius);
		float sqrRadiusPlus1 = (shipCircle.Radius + 1f).Squared();
		using (TempDictionary<Part, int>.Alloc())
		{
			for (int y = yMin; y <= yMax; y++)
			{
				for (int x = xMin; x <= xMax; x++)
				{
					float sqrDist = new Vector2((float)x + 0.5f, (float)y + 0.5f).DistanceSquaredTo(in shipCircle.Center);
					if (!(sqrDist < sqrRadiusPlus1))
					{
						continue;
					}
					IReadOnlyList<ShipCrew> list = ship.Crew.GetCrewAt(x, y);
					for (int i = 0; i < list.Count; i++)
					{
						ShipCrew sc = list[i];
						if (!Filter.ValidateHitShipAndPart(ship, sc.CurrentPart, sourceShip, sourcePlayerIndex, targetShip, flags))
						{
							continue;
						}
						float dist = sc.Location.DistanceTo(in shipCircle.Center);
						if (!(dist > shipCircle.Radius))
						{
							float t = Mathx.Pow(Mathx.InverseLerp(shipCircle.Radius, 0f, dist), falloff);
							if (!(t <= 0f))
							{
								Time stunTime = (float)sim.Rand.Time(duration) * t;
								sc.Stun(stunTime, Cumulative);
							}
						}
					}
				}
			}
		}
	}
}
