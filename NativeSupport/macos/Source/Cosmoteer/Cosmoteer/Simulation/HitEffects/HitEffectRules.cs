using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Reflection;
using System.Threading.Tasks;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// The base class for weapon hit gameplay effects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class HitEffectRules : IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	[ThreadStatic]
	private static PortableHasher? s_portableHasher;

	public int ID { get; private set; }

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public abstract void DoEffect(HitEffectParams effectParams);

	public void ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		s.ReflectiveRead(source, this, forceNoOption: false, progressTracker);
		if (s_portableHasher == null)
		{
			s_portableHasher = new PortableHasher();
		}
		ID = s_portableHasher.GetPortableHash(this);
		ConcurrentDictionary<int, HitEffectRules> rulesById = SerialState.CurrentOperation.GetCustomObject<ConcurrentDictionary<int, HitEffectRules>>();
		rulesById.TryAdd(ID, this);
	}

	/// <summary>
	/// Returns an awaitable task that is delayed for the specified amount of time
	/// and produces the world location of the hit effect projected forward by its velocity
	/// to account for the delay.
	/// </summary>
	protected async ValueTask<Halfling.Geometry.Vector2> DoDelay(Time delay, Halfling.Geometry.Vector2 worldPoint, Ship? hitShip, SimRoot sim)
	{
		if (delay <= 0f)
		{
			return worldPoint;
		}
		if (hitShip != null && hitShip.ExistsInSim(sim))
		{
			Halfling.Geometry.Vector2 anchorRelativeLoc = hitShip.DetTransformPointFromWorld(worldPoint);
			Halfling.Geometry.Vector2 anchorVelocity = hitShip.Physics.Body?.LinearVelocity ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
			using (sim.Game?.BlockGameSaving())
			{
				await sim.UntilLogicalTimeElapsed(delay);
			}
			if (hitShip.ExistsInSim(sim))
			{
				return hitShip.DetTransformPointToWorld(anchorRelativeLoc);
			}
			return worldPoint + anchorVelocity * (float)delay;
		}
		using (sim.Game?.BlockGameSaving())
		{
			await sim.UntilLogicalTimeElapsed(delay);
		}
		return worldPoint;
	}
}
