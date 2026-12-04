using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part trigger component that triggers when a mode changes.
/// </summary>
internal class PartModeTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private IPartComponentMode? _mode;

	/// <summary>
	/// Gets the rules for this PartModeTrigger.
	/// </summary>
	public new PartModeTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartModeTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new PartModeTrigger component.
	/// </summary>
	public PartModeTrigger(PartModeTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_mode, "Mode");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_mode = part.GetComponent<IPartComponentMode>(Rules.Mode);
		_mode.ModeChanged += OnModeChanged;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_mode.ModeChanged -= OnModeChanged;
		_mode = null;
	}

	/// <summary>
	/// Called when the source mode has changed.
	/// </summary>
	private void OnModeChanged(object? sender, EventArgs e)
	{
		if (IsOperational && (Rules.TriggerInModes == null || Rules.TriggerInModes.Contains(_mode.Mode)))
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
	}
}
