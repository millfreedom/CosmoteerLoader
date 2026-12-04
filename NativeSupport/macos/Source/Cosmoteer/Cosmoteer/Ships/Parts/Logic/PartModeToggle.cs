using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part toggle component that is toggled on when another mode component is in a specific mode or modes.
/// </summary>
internal class PartModeToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private IPartComponentMode? _mode;

	/// <summary>
	/// Gets the rules for this PartModeToggle.
	/// </summary>
	public new PartModeToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartModeToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		set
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
	/// Creates a new PartModeToggle.
	/// </summary>
	public PartModeToggle(PartModeToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_mode, "Mode");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		_mode = part.GetComponent<IPartComponentMode>(Rules.Mode);
		_mode.ModeChanged += OnModeChanged;
		OnModeChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		_mode.ModeChanged -= OnModeChanged;
		_mode = null;
	}

	/// <summary>
	/// Called when the source mode has changed.
	/// </summary>
	private void OnModeChanged(object? sender, EventArgs? e)
	{
		IsToggleOn = Rules.OnModes.Contains(_mode.Mode) != Rules.Invert;
	}
}
