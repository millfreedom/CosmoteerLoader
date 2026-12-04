using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Sensors;

/// <summary>
/// Stores rules for sensor components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Sensor")]
[ReflectivePortableHashing(Explicit = true)]
internal class SensorRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ModifiableFloat SightRadius;

	[Serialize]
	[PortableHash]
	public ModifiableFloat RadarRadius;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new Sensor(this);
	}
}
