using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Construction;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SoftRepairRules
{
	[Serialize]
	[PortableHash]
	public SoftRepairType RepairType;
}
