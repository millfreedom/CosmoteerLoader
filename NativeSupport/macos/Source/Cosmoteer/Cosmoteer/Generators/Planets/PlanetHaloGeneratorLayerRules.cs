using System.Collections.Generic;
using System.Threading;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated halo.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "HaloGenerator")]
[ReflectiveEditing(Explicit = true)]
internal class PlanetHaloGeneratorLayerRules : PlanetTextureGeneratorLayerRules
{
	[Serialize(Optional = true)]
	[Editable]
	public float OuterThickness { get; set; } = 0.1f;

	[Serialize(Optional = true)]
	[Editable]
	public float InnerThickness { get; set; } = 0.1f;

	[Serialize(Optional = true)]
	[Editable]
	public float AnimateSpeed { get; set; } = 1f;

	/// <summary>
	/// Initializes defaults.
	/// </summary>
	public PlanetHaloGeneratorLayerRules()
	{
		Material = ((GameApp.Rules.Planets != null) ? new Material(GameApp.Rules.Planets.DefaultHaloMaterial) : null);
		Generator.Layers.Clear();
		Generator.BaseColor = IntColor.White;
	}

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	protected override PlanetLayer CreatePlanetLayerImpl(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
	{
		return new PlanetHaloGeneratorLayer(this, planetPixelSize, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
	}
}
