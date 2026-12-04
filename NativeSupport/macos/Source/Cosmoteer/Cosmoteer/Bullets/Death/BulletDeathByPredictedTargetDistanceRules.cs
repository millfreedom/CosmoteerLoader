using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Stores the rules for a BulletDeathByPredictedTargetDistance component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeathByPredictedTargetDistance")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletDeathByPredictedTargetDistanceRules : BaseBulletDeathRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> RandomOffset = new Range<ModifiableFloat>(0f);

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		BulletDeathByPredictedTargetDistance bdbptd = new BulletDeathByPredictedTargetDistance(b, this);
		components.Add(ID, bdbptd);
		b.Components.Add(bdbptd);
	}
}
