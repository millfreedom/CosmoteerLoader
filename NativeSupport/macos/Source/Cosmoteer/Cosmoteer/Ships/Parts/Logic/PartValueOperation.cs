using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that performs a binary math operation on two value components and provides the result. 
/// </summary>
internal class PartValueOperation : PartComponent, IPartComponentValue, IComponentValueProvider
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

	public PartValueOperation(PartValueOperationRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoComponentValueProviderGui(gui, _valueOne, "One");
		PartDebugger.DoComponentValueProviderGui(gui, _valueTwo, "Two");
	}

	protected override void OnAddedToPart(Part part)
	{
		_valueOne = Rules.ValueOne.Get(part);
		_valueTwo = Rules.ValueTwo.Get(part);
		_valueOne.ValueChanged += OnValueChanged;
		_valueTwo.ValueChanged += OnValueChanged;
		OnValueChanged(null, EventArgs.Empty);
	}

	protected override void OnRemovedFromPart(Part part)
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
		Value = Mathx.Clamp(float.IsNaN(value) ? Rules.NaNFallbackValue : value, Rules.MinValue, Rules.MaxValue);
	}
}
