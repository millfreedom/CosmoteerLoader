using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that adds/removes sub-components depending on the state of a toggle component.
/// </summary>
internal class PartToggledComponents : PartComponent
{
	private IPartComponentToggle? _toggle;

	private readonly List<PartComponent> _components = new List<PartComponent>();

	/// <summary>
	/// Gets the rules for this PartToggledComponents.
	/// </summary>
	public new PartToggledComponentsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggledComponentsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new PartToggledComponents component.
	/// </summary>
	public PartToggledComponents(PartToggledComponentsRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_toggle, "Toggle");
		for (int i = 0; i < _components.Count; i++)
		{
			PartDebugger.DoExpandableComponentGui(gui, _components[i], $"#{i}");
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.Toggle);
		_toggle.ToggleChanged += OnToggleChanged;
		if (_toggle.IsToggleOn != Rules.Invert)
		{
			AddComponents();
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		if (_toggle.IsToggleOn != Rules.Invert)
		{
			RemoveComponents();
		}
		_toggle.ToggleChanged -= OnToggleChanged;
		_toggle = null;
	}

	/// <summary>
	/// Called when the toggle has changed.
	/// </summary>
	private void OnToggleChanged(object? sender, EventArgs e)
	{
		if (_toggle.IsToggleOn != Rules.Invert)
		{
			if (Sim != null)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, AddComponents);
			}
			else if (Part.HasActivationComponentModificationQueue)
			{
				AddComponents();
			}
			else
			{
				Part.Activated += _TryAddComponentsOnActivation;
			}
		}
		else
		{
			RemoveComponents();
		}
		void _TryAddComponentsOnActivation(CommonBasePart? _)
		{
			Part.Activated -= _TryAddComponentsOnActivation;
			AddComponents();
		}
	}

	/// <summary>
	/// Called when the sub-components should be added to the part.
	/// </summary>
	private void AddComponents()
	{
		if (Part == null || _toggle.IsToggleOn == Rules.Invert || _components.Count != 0)
		{
			return;
		}
		for (int i = 0; i < Rules.Components.Count; i++)
		{
			PartComponentRules pcr = Rules.Components[i];
			if ((!pcr.OnlyWithRotation.HasValue || pcr.OnlyWithRotation == Part.Rotation) && (!pcr.OnlyWithFlip.HasValue || pcr.OnlyWithFlip == Part.FlipX))
			{
				_components.Add(Rules.Components[i].CreateComponent());
			}
		}
		Part.AddComponents(_components);
	}

	/// <summary>
	/// Called when the sub-components should be removed from the part.
	/// </summary>
	private void RemoveComponents()
	{
		if (_components.Count > 0)
		{
			Part.RemoveComponents(_components);
			_components.Clear();
		}
	}
}
