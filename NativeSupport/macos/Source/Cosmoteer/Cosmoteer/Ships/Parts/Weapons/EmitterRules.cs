using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// The base class for rules for emitters that attach to weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class EmitterRules : OperationalChainablePartComponentRules
{
	/// <summary>
	/// Stores the resource usage for a particular resource source.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ResourceUsageRules
	{
		[Serialize]
		[PortableHash]
		public ID<PartComponentRules> ResourceStorage;

		[Serialize(Optional = true)]
		[PortableHash]
		public ModifiableInt ResourcesUsed = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public ModifiableInt? MinResourcesUsed;
	}

	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules? FireTrigger;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules>? GetTargetFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime FireDelay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? DynamicDelayPredictor;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ResourceUsageRules> ResourceUsage = new List<ResourceUsageRules>();

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Recoil = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableInt> Burst = new Range<ModifiableInt>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat BurstDelay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableInt> Pellets = new Range<ModifiableInt>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseResourcePerShotInBurst;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ResourceScaleFactor;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RevealsShip = true;

	/// <summary>
	/// Reads an EmitterRules from the specified GenericSerialReader.
	/// </summary>
	protected EmitterRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("ResourceStorage", out var resourceStorage))
		{
			ResourceUsage.Add(new ResourceUsageRules
			{
				ResourceStorage = resourceStorage,
				ResourcesUsed = reader.ReadFromPath<ModifiableInt>("ResourcesUsed"),
				MinResourcesUsed = reader.ReadOptionalFromPath<ModifiableInt>("MinResourcesUsed", null)
			});
		}
	}

	/// <summary>
	/// Returns the maximum effective range of the emitted armament.
	/// </summary>
	public abstract float GetRange<TStatusValue>(in ValueModificationData<TStatusValue> data) where TStatusValue : IConditionalValueSource<float>;

	/// <summary>
	/// Returns the ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public abstract float GetIdealRange<TStatusValue>(float targetRadius, in ValueModificationData<TStatusValue> data) where TStatusValue : IConditionalValueSource<float>;
}
