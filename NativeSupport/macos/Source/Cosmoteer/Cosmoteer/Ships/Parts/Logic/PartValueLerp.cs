using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that linearly interpolates from an input range to an output range based on an input value.
/// </summary>
internal class PartValueLerp : PartComponent, IPartComponentValue, IComponentValueProvider
{
	private IPartComponentValue? _input;

	/// <summary>
	/// Gets the rules for this value lerp component.
	/// </summary>
	public new PartValueLerpRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueLerpRules>(base.Rules);
		}
	}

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
	public PartValueLerp(PartValueLerpRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_input, "InputValue");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		_input = part.GetComponent<IPartComponentValue>(Rules.InputValue);
		_input.ValueChanged += OnInputValueChanged;
		OnInputValueChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_input.ValueChanged -= OnInputValueChanged;
		_input = null;
	}

	/// <summary>
	/// Called when the value of the input component has changed.
	/// </summary>
	private void OnInputValueChanged(object? sender, EventArgs? e)
	{
		float inputValue = _input.Value;
		float inputMin = Rules.InputRange.Min.GetValue(Part, 1f);
		float inputMax = Rules.InputRange.Max.GetValue(Part, 1f);
		float t = (Rules.ClampInput ? Mathx.InverseLerp(inputMin, inputMax, inputValue) : Mathx.UnclampedInverseLerp(inputMin, inputMax, inputValue));
		float outputMin = Rules.OutputRange.Min.GetValue(Part, 1f);
		float outputMax = Rules.OutputRange.Max.GetValue(Part, 1f);
		Value = (Rules.ClampOutput ? Mathx.Lerp(outputMin, outputMax, t) : Mathx.UnclampedLerp(outputMin, outputMax, t));
	}
}
