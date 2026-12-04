using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores rules for the networking logic.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class NetworkRules
{
	[Serialize]
	[PortableHash]
	public float InputTicksPerSecond;

	[Serialize]
	[PortableHash]
	public int MinInputTickDelay;

	[Serialize]
	[PortableHash]
	public int MaxInputTickDelay;

	[Serialize]
	[PortableHash]
	public float InputTickDelayLatencyFactor;
}
