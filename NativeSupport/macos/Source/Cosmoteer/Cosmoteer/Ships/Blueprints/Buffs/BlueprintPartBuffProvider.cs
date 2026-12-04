using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Blueprints.Buffs;

/// <summary>
/// A blueprint part sub-component that provides buffs to other blueprint parts.
/// </summary>
internal class BlueprintPartBuffProvider : BlueprintPartComponent, IBuffProvider
{
	private IComponentValueProvider? _buffMultiplier;

	private bool _isUpdatingBuffValue;

	/// <summary>
	/// Gets the rules for this BlueprintPartBuffProvider.
	/// </summary>
	public new BasePartBuffProviderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartBuffProviderRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the name of this buff provider for debugging purposes.
	/// </summary>
	string IBuffProvider.DebugName => Part.ToString();

	/// <summary>
	/// Invoked when the buff value provided by this object has potentially changed.
	/// </summary>
	event EventHandler<EventArgs> IBuffProvider.BuffValueChanged
	{
		add
		{
			e_buffValueChanged += value;
		}
		remove
		{
			e_buffValueChanged -= value;
		}
	}

	private event EventHandler<EventArgs>? e_buffValueChanged;

	/// <summary>
	/// Invoked when a new part is being buffed by this provider.
	/// </summary>
	public event Action<IBuffReceiver>? BuffReceiverAdded;

	/// <summary>
	/// Invoked when a part is no longer being buffed by this provider.
	/// </summary>
	public event Action<IBuffReceiver>? BuffReceiverRemoved;

	/// <summary>
	/// Initializes a new BlueprintPartBuffProvider.
	/// </summary>
	public BlueprintPartBuffProvider(BasePartBuffProviderRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Fills the specified receivers list with any parts that are receiving buffs from this provider, along with their values.
	/// </summary>
	public void GetBuffReceivers(IList<(IBuffReceiver Receiver, float Value)> receivers)
	{
		Ship.BlueprintParts.GetBuffManager(Rules.BuffType).GetBuffReceivers(this, receivers);
	}

	/// <summary>
	/// Returns whether this buff provider can buff the specified receiver.
	/// </summary>
	bool IBuffProvider.ShouldBuff(IBuffReceiver receiver)
	{
		return Rules.ShouldBuff(Part, receiver.PartInfo);
	}

	/// <summary>
	/// Returns the value of the buff for the specified receiver.
	/// </summary>
	float IBuffProvider.GetBuffValue(IBuffReceiver receiver)
	{
		float multiplier = _buffMultiplier?.Value ?? 1f;
		return Rules.BuffAmount.GetValue(Part, 1f) * Rules.GetBuffValueFactor(Part, receiver.PartInfo) * multiplier;
	}

	/// <summary>
	/// Will be called when a new buff receiver is receiving a buff from this provider.
	/// </summary>
	void IBuffProvider.OnBuffReceiverAddedToArea(BuffManager buffManager, IBuffReceiver receiver, int? areaKey)
	{
		TryAddBuffReceiver(buffManager, receiver);
	}

	protected virtual void OnBuffReceiverAdded(IBuffReceiver receiver)
	{
		BuffReceiverAdded?.Invoke(receiver);
	}

	/// <summary>
	/// Will be called when a buff receiver is no longer receiving a buff from this provider.
	/// </summary>
	void IBuffProvider.OnBuffReceiverRemoved(IBuffReceiver receiver)
	{
		BuffReceiverRemoved?.Invoke(receiver);
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		if (Rules.BlueprintBuffMultiplier != null)
		{
			_buffMultiplier = Rules.BlueprintBuffMultiplier.Get(part);
			_buffMultiplier.ValueChanged += OnMultiplierValueChanged;
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		if (_buffMultiplier != null)
		{
			_buffMultiplier.ValueChanged -= OnMultiplierValueChanged;
			_buffMultiplier = null;
		}
	}

	/// <summary>
	/// Called when this component's blueprint part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		using TempList<IBuffReceiver> receivers = TempList<IBuffReceiver>.Alloc();
		BuffManager buffManager = Ship.BlueprintParts.GetBuffManager(Rules.BuffType);
		buffManager.AddBuffProvider(this);
		IntRect? approximateArea = Rules.GetApproximateArea(Part);
		buffManager.AddProviderArea(this, approximateArea.HasValue ? new Rect?(approximateArea.GetValueOrDefault()) : ((Rect?)null), receivers);
		foreach (IBuffReceiver receiver in receivers)
		{
			TryAddBuffReceiver(buffManager, receiver);
		}
		if (Rules.BuffAmount.IsModifiable)
		{
			Part.BuffAdded += OnPartBuffsChanged;
			Part.BuffUpdated += OnPartBuffsChanged;
			Part.BuffRemoved += OnPartBuffsChanged;
		}
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		if (Rules.BuffAmount.IsModifiable)
		{
			Part.BuffAdded -= OnPartBuffsChanged;
			Part.BuffUpdated -= OnPartBuffsChanged;
			Part.BuffRemoved -= OnPartBuffsChanged;
		}
		Ship.BlueprintParts.GetBuffManager(Rules.BuffType).RemoveBuffProvider(this);
	}

	private void OnMultiplierValueChanged(object? sender, EventArgs e)
	{
		_isUpdatingBuffValue = true;
		e_buffValueChanged?.Invoke(this, EventArgs.Empty);
		_isUpdatingBuffValue = false;
	}

	/// <summary>
	/// Called when the part's buffs have changed.
	/// </summary>
	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.BuffAmount.IsModifiedBy(buffType) && !_isUpdatingBuffValue)
		{
			_isUpdatingBuffValue = true;
			e_buffValueChanged?.Invoke(this, EventArgs.Empty);
			_isUpdatingBuffValue = false;
		}
	}

	private void TryAddBuffReceiver(BuffManager buffManager, IBuffReceiver receiver)
	{
		if (Rules.ShouldBuff(Part, receiver.PartInfo))
		{
			buffManager.ProvideBuff(this, receiver);
			OnBuffReceiverAdded(receiver);
		}
	}
}
