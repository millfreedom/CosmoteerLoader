using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that provides the value from one of two other value components, depending on a toggle state.
/// </summary>
internal class PartToggleValueSelector : PartComponent, IPartComponentValue, IComponentValueProvider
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

	public PartToggleValueSelector(PartToggleValueSelectorRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_toggle, "Toggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_toggleOffValue, "Off Value");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_toggleOnValue, "On Value");
	}

	protected override void OnAddedToPart(Part part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.Toggle);
		_toggleOffValue = part.GetComponent<IPartComponentValue>(Rules.ToggleOffValue);
		_toggleOnValue = part.GetComponent<IPartComponentValue>(Rules.ToggleOnValue);
		_toggle.ToggleChanged += OnToggleOrValueChanged;
		_toggleOffValue.ValueChanged += OnToggleOrValueChanged;
		_toggleOnValue.ValueChanged += OnToggleOrValueChanged;
		OnToggleOrValueChanged(null, EventArgs.Empty);
	}

	protected override void OnRemovedFromPart(Part part)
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
