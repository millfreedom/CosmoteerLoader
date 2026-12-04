using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules related to the exploration system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ExplorationRules
{
	[Serialize]
	[PortableHash]
	public float SectorSize;

	[Serialize]
	[PortableHash]
	public float UnexploredRadius;

	[Serialize]
	public int UnexploredTextureSizeFactor;

	[Serialize]
	public IMaterial UnexploredMaterial;

	[Serialize]
	public int BreadcrumbPoints;

	[Serialize]
	public float BreadcrumbPointDistance;

	[Serialize]
	public Color BreadcrumbTrailBeginColor;

	[Serialize]
	public Color BreadcrumbTrailEndColor;

	[Serialize]
	public IMaterial BreadcrumbMaterial;
}
