using System.Collections.Generic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// Stores rules for AI comms modules that provide crew for hire.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CrewProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class AICrewProviderModuleRules : AICommsModuleRules
{
	[Serialize]
	[PortableHash]
	public float CrewForHireFraction;

	[Serialize]
	[PortableHash]
	public List<(float FameRatio, int Cost)> CrewHireCostPerCrewRatio;

	[Serialize(Optional = true)]
	[PortableHash]
	public int CrewHireCostRoundToMultiple = 1;

	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public override AICommsModule CreateModule(AIParameters? parameters)
	{
		return new AICrewProviderModule(this);
	}
}
