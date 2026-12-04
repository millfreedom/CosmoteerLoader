using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores rules related to a ship's blueprints.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipBlueprintRules
{
	[Serialize]
	public AtlasTextureParams AtlasTextureParams;

	[Serialize]
	public Material Material;

	[Serialize]
	public Material InvalidMaterial;

	[Serialize]
	public ExternalBlueprintWallRules ExternalWalls;

	[Serialize]
	public HashSet<ID<ProhibitCategory>> DrawProhibitedZoneCategories;

	public Texture[]? AtlasTextures;
}
