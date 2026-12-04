using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Overlays;

/// <summary>
/// The base rules class for part components that render overlays when the part or its ship is selected.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class PartOverlayRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	public bool RenderWhenPartSelected = true;

	[Serialize(Optional = true)]
	public bool RenderWhenShipSelected = true;
}
