using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// Stores rules for AI comms modules that permit dialogue.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Dialogue")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIDialogueModuleRules : AICommsModuleRules
{
	[Serialize]
	[PortableHash]
	public float DefaultChanceToConsiderSurrenderingToPlayer;

	[Serialize]
	[PortableHash]
	public float ChanceToConsiderAcceptingSurrenderFromPlayer;

	[Serialize]
	[PortableHash]
	public float ChanceToConsiderOfferingSurrender;

	[Serialize]
	[PortableHash]
	public float ChanceToConsiderDemandingSurrender;

	[Serialize]
	[PortableHash]
	public Range<float> ValueRatioDifferenceRangeToSurrender;

	[Serialize]
	[PortableHash]
	public float PlayerSurrenderPayoutMultiple;

	[Serialize]
	[PortableHash]
	public float AISurrenderPayoutMultiple;

	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public override AICommsModule CreateModule(AIParameters? parameters)
	{
		return new AIDialogueModule(this);
	}
}
