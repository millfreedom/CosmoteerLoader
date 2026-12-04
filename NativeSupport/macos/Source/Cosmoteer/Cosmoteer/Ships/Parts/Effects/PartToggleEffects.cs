using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// A part sub-component that plays multi-effects when the part becomes operational or non-operational.
/// </summary>
internal class PartToggleEffects : ChainablePartComponent
{
	private IPartComponentToggle? _toggle;

	/// <summary>
	/// Gets the rules for this PartToggleEffects.
	/// </summary>
	public new PartToggleEffectsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggleEffectsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartToggleEffects.
	/// </summary>
	public PartToggleEffects(PartToggleEffectsRules rules)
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
	protected override void OnAddedToPart2(Part part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.Toggle);
		_toggle.ToggleChanged += OnToggleChanged;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart2(Part part)
	{
		_toggle.ToggleChanged -= OnToggleChanged;
		_toggle = null;
	}

	/// <summary>
	/// Called when the toggle has changed.
	/// </summary>
	private void OnToggleChanged(object? sender, EventArgs e)
	{
		Part part = Part;
		if (part != null && part.IsActive && part.Health > 0)
		{
			if (_toggle.IsToggleOn)
			{
				PlayOneShotMediaEffects(Rules.ToggledOnMediaEffects, 1f, Rules.AnchorMediaEffects);
			}
			else
			{
				PlayOneShotMediaEffects(Rules.ToggledOffMediaEffects, 1f, Rules.AnchorMediaEffects);
			}
		}
	}
}
