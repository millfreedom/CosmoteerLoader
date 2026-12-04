using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Statuses;

namespace Cosmoteer.Ships;

internal static class ValueModificationData
{
	public static ValueModificationData<IConditionalValueSource<float>> Default { get; } = new ValueModificationData<IConditionalValueSource<float>>
	{
		Buffs = null,
		Statuses = null,
		NamedValues = null,
		EffectScale = 1f
	};

	public static ValueModificationData<TStatusValue> Create<TStatusValue>(IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, TStatusValue>? statuses, IReadOnlyDictionary<ID<float>, float>? namedValues, float effectScale) where TStatusValue : IConditionalValueSource<float>
	{
		return new ValueModificationData<TStatusValue>
		{
			Buffs = buffs,
			Statuses = statuses,
			NamedValues = namedValues,
			EffectScale = effectScale
		};
	}

	public static ValueModificationData<IConditionalValueSource<float>> Create(IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, IConditionalValueSource<float>>? statuses, IReadOnlyDictionary<ID<float>, float>? namedValues, float effectScale)
	{
		return new ValueModificationData<IConditionalValueSource<float>>
		{
			Buffs = buffs,
			Statuses = statuses,
			NamedValues = namedValues,
			EffectScale = effectScale
		};
	}
}
internal struct ValueModificationData<TStatusValue> where TStatusValue : IConditionalValueSource<float>
{
	public required IReadOnlyDictionary<BuffType, float>? Buffs;

	public required IReadOnlyDictionary<StatusType, TStatusValue>? Statuses;

	public required IReadOnlyDictionary<ID<float>, float>? NamedValues;

	public required float EffectScale;
}
