using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// A part sub-component that provides buffs to other parts.
/// </summary>
internal class PartBuffProvider : OperationalPartComponent, IBuffProvider
{
	private bool _isUpdatingBuffValue;

	private IPartComponentValue? _buffMultiplier;

	/// <summary>
	/// Gets the rules for this PartBuffProvider.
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
	public event EventHandler<EventArgs>? BuffValueChanged;

	/// <summary>
	/// Invoked when a new part is being buffed by this provider.
	/// </summary>
	public event Action<IBuffReceiver>? BuffReceiverAdded;

	/// <summary>
	/// Invoked when a part is no longer being buffed by this provider.
	/// </summary>
	public event Action<IBuffReceiver>? BuffReceiverRemoved;

	/// <summary>
	/// Initializes a new PartBuffProvider.
	/// </summary>
	public PartBuffProvider(BasePartBuffProviderRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Fills the specified receivers list with any parts that are receiving buffs from this provider, along with their values.
	/// </summary>
	public void GetBuffReceivers(IList<(IBuffReceiver Receiver, float Value)> receivers)
	{
		if (IsOperational)
		{
			Ship.Parts.GetBuffManager(Rules.BuffType).GetBuffReceivers(this, receivers);
		}
	}

	/// <summary>
	/// Returns whether this buff provider is buffing the specified receiver.
	/// </summary>
	public bool IsBuffing(IBuffReceiver receiver)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		if (IsOperational)
		{
			return Ship.Parts.GetBuffManager(Rules.BuffType).IsBuffedBy(receiver, this);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this buff provider can buff the specified cell.
	/// </summary>
	public bool CanBuffCell(IntVector2 cell)
	{
		if (IsOperational)
		{
			return Rules.CanBuffCell(new PartInfo(Part), cell);
		}
		return false;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_buffMultiplier, "BuffMultiplier");
		using TempList<(IBuffReceiver, float)> receivers = TempList<(IBuffReceiver, float)>.Alloc();
		GetBuffReceivers(receivers);
		gui.Label($"Buffed parts ({receivers.Count}):");
		foreach (var item in receivers)
		{
			IBuffReceiver receiver = item.Item1;
			gui.Label($"  <white>{receiver}:</white> {((IBuffProvider)this).GetBuffValue(receiver):0.0#}");
		}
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
		return Rules.BuffAmount.GetValue(Part, 1f) * Rules.GetBuffValueFactor(Part, receiver.PartInfo) * (_buffMultiplier?.Value ?? 1f);
	}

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
		OnBuffReceiverRemoved(receiver);
	}

	protected virtual void OnBuffReceiverRemoved(IBuffReceiver receiver)
	{
		BuffReceiverRemoved?.Invoke(receiver);
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		AddToBuffManager();
		if (Rules.BuffAmount.IsModifiable)
		{
			Part.BuffAdded += OnPartBuffsChanged;
			Part.BuffUpdated += OnPartBuffsChanged;
			Part.BuffRemoved += OnPartBuffsChanged;
		}
		ID<PartComponentRules>? buffMultiplier = Rules.BuffMultiplier;
		if (buffMultiplier.HasValue)
		{
			ID<PartComponentRules> buffMultiplier2 = buffMultiplier.GetValueOrDefault();
			_buffMultiplier = Part.GetComponent<IPartComponentValue>(buffMultiplier2);
			_buffMultiplier.ValueChanged += OnPartsMultiplierChanged;
			OnPartsMultiplierChanged(this, EventArgs.Empty);
		}
	}

	protected virtual void AddToBuffManager()
	{
		using TempList<IBuffReceiver> receivers = TempList<IBuffReceiver>.Alloc();
		BuffManager buffManager = Ship.Parts.GetBuffManager(Rules.BuffType);
		buffManager.AddBuffProvider(this);
		IntRect? approximateArea = Rules.GetApproximateArea(Part);
		buffManager.AddProviderArea(this, approximateArea.HasValue ? new Rect?(approximateArea.GetValueOrDefault()) : ((Rect?)null), receivers);
		foreach (IBuffReceiver receiver in receivers)
		{
			TryAddBuffReceiver(buffManager, receiver);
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

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (Rules.BuffAmount.IsModifiable)
		{
			Part.BuffAdded -= OnPartBuffsChanged;
			Part.BuffUpdated -= OnPartBuffsChanged;
			Part.BuffRemoved -= OnPartBuffsChanged;
		}
		if (_buffMultiplier != null)
		{
			_buffMultiplier.ValueChanged -= OnPartsMultiplierChanged;
			_buffMultiplier = null;
		}
		Ship.Parts.GetBuffManager(Rules.BuffType).RemoveBuffProvider(this);
	}

	private void OnPartsMultiplierChanged(object? o, EventArgs e)
	{
		if (IsOperational && !_isUpdatingBuffValue)
		{
			UpdateBuffValue();
		}
	}

	/// <summary>
	/// Called when the part's buffs have changed.
	/// </summary>
	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		if (IsOperational && Rules.BuffAmount.IsModifiedBy(buffType) && !_isUpdatingBuffValue)
		{
			UpdateBuffValue();
		}
	}

	private void UpdateBuffValue()
	{
		_isUpdatingBuffValue = true;
		BuffValueChanged?.Invoke(this, EventArgs.Empty);
		_isUpdatingBuffValue = false;
	}
}
