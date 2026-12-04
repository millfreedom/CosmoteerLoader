using System;
using Cosmoteer.Crew;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Scene2D.Physics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Draws a target move crew towards its destination sink.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MoveCrew")]
[ReflectivePortableHashing(Explicit = true)]
internal class MoveCrewEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public Range<float> AccelerationOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> DampingOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> OverDistance;

	[Serialize]
	[PortableHash]
	public float DeliveryDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DoorOpenDistance;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		if (!(effectParams.Target is MoveCrewTarget target) || !((ITarget)target).ExistsInSim(effectParams.Sim, false))
		{
			return;
		}
		SpaceCrew sc = target.SpaceCrew;
		if (sc.Sim != effectParams.Sim)
		{
			return;
		}
		Vector2? detNextDestination = sc.DetNextDestination;
		if (!detNextDestination.HasValue)
		{
			return;
		}
		Vector2 dest = detNextDestination.GetValueOrDefault();
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			Vector2 delta = dest - sc.DetWorldLocation;
			float dd = delta.LengthSquared;
			if (dd <= DeliveryDistance.Squared())
			{
				return;
			}
			Vector2 nrml = delta.Normalize();
			float dt = effectParams.Sim.FixedUpdater.Interval;
			float dist = Mathx.Sqrt(dd);
			float t = Mathx.InverseLerp(OverDistance, dist);
			ScenePhysicsWrapper physics = sc.Physics;
			physics.LinearVelocity -= sc.Physics.LinearVelocity * Mathx.Lerp(DampingOverDistance, t) * dt;
			ScenePhysicsWrapper physics2 = sc.Physics;
			physics2.LinearVelocity += nrml * Mathx.Lerp(AccelerationOverDistance, t) * dt;
			if (sc.Soul.Job is ResourceTransferJob transferJob)
			{
				Part part = transferJob.Sink.Part;
				if (part != null && DoorOpenDistance > 0f && dd <= DoorOpenDistance.Squared())
				{
					CrewDestinationProximityToggle.GetOnPart(part)?.OpenForDuration(dt);
				}
			}
		}
	}
}
