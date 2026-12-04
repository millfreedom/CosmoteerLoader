using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules related to the "dialogue" system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class DialogueRules
{
	[Serialize]
	[PortableHash]
	public int SurrenderAreaCheckRadius;

	[Serialize]
	[PortableHash]
	public Time AISurrenderDuration;

	[Serialize]
	[PortableHash]
	public Time PlayerSurrenderDuration;

	[Serialize]
	[PortableHash]
	public float PlayerSurrenderCancelDistance;

	[Serialize]
	[PortableHash]
	public Time AIHailDuration;

	[Serialize]
	[PortableHash]
	public float SurrenderValidCheckBufferMult;

	[Serialize]
	[PortableHash]
	public int SurrenderPayoutRoundToMultiple;

	[Serialize]
	[PortableHash]
	public Time LastFireTimeToBeConsideredAttacking;

	[Serialize]
	[PortableHash]
	public float SurrenderFirepowerWeightExponent;

	[Serialize]
	[PortableHash]
	public float SurrenderShipCostWeightExponent;

	[Serialize]
	[PortableHash]
	public int PlayerSurrenderBaseCost;

	[Serialize]
	[PortableHash]
	public int PlayerWantedPayoffCost;

	[Serialize]
	[PortableHash]
	public int FameLostOnTruceBreak;

	[Serialize]
	[PortableHash]
	public Time AIInvincibilityOnSurrenderDuration;
}
