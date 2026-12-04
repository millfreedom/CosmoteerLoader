using System;
using Halfling.Gui;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part toggle component that can be manually set via the part debugger.
/// </summary>
internal class PartDebugToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Initializes a new part component.
	/// </summary>
	public PartDebugToggle(PartDebugToggleRules rules)
		: base(rules)
	{
		IsToggleOn = rules.DefaultToggle;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		IsToggleOn = gui.ToggleButton(ToggleButton.Style.Check, "Toggle On", IsToggleOn);
	}
}
