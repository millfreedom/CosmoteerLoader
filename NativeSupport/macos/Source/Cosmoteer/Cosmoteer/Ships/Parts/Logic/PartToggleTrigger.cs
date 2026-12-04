using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component trigger that is triggered whenever a toggle component changes toggle state.
/// </summary>
internal class PartToggleTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private IPartComponentToggle? _toggle;

	/// <summary>
	/// Gets the rules for this PartToggleTrigger
	/// </summary>
	public new PartToggleTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggleTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new PartToggleTrigger component.
	/// </summary>
	public PartToggleTrigger(PartToggleTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_toggle, "Toggle");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.Toggle);
		_toggle.ToggleChanged += OnToggleChanged;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_toggle.ToggleChanged -= OnToggleChanged;
		_toggle = null;
	}

	/// <summary>
	/// Called when the toggle has changed.
	/// </summary>
	private void OnToggleChanged(object? sender, EventArgs e)
	{
		if (!IsOperational && !_CanBypassOperationalCheck())
		{
			return;
		}
		if (_toggle.IsToggleOn)
		{
			if (Rules.TriggerWhenOn)
			{
				Triggered?.Invoke(this, TriggerEventArgs.Default);
			}
		}
		else if (Rules.TriggerWhenOff)
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
		bool _CanBypassOperationalCheck()
		{
			if (Rules.AllowOperationalBypass && Part != null)
			{
				return ToggleOperational;
			}
			return false;
		}
	}
}
