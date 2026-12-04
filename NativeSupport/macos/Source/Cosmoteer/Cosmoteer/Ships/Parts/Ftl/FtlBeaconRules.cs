using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Ftl;

/// <summary>
/// Stores rules for sensor components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlBeacon")]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlBeaconRules : OperationalPartComponentRules
{
	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new FtlBeacon(this);
	}
}
