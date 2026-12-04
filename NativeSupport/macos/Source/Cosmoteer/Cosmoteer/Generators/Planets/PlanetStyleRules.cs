using System.Collections.Generic;
using Cosmoteer.Generators.Textures;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// A collection of planet layers to together create a single style of planet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class PlanetStyleRules
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public readonly List<HeightMapGenerator?> HeightMaps = new List<HeightMapGenerator>();

	[Serialize(ReadContentOnly = true)]
	[Editable(ElementsPolymorphic = true)]
	public readonly List<PlanetLayerRules?> Layers = new List<PlanetLayerRules>();

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Spin = new Range<float>(0.0025f, 0.005f);

	/// <summary>
	/// Creates a new, default PlanetStyleRules.
	/// </summary>
	public PlanetStyleRules()
	{
		Layers.Add(new PlanetTextureGeneratorLayerRules());
	}

	/// <summary>
	/// Reads a new PlanetStyleRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlanetStyleRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
	}
}
