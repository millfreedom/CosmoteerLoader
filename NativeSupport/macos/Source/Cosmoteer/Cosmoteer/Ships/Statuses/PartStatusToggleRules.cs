using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatusToggle")]
internal class PartStatusToggleRules : PartComponentRules
{
	[PortableHash]
	public StatusType StatusType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinStatusValue = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxStatusValue = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	[GenericConstructor]
	protected PartStatusToggleRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		ID<StatusType> statusTypeID = reader.ReadFromPath<ID<StatusType>>("StatusType");
		StatusType = GameApp.Rules.Statuses[statusTypeID];
	}

	public override PartComponent CreateComponent()
	{
		return new PartStatusToggle(this);
	}
}
