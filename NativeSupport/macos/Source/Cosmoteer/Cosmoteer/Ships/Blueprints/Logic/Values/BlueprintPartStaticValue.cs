using System;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

/// <summary>
/// <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintPartComponent" /> variant of <see cref="T:Cosmoteer.Ships.Parts.Logic.PartStaticValue" />.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartStaticValue" />)
/// </summary>
internal class BlueprintPartStaticValue : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider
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
	public BlueprintPartStaticValue(PartStaticValueRules rules)
		: base(rules)
	{
		Value = rules.Value;
	}
}
