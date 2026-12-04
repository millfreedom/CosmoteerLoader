using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component trigger that is triggered when a value from another component is within a certain range.
/// </summary>
internal class PartThresholdTrigger : PartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private IPartComponentValue? _amountFrom;

	/// <summary>
	/// Gets the rules for this PartThresholdTrigger.
	/// </summary>
	public new PartThresholdTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartThresholdTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether the effect factor threshold from the chained component is currently being met.
	/// </summary>
	public bool IsThresholdMet
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					Triggered?.Invoke(this, _amountFrom.Value);
				}
			}
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new PartThresholdTrigger.
	/// </summary>
	public PartThresholdTrigger(PartThresholdTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_amountFrom, "AmountFrom");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		_amountFrom = part.GetComponent<IPartComponentValue>(Rules.AmountFrom);
		_amountFrom.ValueChanged += OnAmountChanged;
		OnAmountChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		_amountFrom.ValueChanged -= OnAmountChanged;
		_amountFrom = null;
	}

	/// <summary>
	/// Called when the amount has changed which might cause a trigger.
	/// </summary>
	private void OnAmountChanged(object? sender, EventArgs? e)
	{
		float ef = _amountFrom.Value;
		IsThresholdMet = (ef >= Rules.MinAmount && ef <= Rules.MaxAmount) != Rules.Invert;
	}
}
