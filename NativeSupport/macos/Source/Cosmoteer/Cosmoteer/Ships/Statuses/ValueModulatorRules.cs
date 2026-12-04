using System.ComponentModel;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class ValueModulatorRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueFilter? StatusFilter;

	[Serialize]
	[PortableHash]
	public SimpleValueModificationMode ModificationMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ScaleByDeltaTime = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueType OutputValueType;

	[PortableHash]
	public abstract Range<float> AffectedValueRange { get; set; }

	public bool IsValidFor(in ValueModulationData data)
	{
		if (AffectsValue(data.Value))
		{
			if (StatusFilter != null)
			{
				return StatusFilter.IsMatch(data.Statuses);
			}
			return true;
		}
		return false;
	}

	public bool AffectsValue(float value)
	{
		if (value >= AffectedValueRange.Min)
		{
			return value < AffectedValueRange.Max;
		}
		return false;
	}

	public float ModulateValue(in ValueModulationData data)
	{
		float modifier = StatusType.ConvertValue(GetModifierValue(in data), OutputValueType, StatusValueType.Raw, data.ValueRange);
		return ModificationMode switch
		{
			SimpleValueModificationMode.Replace => Replace(in data, modifier), 
			SimpleValueModificationMode.Add => Add(in data, modifier), 
			SimpleValueModificationMode.Subtract => Add(in data, 0f - modifier), 
			SimpleValueModificationMode.Multiply => Multiply(in data, modifier), 
			SimpleValueModificationMode.Divide => Divide(in data, modifier), 
			_ => throw new InvalidEnumArgumentException("ModificationMode"), 
		};
	}

	private static float ScaleMultiplier(float value, float scale)
	{
		float sign = Mathx.Sign(value);
		return (value - sign) * scale + sign;
	}

	private float Replace(in ValueModulationData data, float modifierValue)
	{
		return Mathx.UnclampedLerp(modifierValue, data.Value, data.ValueResistance);
	}

	private float Add(in ValueModulationData data, float modifierValue)
	{
		float resistanceModifier = 0f - (data.ValueResistance - 1f);
		return data.Value + (ScaleByDeltaTime ? (modifierValue * (float)data.DeltaTime) : modifierValue) * resistanceModifier;
	}

	private float Multiply(in ValueModulationData data, float modifierValue)
	{
		float resistanceModifier = 0f - (data.ValueResistance - 1f);
		return data.Value * (ScaleByDeltaTime ? ScaleMultiplier(modifierValue, data.DeltaTime) : modifierValue) * resistanceModifier;
	}

	private float Divide(in ValueModulationData data, float modifierValue)
	{
		float resistanceModifier = 0f - (data.ValueResistance - 1f);
		return data.Value / (ScaleByDeltaTime ? ScaleMultiplier(modifierValue, data.DeltaTime) : modifierValue) * resistanceModifier;
	}

	protected abstract float GetModifierValue(in ValueModulationData data);
}
