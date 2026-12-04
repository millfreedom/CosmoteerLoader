using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Stores information about a specific spawn point.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SpawnPointRules
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	[PortableHash]
	public float SightRadius;

	[Serialize]
	[PortableHash]
	public float EnemyDamageFractionPerTick;

	[Serialize]
	[PortableHash]
	public float EnemyDamageChancePerTick;

	[Serialize]
	[PortableHash]
	public float MinDistanceBuffer;

	[Serialize]
	[PortableHash]
	public float AreaExpand;

	[Serialize]
	public CircleRenderer Circle;

	[Serialize]
	public float MinimapThicknessScale;
}
