using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Rules for signalling that matching <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintNetworkValueOverlayRules" /> should be drawn. 
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "BlueprintNetworkOverlaySignal")]
internal class BlueprintNetworkOverlaySignalRules : PartComponentRules
{
	/// <summary>
	/// ID of the signal to send.
	/// </summary>
	[Serialize]
	public ID<BlueprintNetworkOverlaySignalRules> Signal;

	/// <summary>
	/// ID of the blueprint-available component to spread the network signal through.
	/// </summary>
	[Serialize]
	public ID<PartComponentRules> SignalThroughNode;
}
