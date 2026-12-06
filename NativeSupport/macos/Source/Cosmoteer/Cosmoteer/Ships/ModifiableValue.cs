using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Reflection;
using Cosmoteer.Bullets;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores a value that can be modified by buffs and statuses.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class ModifiableValue<T> where T : struct, IMinMaxValue<T>
{
	/// <summary>
	/// The unmodified value.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public T BaseValue;

	/// <summary>
	/// The modifiers that apply to this value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ValueModifier[]? Modifiers;

	/// <summary>
	/// The minimum result for the modified value.
	/// </summary>
	[Serialize(Optional = true, InheritMember = true)]
	[PortableHash]
	public T MinValue = T.MinValue;

	/// <summary>
	/// The maximum result for the modified value.
	/// </summary>
	[Serialize(Optional = true, InheritMember = true)]
	[PortableHash]
	public T MaxValue = T.MaxValue;

	/// <summary>
	/// Whether this value can be modified.
	/// </summary>
	[MemberNotNullWhen(true, "Modifiers")]
	public bool IsModifiable
	{
		[MemberNotNullWhen(true, "Modifiers")]
		get
		{
			ValueModifier[]? modifiers = Modifiers;
			if (modifiers == null)
			{
				return false;
			}
			return modifiers.Length != 0;
		}
	}

	/// <summary>
	/// Whether this is a non-modifiable default value.
	/// </summary>
	public bool IsDefault
	{
		get
		{
			if (BaseValue.Equals(default(T)))
			{
				return !IsModifiable;
			}
			return false;
		}
	}

	protected ModifiableValue(T value)
	{
		BaseValue = value;
	}

	[ObjectTextConstructor]
	protected ModifiableValue(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ObjectTextSerializer s2 = s;
		IOTNode source2 = source;
		MemberInfo member2 = member;
		ModifiableValue<T> modifiableValue = this;
		if (source2 is OTFieldNode)
		{
			BaseValue = s2.Read<T>(source2, ReadFlags.None, null, member2);
			return;
		}
		s2.ReflectiveRead(source2, this, forceNoOption: false, progressTracker, member2);
		if (Modifiers == null)
		{
			_TryReadInlineModifierData();
		}
		void _TryReadInlineModifierData()
		{
			List<ValueModifier> modifiers = new List<ValueModifier>(2);
			_TryReadInlineBuffData(modifiers);
			_TryReadInlineStatusData(modifiers);
			_TryReadInlineEffectScaleData(modifiers);
			if (modifiers.Count > 0)
			{
				Modifiers = modifiers.ToArray();
			}
			void _TryReadInlineBuffData(List<ValueModifier> list)
			{
				if (s2.TryReadFromPath<ID<BuffType>>(source2, "BuffType", out var buffId, ReadFlags.None, null, member2))
				{
					ValueModificationMode modificationMode = s2.ReadOptionalFromPath(source2, "BuffMode", ValueModificationMode.Replace, ReadFlags.None, null, member2);
					float minValue = s2.ReadOptionalFromPath(source2, "BuffMinValue", ConvertToFloat(MinValue), ReadFlags.None, null, member2);
					float maxValue = s2.ReadOptionalFromPath(source2, "BuffMaxValue", ConvertToFloat(MaxValue), ReadFlags.None, null, member2);
					list.Add(new BuffModifier(buffId)
					{
						ModificationMode = modificationMode,
						MinValue = minValue,
						MaxValue = maxValue
					});
				}
			}
			void _TryReadInlineEffectScaleData(List<ValueModifier> list)
			{
				if (s2.TryReadFromPath<float>(source2, "EffectScaleExponent", out var exponent, ReadFlags.None, null, member2))
				{
					list.Add(new EffectScaleModifier
					{
						Exponent = exponent,
						ModificationMode = s2.ReadOptionalFromPath(source2, "EffectScaleMode", ValueModificationMode.Multiply, ReadFlags.None, null, member2),
						MinValue = ConvertToFloat(MinValue),
						MaxValue = ConvertToFloat(MaxValue)
					});
				}
			}
			void _TryReadInlineStatusData(List<ValueModifier> list)
			{
				if (s2.TryReadFromPath<ID<StatusType>>(source2, "StatusType", out var statusId, ReadFlags.None, null, member2))
				{
					ValueModificationMode modificationMode = s2.ReadOptionalFromPath(source2, "StatusMode", ValueModificationMode.Replace, ReadFlags.None, null, member2);
					float minValue = s2.ReadOptionalFromPath(source2, "StatusMinValue", ConvertToFloat(MinValue), ReadFlags.None, null, member2);
					float maxValue = s2.ReadOptionalFromPath(source2, "StatusMaxValue", ConvertToFloat(MaxValue), ReadFlags.None, null, member2);
					list.Add(new StatusModifier(statusId)
					{
						ModificationMode = modificationMode,
						MinValue = minValue,
						MaxValue = maxValue
					});
				}
			}
		}
	}

	/// <summary>
	/// Returns the modified value using a part's buffs and statuses.
	/// </summary>
	public T GetValue(Part? part, float effectScale)
	{
		return GetValue(part?.Buffs, part?.Statuses, null, effectScale);
	}

	public T GetValue(BlueprintPart? part, float effectScale)
	{
		return GetValue(part?.Buffs, null, null, effectScale);
	}

	public T GetValue(Bullet? bullet, float effectScale)
	{
		return GetValue(bullet?.Buffs, null, null, effectScale);
	}

	public T GetValue(HitEffectParams? effectParams)
	{
		return GetValue(effectParams?.Buffs, effectParams?.Statuses, null, effectParams?.EffectScale ?? 1f);
	}

	public T GetValue(MediaEffectParams? effectParams)
	{
		return GetValue(effectParams?.Buffs, effectParams?.Statuses, null, effectParams?.Intensity ?? 1f);
	}

	public T GetValue(IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, IConditionalValueSource<float>>? statuses, IReadOnlyDictionary<ID<float>, float>? namedValues, float effectScale)
	{
		return this.GetValue<IConditionalValueSource<float>>(buffs, statuses, namedValues, effectScale);
	}

	/// <summary>
	/// Returns the modified value using <paramref name="buffs" /> and <paramref name="statuses" />.
	/// </summary>
	public T GetValue<TStatus>(IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, TStatus>? statuses, IReadOnlyDictionary<ID<float>, float>? namedValues, float effectScale) where TStatus : IConditionalValueSource<float>
	{
		if (Modifiers == null || Modifiers.Length == 0)
		{
			return BaseValue;
		}
		return GetValueInternal<TStatus>(ValueModificationData.Create(buffs, statuses, namedValues, effectScale));
	}

	public T GetValue<TStatus>(in ValueModificationData<TStatus> data) where TStatus : IConditionalValueSource<float>
	{
		if (Modifiers == null || Modifiers.Length == 0)
		{
			return BaseValue;
		}
		return GetValueInternal(in data);
	}

	/// <summary>
	/// Returns whether the value can be modified by a <see cref="T:Cosmoteer.Ships.Buffs.BuffType" />.
	/// </summary>
	public bool IsModifiedBy(BuffType buffType)
	{
		if (!IsModifiable)
		{
			return false;
		}
		for (int i = 0; i < Modifiers.Length; i++)
		{
			if (Modifiers[i] is BuffModifier buffModifier && buffModifier.BuffType == buffType)
			{
				return true;
			}
		}
		return false;
	}

	public bool IsModifiedBy(StatusType statusType)
	{
		if (!IsModifiable)
		{
			return false;
		}
		for (int i = 0; i < Modifiers.Length; i++)
		{
			if (Modifiers[i] is StatusModifier statusModifier && statusModifier.StatusType == statusType)
			{
				return true;
			}
		}
		return false;
	}

	private T GetValueInternal<TStatus>(in ValueModificationData<TStatus> data) where TStatus : IConditionalValueSource<float>
	{
		float result = ConvertToFloat(BaseValue);
		for (int i = 0; i < Modifiers.Length; i++)
		{
			result = Modifiers[i].GetValue(result, in data);
		}
		result = Mathx.Clamp(result, ConvertToFloat(MinValue), ConvertToFloat(MaxValue));
		return ConvertFromFloat(result);
	}

	protected abstract float ConvertToFloat(T value);

	protected abstract T ConvertFromFloat(float value);
}
