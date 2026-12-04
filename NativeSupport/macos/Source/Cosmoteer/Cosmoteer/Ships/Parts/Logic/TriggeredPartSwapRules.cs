using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for TriggerPartSwap components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TriggeredPartSwap")]
[ReflectivePortableHashing(Explicit = true)]
internal class TriggeredPartSwapRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize]
	[PortableHash]
	public ID<PartRules> NewPartID;

	[Serialize]
	[PortableHash]
	public IntVector2 NewPartLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public int NewPartRotation;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NewPartFlip;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InheritHealthFraction;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat NewPartHealthFraction = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartsManager.CrewAction CrewAction;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InheritResources;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new TriggeredPartSwap(this);
	}
}
