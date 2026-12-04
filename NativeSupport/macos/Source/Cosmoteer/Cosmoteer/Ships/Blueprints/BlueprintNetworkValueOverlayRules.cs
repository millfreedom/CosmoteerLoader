using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Rules for drawing a value over a part when receiving a signal through the part-network.
/// Solely displayed by the <see cref="T:Cosmoteer.Ships.Blueprints.Graphics.NetworkPortBlueprintOverlayRenderer" />.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "BlueprintNetworkValueOverlay")]
internal class BlueprintNetworkValueOverlayRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public Color? BorderColor;

	[Serialize(Optional = true)]
	public Color? FillColor;

	[Serialize]
	public ID<PartComponentRules> ValueSource;

	[Serialize]
	public string FormatKey;

	[Serialize(Optional = true)]
	public float ValueScale = 1f;

	/// <summary>
	/// The collection of signal IDs that can activate the value overlay.
	/// </summary>
	[Serialize]
	public ID<BlueprintNetworkOverlaySignalRules>[] ValidSignals;

	/// <summary>
	/// Whether signals upstream from the <see cref="F:Cosmoteer.Ships.Blueprints.BlueprintNetworkValueOverlayRules.SignalThroughNode" /> subnetwork are valid.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowUpstreamSignals;

	/// <summary>
	/// Whether signals downstream from (visible to) the <see cref="F:Cosmoteer.Ships.Blueprints.BlueprintNetworkValueOverlayRules.SignalThroughNode" /> subnetwork are valid.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowDownstreamSignals = true;

	/// <summary>
	/// ID of the blueprint-available component to receive the network signal from.
	/// </summary>
	[Serialize]
	public ID<PartComponentRules> SignalThroughNode;

	/// <summary>
	/// Whether this value overlay should be drawn regardless of signal when the part is hovered in build mode.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DrawOnHover;
}
