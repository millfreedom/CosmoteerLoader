using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Buffs;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

internal class BlueprintPartBuffableValue : BlueprintPartComponent, IPartComponentValue, IComponentValueProvider
{
	private bool _isUpdatingValue;

	public new PartBuffableValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartBuffableValueRules>(base.Rules);
		}
	}

	public float Value => Rules.Value.GetValue(Part, 1f);

	public event EventHandler<EventArgs>? ValueChanged;

	public BlueprintPartBuffableValue(PartBuffableValueRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		if (Rules.Value.IsModifiable)
		{
			part.BuffAdded += OnPartBuffsChanged;
			part.BuffUpdated += OnPartBuffsChanged;
			part.BuffRemoved += OnPartBuffsChanged;
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		if (Rules.Value.IsModifiable)
		{
			part.BuffAdded -= OnPartBuffsChanged;
			part.BuffUpdated -= OnPartBuffsChanged;
			part.BuffRemoved -= OnPartBuffsChanged;
		}
	}

	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.Value.IsModifiedBy(buffType) && !_isUpdatingValue)
		{
			_isUpdatingValue = true;
			ValueChanged?.Invoke(this, EventArgs.Empty);
			_isUpdatingValue = false;
		}
	}
}
