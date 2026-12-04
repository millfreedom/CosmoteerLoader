using System;
using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores the rules for a single render layer on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipRenderLayerRules : IComparable<ShipRenderLayerRules>
{
	[Serialize]
	public int UniqueBucket;

	[Serialize]
	public ShipRenderStage RenderStage;

	[Serialize]
	public AtlasTextureParams AtlasTextureParams;

	[Serialize(Optional = true)]
	public Material? Material;

	[Serialize(Optional = true)]
	public Material? StencilMaterial;

	[Serialize(Optional = true)]
	public Material? DiffuseMaterial;

	[Serialize(Optional = true)]
	public Material? NormalsMaterial;

	[Serialize(Optional = true)]
	public Material? LightMaterial;

	[Serialize(Optional = true)]
	public Material? GhostMaterial;

	[Serialize(Optional = true)]
	public bool DrawForLocalPlayerOnly;

	[Serialize(Optional = true)]
	public bool DrawWithFancyLightingOnly;

	[Serialize(Optional = true)]
	public bool IsRoof;

	[Serialize(Optional = true)]
	public bool IsIndicators;

	[Serialize(Optional = true)]
	public float Inflate;

	[Serialize(Optional = true)]
	public bool HasNormals;

	public (Texture Base, Texture? NormalsXY, Texture? NormalsZA)[]? AtlasTextures;

	int IComparable<ShipRenderLayerRules>.CompareTo(ShipRenderLayerRules? other)
	{
		if (other == null)
		{
			return 1;
		}
		return UniqueBucket - other.UniqueBucket;
	}
}
