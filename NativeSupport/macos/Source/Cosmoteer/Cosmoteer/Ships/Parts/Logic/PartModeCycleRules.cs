using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part mode cycle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ModeCycle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartModeCycleRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? IncrementTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? DecrementTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int> ModeRange = new Range<int>(0, 1);

	[Serialize(Optional = true)]
	[PortableHash]
	public int? StartingMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Clamp;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartModeCycle(this);
	}
}
