using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that combines multiple other value components into a single value component.
/// Only supports polling - does not support <see cref="E:Cosmoteer.Ships.Parts.Logic.IComponentValueProvider.ValueChanged" /> listeners.
/// </summary>
/// <remarks>Useful for combining values for components like progress bars.</remarks>
internal class PartLazyMultiValue : BasePartMultiValue, IPartComponentValue, IComponentValueProvider
{
	public float Value => CalculateValue();

	public event EventHandler<EventArgs>? ValueChanged
	{
		add
		{
			throw new NotSupportedException("Cannot register/unregister for the PartTimer.ValueChanged event.");
		}
		remove
		{
			throw new NotSupportedException("Cannot register/unregister for the PartTimer.ValueChanged event.");
		}
	}

	public PartLazyMultiValue(PartLazyMultiValueRules rules)
		: base(rules)
	{
	}

	protected override void OnValueAdded(IPartComponentValue value)
	{
	}

	protected override void OnValueRemoved(IPartComponentValue value)
	{
	}

	protected override void OnValuesUpdated()
	{
	}
}
