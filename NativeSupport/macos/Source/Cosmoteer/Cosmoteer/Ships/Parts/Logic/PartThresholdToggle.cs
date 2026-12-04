using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Statuses;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that is toggled on or off depending on whether a value from another component is within a certain range.
/// </summary>
internal class PartThresholdToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private IPartComponentValue? _amountFrom;

	/// <summary>
	/// Gets the rules for this PartThresholdToggle.
	/// </summary>
	public new PartThresholdToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartThresholdToggleRules>(base.Rules);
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
	/// Creates a new PartThresholdToggle.
	/// </summary>
	public PartThresholdToggle(PartThresholdToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_amountFrom, "ValueFrom");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		_amountFrom = part.GetComponent<IPartComponentValue>(Rules.ValueFrom);
		_amountFrom.ValueChanged += OnAmountChanged;
		if (Rules.MinAmount.IsModifiable || Rules.MaxAmount.IsModifiable)
		{
			part.BuffAdded += OnPartBuffsChanged;
			part.BuffUpdated += OnPartBuffsChanged;
			part.BuffRemoved += OnPartBuffsChanged;
			part.StatusInfoPopulated += OnStatusesChanged;
			part.StatusInfoValueChanged += OnStatusesChanged;
			part.StatusInfoEmptied += OnStatusesChanged;
		}
		OnAmountChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		_amountFrom.ValueChanged -= OnAmountChanged;
		_amountFrom = null;
		if (Rules.MinAmount.IsModifiable || Rules.MaxAmount.IsModifiable)
		{
			part.BuffAdded -= OnPartBuffsChanged;
			part.BuffUpdated -= OnPartBuffsChanged;
			part.BuffRemoved -= OnPartBuffsChanged;
			part.StatusInfoPopulated -= OnStatusesChanged;
			part.StatusInfoValueChanged -= OnStatusesChanged;
			part.StatusInfoEmptied -= OnStatusesChanged;
		}
	}

	/// <summary>
	/// Called when the amount has changed which might cause a trigger.
	/// </summary>
	private void OnAmountChanged(object? sender, EventArgs? e)
	{
		float ef = _amountFrom.Value;
		IsToggleOn = (ef >= Rules.MinAmount.GetValue(Part, 1f) && ef <= Rules.MaxAmount.GetValue(Part, 1f)) != Rules.Invert;
	}

	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.MinAmount.IsModifiedBy(buffType) || Rules.MaxAmount.IsModifiedBy(buffType))
		{
			OnAmountChanged(null, null);
		}
	}

	private void OnStatusesChanged(object? sender, StatusLocationEventArgs e)
	{
		if (Rules.MinAmount.IsModifiedBy(e.LocationInfo.StatusType) || Rules.MaxAmount.IsModifiedBy(e.LocationInfo.StatusType))
		{
			OnAmountChanged(null, null);
		}
	}
}
