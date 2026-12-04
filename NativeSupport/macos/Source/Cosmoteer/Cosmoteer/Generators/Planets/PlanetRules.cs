using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Planets;

/// <summary>
/// Stores general rules for all planets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PlanetRules
{
	[Serialize]
	[ParallelDeserialize]
	public readonly Dictionary<ID<PlanetStyleRules>, PlanetStyleRules> Styles;

	[Serialize]
	public readonly Material DefaultPlanetMaterial;

	[Serialize]
	public readonly Material DefaultWavesMaterial;

	[Serialize]
	public readonly Material DefaultHaloMaterial;

	[Serialize]
	public readonly Material DefaultRingMaterial;
}
