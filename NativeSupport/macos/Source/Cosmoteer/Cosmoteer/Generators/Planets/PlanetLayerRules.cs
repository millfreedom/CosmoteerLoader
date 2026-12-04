using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// The base class for a single layer on a generated planet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[ReflectiveEditing(Explicit = true)]
[EditorInstantiateSubclasses]
internal abstract class PlanetLayerRules
{
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	[Serialize(Optional = true)]
	[Editable]
	public bool Enabled { get; set; } = true;

	[Serialize(Optional = true)]
	[Editable]
	public uint Seed { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public float Chance { get; set; } = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public float Scale { get; set; } = 0.9f;

	[Serialize(Optional = true)]
	[Editable]
	public uint LayerParamsSeed { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> LayerSpin { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	[Ranged(0.0, 1.0, HasSlider = true)]
	public float DiffuseDarkness { get; set; } = 0.96f;

	[Serialize(Optional = true)]
	[Editable]
	public float DarknessExponent { get; set; } = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public bool InvertDarkness { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	[Ranged(0.0, 1.0, HasSlider = true)]
	public float SpecularStrength { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public float SpecularShine { get; set; } = 5f;

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	public PlanetLayer? CreatePlanetLayer(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode)
	{
		seed ^= Seed;
		if (Chance > 0f && (Chance >= 1f || new FastRand(seed).Single() <= Chance))
		{
			return CreatePlanetLayerImpl(planetPixelSize, seed, heightmaps, cancellationToken, multiThreaded, overrideSampleMode);
		}
		return null;
	}

	/// <summary>
	/// Returns the name of this planet layer.
	/// </summary>
	public override string ToString()
	{
		if (string.IsNullOrWhiteSpace(Name))
		{
			return GetType().Name;
		}
		return Name;
	}

	/// <summary>
	/// Creates a new PlanetLayer with the specified seed.
	/// </summary>
	protected abstract PlanetLayer CreatePlanetLayerImpl(IntVector2 planetPixelSize, uint seed, IDictionary<string, Fast2DArray<float>?> heightmaps, CancellationToken cancellationToken, bool multiThreaded, TextureSampleMode? overrideSampleMode);
}
