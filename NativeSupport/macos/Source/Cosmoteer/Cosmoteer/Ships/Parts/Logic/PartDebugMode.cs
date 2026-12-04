using System;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part mode component whose mode can be changed via the part debugger.
/// </summary>
internal class PartDebugMode : PartComponent, IPartComponentMode
{
	/// <summary>
	/// Gets the current mode of this component.
	/// </summary>
	public int Mode
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ModeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ModeChanged;

	/// <summary>
	/// Initializes a new part component.
	/// </summary>
	public PartDebugMode(PartDebugModeRules rules)
		: base(rules)
	{
		Mode = rules.DefaultMode;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		using (gui.InlineSmallLabelLayout("<white>Mode:</white> "))
		{
			Mode = gui.Int32EditField(Mode);
		}
	}
}
