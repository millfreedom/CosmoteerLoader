using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartMultiValue : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider
{
	private readonly IPartComponentValue?[]? _values;

	public new PartMultiValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartMultiValueRules>(base.Rules);
		}
	}

	public float Value
	{
		get;
		private set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler<EventArgs>? ValueChanged;

	public BlueprintPartMultiValue(PartMultiValueRules rules)
		: base(rules)
	{
		if (rules.Values != null)
		{
			_values = new IPartComponentValue[rules.Values.Length];
		}
	}

	protected sealed override void OnAddedToPart(BlueprintPart part)
	{
		if (Rules.Values != null)
		{
			for (int i = 0; i < Rules.Values.Length; i++)
			{
				ref IPartComponentValue value = ref _values[i];
				value = part.GetComponent<IPartComponentValue>(Rules.Values[i]);
				OnValueAdded(value);
			}
			OnValuesUpdated();
		}
	}

	protected sealed override void OnRemovedFromPart(BlueprintPart part)
	{
		if (_values != null)
		{
			for (int i = 0; i < _values.Length; i++)
			{
				ref IPartComponentValue value = ref _values[i];
				OnValueRemoved(value);
				value = null;
			}
		}
	}

	private float CalculateValue()
	{
		float value = Rules.Mode switch
		{
			MultiValueMode.Add => CombineValues(0f, (float v1, float v2) => v1 + v2), 
			MultiValueMode.Multiply => CombineValues(1f, (float v1, float v2) => v1 * v2), 
			MultiValueMode.Min => CombineValues(float.PositiveInfinity, Mathx.Min), 
			MultiValueMode.Max => CombineValues(float.NegativeInfinity, Mathx.Max), 
			MultiValueMode.Average => CombineValues(0f, (float v1, float v2) => v1 + v2) / (float)(_values?.Length ?? 1), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (Rules.Abs)
		{
			value = Mathx.Abs(value);
		}
		if (Rules.Invert)
		{
			value = 1f - value;
		}
		if (Rules.OneOver)
		{
			value = 1f / value;
		}
		if (Rules.Negate)
		{
			value = 0f - value;
		}
		return value;
	}

	/// <summary>
	/// Combines all the values using the specified initial value and combine function.
	/// </summary>
	private float CombineValues(float initValue, Func<float, float, float> combine)
	{
		float value = initValue;
		if (_values != null)
		{
			for (int i = 0; i < _values.Length; i++)
			{
				value = combine(value, _values[i].Value);
			}
		}
		return value;
	}

	private void OnValueAdded(IPartComponentValue value)
	{
		value.ValueChanged += OnValueChanged;
	}

	private void OnValueRemoved(IPartComponentValue value)
	{
		value.ValueChanged -= OnValueChanged;
	}

	private void OnValueChanged(object? sender, EventArgs? e)
	{
		OnValuesUpdated();
	}

	private void OnValuesUpdated()
	{
		Value = CalculateValue();
	}
}
