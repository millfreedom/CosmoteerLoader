using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for part components that convert from one type of resource to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceConverter")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceConverterRules : OperationalPartComponentRules
{
	/// <summary>
	/// Stores information about a particular kind of resource being converted from or to.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ResourceInfo
	{
		[Serialize]
		[PortableHash]
		public ID<PartComponentRules> Storage;

		[Serialize(Optional = true)]
		[PortableHash]
		public ModifiableInt Quantity = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public ModifiableInt? MinQuantityForConversion;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool CheckAnticipatedCapacity;
	}

	public static ID<float> LastConversionID = new ID<float>("LastConversion");

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ResourceInfo> From = new List<ResourceInfo>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ResourceInfo> To = new List<ResourceInfo>();

	[Serialize]
	[PortableHash]
	public ModifiableTime Interval;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime? InitialDelay;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? DelayTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime DelayAfterTrigger = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CheckResourceLimits;

	/// <summary>
	/// Reads a ResourceConverterRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ResourceConverterRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("FromStorage", out var fromStorage))
		{
			From.Add(new ResourceInfo
			{
				Storage = fromStorage,
				Quantity = reader.ReadOptionalFromPath("FromQuantity", (ModifiableInt)1f, ReadFlags.None, (ProgressTracker?)null, (MemberInfo?)null),
				MinQuantityForConversion = reader.ReadOptionalFromPath<ModifiableInt>("MinFromQuantityForConversion", null)
			});
		}
		if (reader.TryReadFromPath<ID<PartComponentRules>>("ToStorage", out var toStorage))
		{
			To.Add(new ResourceInfo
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
		return new ResourceConverter(this);
	}
}
