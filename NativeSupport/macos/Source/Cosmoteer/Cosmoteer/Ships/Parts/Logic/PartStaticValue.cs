using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that stores a single unchanging float value usable by other components.
/// </summary>
internal class PartStaticValue : PartComponent, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value { get; }

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new PartStaticValue component.
	/// </summary>
	public PartStaticValue(PartStaticValueRules rules)
		: base(rules)
	{
		Value = rules.Value;
	}
}
