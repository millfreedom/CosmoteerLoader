using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores resources. When stores exceed <see cref="F:Cosmoteer.Ships.Parts.Resources.ResourceConsumingStorageRules.TriggerThreshold" />, resources equal to the threshold are destroyed and the
/// component triggers.
/// </summary>
internal class ResourceConsumingStorage : BaseResourceStorage, IComponentTriggerProvider
{
	private int _resources;

	private int _lastConsumedQuantity;

	public new ResourceConsumingStorageRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceConsumingStorageRules>(base.Rules);
		}
	}

	[Serialize(Optional = true)]
	public override int Resources
	{
		get
		{
			return _resources;
		}
		set
		{
			if (value < 0)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			if (value != _resources)
			{
				_resources = Mathx.Max(0, value);
				OnResourcesChanged();
				ConsumeResourcesAndTrigger();
			}
		}
	}

	public override int MaxResources => Rules.MaxResources;

	public override float Value
	{
		get
		{
			if (HasThreshold(out var _))
			{
				return base.Value;
			}
			return Mathx.Lerp(Rules.ProvidedValueRange, (MaxResources == 0) ? 0f : ((float)_lastConsumedQuantity / (float)MaxResources)) + (float)_lastConsumedQuantity * Rules.ProvidedValuePerResource;
		}
	}

	public override event EventHandler<EventArgs>? MaxResourcesChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Stores resources. When stores exceed <see cref="F:Cosmoteer.Ships.Parts.Resources.ResourceConsumingStorageRules.TriggerThreshold" />, resources equal to the threshold are destroyed and the
	/// component triggers.
	/// </summary>
	public ResourceConsumingStorage(ResourceConsumingStorageRules rules)
		: base(rules)
	{
	}

	public override void AddResources(int amount)
	{
		Resources += amount;
	}

	/// <summary>
	/// Consume and trigger for each stored multiple of the <see cref="F:Cosmoteer.Ships.Parts.Resources.ResourceConsumingStorageRules.TriggerThreshold" /> value.
	/// </summary>
	private void ConsumeResourcesAndTrigger()
	{
		int oldResourceCount = Resources;
		if (HasThreshold(out var threshold))
		{
			while (_resources >= threshold)
			{
				_resources -= threshold;
				Triggered?.Invoke(this, threshold);
			}
		}
		else
		{
			_lastConsumedQuantity = _resources;
			_resources = 0;
			Triggered?.Invoke(this, _lastConsumedQuantity);
		}
		if (_resources != oldResourceCount)
		{
			OnResourcesChanged();
		}
	}

	private bool HasThreshold(out int threshold)
	{
		threshold = 0;
		if (!Rules.TriggerThreshold.IsModifiable && Rules.TriggerThreshold.BaseValue <= 0)
		{
			return false;
		}
		return (threshold = Rules.TriggerThreshold.GetValue(Part, 1f)) > 0;
	}
}
