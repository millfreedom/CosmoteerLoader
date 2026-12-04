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
/// A planet layer that renders animated waves by lerping between normal maps.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "WavesGenerator")]
[ReflectiveEditing(Explicit = true)]
internal class PlanetWavesGeneratorLayerRules : PlanetLayerRules
{
	[Serialize(Optional = true)]
	[Editable]
	public float Interval = 1f;

	[Serialize(ReadContentOnly = true, Optional = true)]
	[Editable]
	public TextureGenerator Generator { get; } = new TextureGenerator();

	[Serialize(ReadContentOnly = true, Optional = true)]
	[Editable]
	public List<TextureGenerator> NormalsGenerators { get; } = new List<TextureGenerator>();

	[Serialize]
	[Editable]
	public Material Material { get; set; } = (GameApp.Rules.Planets != null) ? new Material(GameApp.Rules.Planets.DefaultWavesMaterial) : null;

	/// <summary>
	/// Initializes defaults.
	/// </summary>
	public PlanetWavesGeneratorLayerRules()
	{
		Generator.SampleMode = TextureSampleMode.Linear;
		TextureGenerator tg1 = new TextureGenerator
		{
			SampleMode = TextureSampleMode.Linear,
			BaseColor = new IntColor(127, 127, byte.MaxValue)
		};
		NormalsGenerators.Add(tg1);
		TextureGenerator tg2 = new TextureGenerator
		{
			SampleMode = TextureSampleMode.Linear,
			BaseColor = new IntColor(127, 127, byte.MaxValue)
		};
		NormalsGenerators.Add(tg2);
	}

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	protected override PlanetLayer CreatePlanetLayerImpl(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
	{
		planetPixelSize.X *= 2;
		return new PlanetWavesGeneratorLayer(this, planetPixelSize, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
	}
}
