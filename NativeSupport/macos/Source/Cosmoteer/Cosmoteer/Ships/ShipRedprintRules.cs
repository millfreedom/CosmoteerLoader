using System.Collections.Generic;
using Cosmoteer.Ships.Rendering;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores rules related to a ship's redprints.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipRedprintRules
{
	[Serialize]
	public Material Material;

	[Serialize]
	public AtlasTextureParams RepairIndicatorAtlasTextureParams;

	[Serialize]
	public Material IndicatorsMaterial;

	[Serialize]
	public AtlasSprite RepairIndicatorSprite;

	[Serialize]
	public AtlasSprite RepairingIndicatorSprite;

	public Texture[]? AtlasTextures;

	public Texture[]? IndicatorsAtlasTextures;

	/// <summary>
	/// Returns all of the atlas sprites for the indicators atlas.
	/// </summary>
	public IEnumerable<AtlasSprite> GetIndicatorsAtlasSprites()
	{
		yield return RepairIndicatorSprite;
		yield return RepairingIndicatorSprite;
	}
}
