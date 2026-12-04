using System;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part value component whose value can be changed via the part debugger.
/// </summary>
internal class PartDebugValue : PartComponent, IPartComponentValue, IComponentValueProvider
{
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
	/// Initializes a new part component.
	/// </summary>
	public PartDebugValue(PartDebugValueRules rules)
		: base(rules)
	{
		Value = rules.DefaultValue;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		using (gui.InlineSmallLabelLayout("<white>Value:</white> "))
		{
			Value = gui.SingleEditField(Value);
		}
	}
}
