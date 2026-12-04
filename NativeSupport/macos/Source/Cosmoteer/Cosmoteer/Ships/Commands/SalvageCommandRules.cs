using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for salvage commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SalvageCommandRules : BaseFollowCommandRules
{
	[Serialize]
	[PortableHash]
	public float DistRadiusFactor;

	[Serialize]
	[PortableHash]
	public float QueueSalvageDistanceAsRadiusFraction;

	[Serialize]
	public Color CommandColor;
}
