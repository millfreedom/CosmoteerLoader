using System.ComponentModel;
using System.Numerics;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BaseStatusApplicationEffectRules : HitEffectRules
{
	/// <summary>
	/// The chance for the effect to apply a status.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat StatusChance = 1f;

	/// <summary>
	/// The <see cref="F:Cosmoteer.Simulation.HitEffects.BaseStatusApplicationEffectRules.StatusType" /> to apply.
	/// </summary>
	[PortableHash]
	public StatusType StatusType;

	/// <summary>
	/// The duration of applied statuses.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> StatusDuration = new Range<ModifiableFloat>(-1f);

	/// <summary>
	/// The duration provided to newly applied status instances only.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? InitialStatusDuration;

	/// <summary>
	/// The value given to applied statuses.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> StatusValue = new Range<ModifiableFloat>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat MaxStatusValue = new ModifiableFloat(float.MaxValue);

	/// <summary>
	/// How the status value is interpreted
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueType ValueType;

	/// <summary>
	/// The filter a hit must pass to apply a status.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy);

	[GenericConstructor]
	protected BaseStatusApplicationEffectRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		ID<StatusType> statusTypeID = reader.ReadFromPath<ID<StatusType>>("StatusType");
		StatusType = null;
		Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeID, (StatusType statusType) =>
		{
			StatusType = statusType;
		});
	}

	protected float GetValue(HitEffectParams effectParams)
	{
		float value = EvaluateRangedValue<ModifiableFloat, float>(StatusValue, effectParams, effectParams.Sim.Rand);
		return ValueType switch
		{
			StatusValueType.Raw => value, 
			StatusValueType.Interpolated => Mathx.Lerp(StatusType.ValueClampRange, value), 
			_ => throw new InvalidEnumArgumentException("ValueType"), 
		};
	}

	protected float GetMaxValue(HitEffectParams effectParams)
	{
		return ValueType switch
		{
			StatusValueType.Raw => MaxStatusValue.GetValue(effectParams), 
			StatusValueType.Interpolated => Mathx.Lerp(StatusType.ValueClampRange, MaxStatusValue.GetValue(effectParams)), 
			_ => throw new InvalidEnumArgumentException("ValueType"), 
		};
	}

	protected float GetDuration(HitEffectParams effectParams)
	{
		return EvaluateRangedValue<ModifiableFloat, float>(StatusDuration, effectParams, effectParams.Sim.Rand);
	}

	protected static T EvaluateRangedValue<TModifiable, T>(Range<TModifiable> range, HitEffectParams effectParams, Rand r) where TModifiable : ModifiableValue<T> where T : struct, IMinMaxValue<T>, IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T>, IMultiplyOperators<T, float, T>
	{
		if (!range.IsRanged)
		{
			return range.Min.GetValue(effectParams);
		}
		T min = range.Min.GetValue(effectParams);
		T max = range.Max.GetValue(effectParams);
		return Mathx.Lerp(min, max, r.Single());
	}
}
