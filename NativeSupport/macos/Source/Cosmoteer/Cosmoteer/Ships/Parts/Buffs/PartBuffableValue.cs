using System;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Statuses;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// A part sub-component that provides a value that can be modified by a buff.
/// </summary>
internal class PartBuffableValue : PartComponent, IPartComponentValue, IComponentValueProvider
{
	private bool _isUpdatingValue;

	/// <summary>
	/// Gets the rules for this PartBuffableValue component.
	/// </summary>
	public new PartBuffableValueRules Rules { get; }

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value => Rules.Value.GetValue(Part, 1f);

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new PartBuffableValue component.
	/// </summary>
	public PartBuffableValue(PartBuffableValueRules rules)
		: base(rules)
	{
		Rules = rules;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.Value.IsModifiable)
		{
			part.BuffAdded += OnPartBuffsChanged;
			part.BuffUpdated += OnPartBuffsChanged;
			part.BuffRemoved += OnPartBuffsChanged;
			part.StatusInfoPopulated += OnStatusesChanged;
			part.StatusInfoValueChanged += OnStatusesChanged;
			part.StatusInfoEmptied += OnStatusesChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (Rules.Value.IsModifiable)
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
	/// Called when the part's buffs have changed.
	/// </summary>
	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.Value.IsModifiedBy(buffType) && !_isUpdatingValue)
		{
			_isUpdatingValue = true;
			ValueChanged?.Invoke(this, EventArgs.Empty);
			_isUpdatingValue = false;
		}
	}

	private void OnStatusesChanged(object? sender, StatusLocationEventArgs e)
	{
		if (Rules.Value.IsModifiedBy(e.LocationInfo.StatusType) && !_isUpdatingValue)
		{
			_isUpdatingValue = true;
			ValueChanged?.Invoke(this, EventArgs.Empty);
			_isUpdatingValue = false;
		}
	}
}
