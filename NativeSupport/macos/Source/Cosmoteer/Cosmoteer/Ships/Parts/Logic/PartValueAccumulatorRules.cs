using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartValueAccumulator" />.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueAccumulator")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueAccumulatorRules : OperationalPartComponentRules
{
	public enum AccumulatorBehaviour
	{
		Nothing,
		Dissipate,
		Reset
	}

	public enum TriggerOperation
	{
		Accumulate,
		Dissipate,
		Set,
		MultiplyFromBase
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class AccumulationTriggerRules
	{
		/// <summary>
		/// The <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentTrigger" /> that triggers this accumulation instance.
		/// </summary>
		[Serialize]
		[PortableHash]
		public ComponentTriggerReferenceRules Trigger;

		/// <summary>
		/// The value to use for accumulating, dissipating, or setting on being triggered.
		/// </summary>
		[Serialize]
		[PortableHash]
		public ModifiableFloat Value;

		/// <summary>
		/// Whether this trigger acts as accumulation, dissipation, or directly sets the value.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public TriggerOperation Operation;

		/// <summary>
		/// Whether this trigger activates when the accumulator is on.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowWhenOn = true;

		/// <summary>
		/// Whether this trigger activates when the accumulator is off.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowWhenOff = true;

		/// <summary>
		/// Whether this trigger activates when the accumulator is operational.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowWhenOperational = true;

		/// <summary>
		/// Whether this trigger activates when the accumulator is non-operational.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowWhenNonOperational = true;
	}

	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> that determines the operational state of the accumulator.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AccumulatingToggle;

	/// <summary>
	/// The value the accumulator starts at and moves towards when toggle off.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float BaseValue;

	/// <summary>
	/// The rate at which the value accumulates when toggled on.
	/// </summary>
	/// <remarks>Can be negative</remarks>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat AccumulationRate = 0f;

	/// <summary>
	/// The rate at which the value moves towards <see cref="F:Cosmoteer.Ships.Parts.Logic.PartValueAccumulatorRules.BaseValue" /> when toggled off. 
	/// </summary>
	/// <remarks>The expected value is positive.</remarks>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DissipationRate = 0f;

	/// <summary>
	/// The accumulator's behaviour while it is non-operational.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public AccumulatorBehaviour NonOperationalBehaviour;

	/// <summary>
	/// The lowest value that the accumulator can reach.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? MinValue;

	/// <summary>
	/// The highest value that the accumulator can reach.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? MaxValue;

	/// <summary>
	/// Discrete value modification triggers.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public AccumulationTriggerRules[]? AccumulationTriggers;

	public override PartComponent CreateComponent()
	{
		return new PartValueAccumulator(this);
	}
}
