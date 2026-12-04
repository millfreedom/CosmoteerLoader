using System.Collections.Generic;
using System.Threading;
using Cosmoteer.Generators.Textures;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated texture.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TextureGenerator")]
[ReflectiveEditing(Explicit = true)]
internal class PlanetTextureGeneratorLayerRules : PlanetLayerRules
{
	[Serialize(ReadContentOnly = true, Optional = true)]
	[Editable]
	public TextureGenerator Generator { get; } = new TextureGenerator();

	[Serialize(ReadContentOnly = true, Optional = true)]
	[Editable]
	public TextureGenerator NormalsGenerator { get; } = new TextureGenerator();

	[Serialize]
	[Editable]
	public Material Material { get; set; } = (GameApp.Rules.Planets != null) ? new Material(GameApp.Rules.Planets.DefaultPlanetMaterial) : null;

	/// <summary>
	/// Initializes defaults.
	/// </summary>
	public PlanetTextureGeneratorLayerRules()
	{
		PerlinTextureLayer defaultLayer = new PerlinTextureLayer();
		defaultLayer.PerlinNoise.GridSize = new Vector2(8f, 4f);
		defaultLayer.PerlinNoise.Repeat = new IntVector2(8, 0);
		Generator.Layers.Add(defaultLayer);
		Generator.SampleMode = TextureSampleMode.Linear;
		NormalsGenerator.BaseColor = new IntColor(127, 127, byte.MaxValue);
		NormalsGenerator.SampleMode = TextureSampleMode.Linear;
	}

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	protected override PlanetLayer CreatePlanetLayerImpl(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
	{
		planetPixelSize.X *= 2;
		return new PlanetTextureGeneratorLayer(this, planetPixelSize, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
	}
}
