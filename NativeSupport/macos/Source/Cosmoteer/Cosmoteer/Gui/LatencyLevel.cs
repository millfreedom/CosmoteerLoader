using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores rules for a particular latency level.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class LatencyLevel
{
	[Serialize(Optional = true)]
	public Time MaxLatency = Time.PositiveInfinity;

	[Serialize]
	public ISprite Sprite;
}
