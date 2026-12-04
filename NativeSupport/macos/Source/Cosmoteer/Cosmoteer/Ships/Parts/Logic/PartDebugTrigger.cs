using System;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part trigger component that can be manually triggered via the part debugger.
/// </summary>
internal class PartDebugTrigger : PartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	public float Value = 1f;

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Initializes a new part component.
	/// </summary>
	public PartDebugTrigger(PartDebugTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		using (gui.InlineLabelLayout("<white>Value:</white>", 70f))
		{
			Value = gui.SingleEditField(Value);
		}
		if (gui.Button("TRIGGER"))
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
	}
}
