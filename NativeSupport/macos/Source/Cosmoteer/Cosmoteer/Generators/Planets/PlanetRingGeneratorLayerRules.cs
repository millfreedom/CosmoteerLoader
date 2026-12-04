using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A planet layer that renders a procedurally-generated ring.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RingGenerator")]
[ReflectiveEditing(Explicit = true)]
internal class PlanetRingGeneratorLayerRules : PlanetTextureGeneratorLayerRules
{
	[Serialize(Optional = true)]
	[Editable]
	public float RingThickness { get; set; } = 0.2f;

	[Serialize(Optional = true)]
	[Editable]
	public IntVector2 Resolution { get; set; } = new IntVector2(1, 128);

	[Serialize(Optional = true)]
	[Editable]
	public Range<Angle> Tilt { get; set; } = Halfling.Geometry.Angle.FromDegrees(45f);

	[Serialize(Optional = true)]
	[Editable]
	public Range<Angle> Angle { get; set; } = new Range<Angle>(0f, Halfling.Geometry.Angle.ThreeSixty);

	[Serialize(Optional = true)]
	[Editable]
	public float ShadowSphereRadius { get; set; } = 0.9f;

	[Serialize(Optional = true)]
	[Editable]
	public float Penumbra { get; set; } = 0.3f;

	/// <summary>
	/// Initializes defaults.
	/// </summary>
	public PlanetRingGeneratorLayerRules()
	{
		Material = ((GameApp.Rules.Planets != null) ? new Material(GameApp.Rules.Planets.DefaultRingMaterial) : null);
	}

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	protected override PlanetLayer CreatePlanetLayerImpl(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
	{
		return new PlanetRingGeneratorLayer(this, Resolution, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
	}
}
