using Cosmoteer.Backgrounds;
using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules for the minimap.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class MinimapRules
{
	[Serialize]
	public NineSlice ViewRectNineSlice;

	[Serialize]
	public ISprite FriendlyPipSprite;

	[Serialize]
	public ISprite NeutralPipSprite;

	[Serialize]
	public ISprite EnemyPipSprite;

	[Serialize]
	public ISprite NorthArrowSprite;

	[Serialize]
	public GridRules Grid;

	[Serialize]
	public Material ShroudMaterial;

	[Serialize]
	public float SightMaskEdgeSize;
}
