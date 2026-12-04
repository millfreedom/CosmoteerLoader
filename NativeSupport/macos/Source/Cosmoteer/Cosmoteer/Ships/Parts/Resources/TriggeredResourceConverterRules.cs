using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "TriggeredResourceConverter")]
internal class TriggeredResourceConverterRules : OperationalPartComponentRules
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ResourceConverterRules.ResourceInfo> From = new List<ResourceConverterRules.ResourceInfo>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ResourceConverterRules.ResourceInfo> To = new List<ResourceConverterRules.ResourceInfo>();

	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CheckResourceLimits;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OnlyUpdateToggleOnTrigger;

	[GenericConstructor]
	protected TriggeredResourceConverterRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("FromStorage", out var fromStorage))
		{
			From.Add(new ResourceConverterRules.ResourceInfo
			{
				Storage = fromStorage,
				Quantity = reader.ReadOptionalFromPath("FromQuantity", (ModifiableInt)1f, ReadFlags.None, (ProgressTracker?)null, (MemberInfo?)null),
				MinQuantityForConversion = reader.ReadOptionalFromPath<ModifiableInt>("MinFromQuantityForConversion", null)
			});
		}
		if (reader.TryReadFromPath<ID<PartComponentRules>>("ToStorage", out var toStorage))
		{
			To.Add(new ResourceConverterRules.ResourceInfo
			{
				Storage = toStorage,
				Quantity = reader.ReadOptionalFromPath("ToQuantity", (ModifiableInt)1f, ReadFlags.None, (ProgressTracker?)null, (MemberInfo?)null),
				MinQuantityForConversion = reader.ReadOptionalFromPath<ModifiableInt>("MinToQuantityForConversion", null),
				CheckAnticipatedCapacity = reader.ReadOptionalFromPath("CheckAnticipatedCapacity", defaultValue: false)
			});
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new TriggeredResourceConverter(this);
	}
}
