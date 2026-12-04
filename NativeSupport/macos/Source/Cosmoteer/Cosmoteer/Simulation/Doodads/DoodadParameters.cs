using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// The base class for objects that contain dynamic parameters for doodads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class DoodadParameters
{
}
