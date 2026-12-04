using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartValueOperation : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider
{
	private IComponentValueProvider? _valueOne;

	private IComponentValueProvider? _valueTwo;

	public new PartValueOperationRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueOperationRules>(base.Rules);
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

	public BlueprintPartValueOperation(PartValueOperationRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_valueOne = Rules.ValueOne.Get(part);
		_valueTwo = Rules.ValueTwo.Get(part);
		_valueOne.ValueChanged += OnValueChanged;
		_valueTwo.ValueChanged += OnValueChanged;
		OnValueChanged(null, EventArgs.Empty);
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		_valueOne.ValueChanged -= OnValueChanged;
		_valueTwo.ValueChanged -= OnValueChanged;
		_valueOne = null;
		_valueTwo = null;
	}

	private void OnValueChanged(object? _, EventArgs e)
	{
		float value = Rules.Operator switch
		{
			ValueOperator.Divide => _valueOne.Value / _valueTwo.Value, 
			ValueOperator.Power => Mathx.Pow(_valueOne.Value, _valueTwo.Value), 
			ValueOperator.Modulo => _valueOne.Value % _valueTwo.Value, 
			ValueOperator.Subtract => _valueOne.Value - _valueTwo.Value, 
			_ => throw new InvalidEnumArgumentException("Operator", (int)Rules.Operator, typeof(ValueOperator)), 
		};
		Value = (float.IsNaN(value) ? Rules.NaNFallbackValue : value);
	}
}
