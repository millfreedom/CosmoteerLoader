using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartToggleValueSelector : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider
{
	private IPartComponentToggle? _toggle;

	private IPartComponentValue? _toggleOffValue;

	private IPartComponentValue? _toggleOnValue;

	public new PartToggleValueSelectorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggleValueSelectorRules>(base.Rules);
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

	public BlueprintPartToggleValueSelector(PartToggleValueSelectorRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.BlueprintToggle ?? Rules.Toggle);
		_toggleOffValue = part.GetComponent<IPartComponentValue>(Rules.ToggleOffValue);
		_toggleOnValue = part.GetComponent<IPartComponentValue>(Rules.ToggleOnValue);
		_toggle.ToggleChanged += OnToggleOrValueChanged;
		_toggleOffValue.ValueChanged += OnToggleOrValueChanged;
		_toggleOnValue.ValueChanged += OnToggleOrValueChanged;
		OnToggleOrValueChanged(null, EventArgs.Empty);
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		_toggle.ToggleChanged -= OnToggleOrValueChanged;
		_toggleOffValue.ValueChanged -= OnToggleOrValueChanged;
		_toggleOnValue.ValueChanged -= OnToggleOrValueChanged;
		_toggle = null;
		_toggleOffValue = null;
		_toggleOnValue = null;
	}

	private void OnToggleOrValueChanged(object? _, EventArgs e)
	{
		Value = (_toggle.IsToggleOn ? _toggleOnValue.Value : _toggleOffValue.Value);
	}
}
