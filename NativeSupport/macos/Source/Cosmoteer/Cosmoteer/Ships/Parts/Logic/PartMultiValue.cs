using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that combines multiple other value components into a single value component.
/// </summary>
internal class PartMultiValue : BasePartMultiValue, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Gets the rules for this part multi value component.
	/// </summary>
	public new PartMultiValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartMultiValueRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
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

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new part multi value component.
	/// </summary>
	public PartMultiValue(PartMultiValueRules rules)
		: base(rules)
	{
	}

	protected override void OnValueAdded(IPartComponentValue value)
	{
		value.ValueChanged += OnValueChanged;
	}

	protected override void OnValueRemoved(IPartComponentValue value)
	{
		value.ValueChanged -= OnValueChanged;
	}

	protected override void OnValuesUpdated()
	{
		Value = CalculateValue();
	}

	/// <summary>
	/// Called when the value of one of the source values has changed.
	/// </summary>
	private void OnValueChanged(object? sender, EventArgs? e)
	{
		OnValuesUpdated();
	}

	protected override void OnViaBuffValueAdded(IPartComponentValue value)
	{
		value.ValueChanged += OnValueChanged;
		base.OnViaBuffValueAdded(value);
	}

	protected override void OnViaBuffValueRemoved(IPartComponentValue value)
	{
		value.ValueChanged -= OnValueChanged;
		base.OnViaBuffValueRemoved(value);
	}
}
