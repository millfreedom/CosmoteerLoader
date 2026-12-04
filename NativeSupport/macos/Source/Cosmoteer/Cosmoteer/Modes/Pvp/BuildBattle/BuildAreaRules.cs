using Cosmoteer.Data;
using Cosmoteer.Simulation.Doodads;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// Stores information about a specific build area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuildAreaRules
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	[PortableHash]
	public float SightRadius;

	[Serialize]
	[PortableHash]
	public float TargetingAsteroidDistance;

	[Serialize]
	[PortableHash]
	public ID<DoodadRules> TargetingAsteroidRules;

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
