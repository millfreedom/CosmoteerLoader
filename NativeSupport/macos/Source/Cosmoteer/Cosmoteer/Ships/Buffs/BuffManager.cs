using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Buffs;

/// <summary>
/// Manages all of the buffs of a specific type for a ship.
/// </summary>
internal class BuffManager
{
	private class ProviderInfo(IBuffProvider provider)
	{
		public readonly IBuffProvider Provider = provider;

		public readonly List<ProviderArea> Areas = new List<ProviderArea>();

		public readonly List<ReceiverInfo> Receivers = new List<ReceiverInfo>();
	}

	private class ProviderArea(ProviderInfo info)
	{
		public readonly ProviderInfo Info = info;

		public int? TreeKey;
	}

	private class ReceiverInfo(IBuffReceiver receiver)
	{
		public readonly IBuffReceiver Receiver = receiver;

		public readonly List<ProviderInfo> Providers = new List<ProviderInfo>();

		public int TreeKey;

		public float? Value;
	}

	private readonly Dictionary<IBuffProvider, ProviderInfo> _providers = new Dictionary<IBuffProvider, ProviderInfo>();

	private readonly Dictionary<IBuffReceiver, ReceiverInfo> _receivers = new Dictionary<IBuffReceiver, ReceiverInfo>();

	private readonly GeoTree<ProviderArea, Rect> _providerTree = new GeoTree<ProviderArea, Rect>();

	private readonly List<ProviderInfo> _wholeShipProviders = new List<ProviderInfo>();

	private readonly GeoTree<ReceiverInfo, Rect> _receiverTree = new GeoTree<ReceiverInfo, Rect>();

	/// <summary>
	/// The <see cref="P:Cosmoteer.Ships.Buffs.BuffManager.BuffType" /> managed by this <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" />.
	/// </summary>
	public BuffType BuffType { get; }

	/// <summary>
	/// Creates a BuffManager for the specified buff type.
	/// </summary>
	public BuffManager(BuffType buffType)
	{
		if (buffType == null)
		{
			throw new ArgumentException(null, "buffType");
		}
		BuffType = buffType;
	}

	/// <summary>
	/// Adds an <paramref name="area" /> that will notify <paramref name="provider" /> whenever a <see cref="T:Cosmoteer.Ships.Buffs.IBuffReceiver" /> is added that overlaps it.
	/// Specify a null area to provide buffs to the whole ship.
	/// Fills <paramref name="intersectingReceivers" /> with currently overlapping receivers.
	/// </summary>
	/// <returns>The key representing the added area.</returns>
	public int? AddProviderArea(IBuffProvider provider, Rect? area, ICollection<IBuffReceiver> intersectingReceivers)
	{
		ProviderInfo providerInfo = _providers[provider];
		ProviderArea areaInfo = new ProviderArea(providerInfo);
		providerInfo.Areas.Add(areaInfo);
		using TempList<Geo<ReceiverInfo, Rect>> geos = TempList<Geo<ReceiverInfo, Rect>>.Alloc();
		if (area.HasValue)
		{
			areaInfo.TreeKey = _providerTree.AddGetKey(areaInfo, area.Value);
			_receiverTree.FindIntersectsWithApproximate(area.Value, geos);
		}
		else
		{
			_wholeShipProviders.Add(providerInfo);
			_receiverTree.GetGeos(geos);
		}
		for (int i = 0; i < geos.Count; i++)
		{
			ReceiverInfo receiverInfo = geos[i].Object;
			if (!providerInfo.Receivers.Contains(receiverInfo))
			{
				intersectingReceivers.Add(receiverInfo.Receiver);
			}
		}
		return areaInfo.TreeKey;
	}

	/// <summary>
	/// Removes an existing provider area by its key.
	/// </summary>
	public void RemoveProviderArea(IBuffProvider provider, int? areaKey)
	{
		if (areaKey.HasValue)
		{
			int key = areaKey.GetValueOrDefault();
			_providerTree.Remove(key);
		}
		else
		{
			_wholeShipProviders.Remove(_providers[provider]);
		}
	}

	/// <summary>
	/// Adds <paramref name="provider" /> to this <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" />, letting it provide buffs to any added buff receivers.
	/// </summary>
	public void AddBuffProvider(IBuffProvider provider)
	{
		if (provider == null)
		{
			throw new ArgumentNullException("provider");
		}
		ProviderInfo providerInfo = new ProviderInfo(provider);
		_providers.Add(provider, providerInfo);
		provider.BuffValueChanged += OnProviderValueChanged;
	}

	/// <summary>
	/// Removes <paramref name="provider" /> from this <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" />, removing its buff from any receivers it was buffing.
	/// </summary>
	public void RemoveBuffProvider(IBuffProvider provider)
	{
		if (provider == null)
		{
			throw new ArgumentNullException("provider");
		}
		ProviderInfo providerInfo = _providers[provider];
		provider.BuffValueChanged -= OnProviderValueChanged;
		using TempList<ReceiverInfo> receivers = TempList<ReceiverInfo>.Alloc(providerInfo.Receivers);
		providerInfo.Receivers.Clear();
		for (int i = 0; i < receivers.Count; i++)
		{
			ReceiverInfo receiverInfo = receivers[i];
			receiverInfo.Providers.Remove(providerInfo);
			receiverInfo.Receiver.OnBuffProviderRemoved(BuffType, provider);
			provider.OnBuffReceiverRemoved(receiverInfo.Receiver);
			UpdateReceiverValue(receiverInfo);
		}
		_providers.Remove(provider);
		foreach (ProviderArea providerArea in providerInfo.Areas)
		{
			int? treeKey = providerArea.TreeKey;
			if (treeKey.HasValue)
			{
				int key = treeKey.GetValueOrDefault();
				_providerTree.Remove(key);
			}
			else
			{
				_wholeShipProviders.Remove(providerInfo);
			}
		}
	}

	/// <summary>
	/// Adds <paramref name="receiver" /> to this <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" />, letting it receive buffs from any added buff providers.
	/// </summary>
	public void AddBuffReceiver(IBuffReceiver receiver)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		ReceiverInfo receiverInfo = new ReceiverInfo(receiver);
		_receivers.Add(receiver, receiverInfo);
		Rect rect = receiver.Rect;
		receiverInfo.TreeKey = _receiverTree.AddGetKey(receiverInfo, rect);
		using TempList<Geo<ProviderArea, Rect>> geos = TempList<Geo<ProviderArea, Rect>>.Alloc();
		_providerTree.FindIntersectsWithApproximate(rect, geos);
		for (int i = 0; i < geos.Count; i++)
		{
			ProviderArea providerArea = geos[i].Object;
			providerArea.Info.Provider.OnBuffReceiverAddedToArea(this, receiver, providerArea.TreeKey);
		}
		for (int j = 0; j < _wholeShipProviders.Count; j++)
		{
			_wholeShipProviders[j].Provider.OnBuffReceiverAddedToArea(this, receiver, null);
		}
	}

	/// <summary>
	/// Removes <paramref name="receiver" /> from this <see cref="T:Cosmoteer.Ships.Buffs.BuffManager" />, removing any buffs it is currently receiving.
	/// </summary>
	public void RemoveBuffReceiver(IBuffReceiver receiver)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		ReceiverInfo receiverInfo = _receivers[receiver];
		using TempList<ProviderInfo> providers = TempList<ProviderInfo>.Alloc(receiverInfo.Providers);
		receiverInfo.Providers.Clear();
		for (int i = 0; i < providers.Count; i++)
		{
			ProviderInfo providerInfo = providers[i];
			providerInfo.Receivers.Remove(receiverInfo);
			providerInfo.Provider.OnBuffReceiverRemoved(receiver);
			receiver.OnBuffProviderRemoved(BuffType, providerInfo.Provider);
		}
		UpdateReceiverValue(receiverInfo);
		_receivers.Remove(receiver);
		_receiverTree.Remove(receiverInfo.TreeKey);
	}

	/// <summary>
	/// Begin providing a buff from <paramref name="provider" /> to <paramref name="receiver" />.
	/// </summary>
	public void ProvideBuff(IBuffProvider provider, IBuffReceiver receiver)
	{
		if (!_providers.TryGetValue(provider, out ProviderInfo providerInfo) || !_receivers.TryGetValue(receiver, out ReceiverInfo receiverInfo))
		{
			throw new InvalidOperationException();
		}
		providerInfo.Receivers.Add(receiverInfo);
		receiverInfo.Providers.Add(providerInfo);
		receiver.OnBuffProviderAdded(BuffType, provider);
		UpdateReceiverValue(receiverInfo);
	}

	/// <summary>
	/// Stop providing a buff from <paramref name="provider" /> to <paramref name="receiver" />.
	/// </summary>
	public void RemoveBuff(IBuffProvider provider, IBuffReceiver receiver)
	{
		if (!_providers.TryGetValue(provider, out ProviderInfo providerInfo) || !_receivers.TryGetValue(receiver, out ReceiverInfo receiverInfo))
		{
			throw new InvalidOperationException();
		}
		providerInfo.Receivers.Remove(receiverInfo);
		receiverInfo.Providers.Remove(providerInfo);
		receiver.OnBuffProviderRemoved(BuffType, provider);
		UpdateReceiverValue(receiverInfo);
	}

	/// <summary>
	/// Returns whether the specified buff receiver is currently being buffed by the specified provider.
	/// </summary>
	public bool IsBuffedBy(IBuffReceiver receiver, IBuffProvider provider)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		if (provider == null)
		{
			throw new ArgumentNullException("provider");
		}
		if (!_receivers.TryGetValue(receiver, out ReceiverInfo receiverInfo))
		{
			return false;
		}
		foreach (ProviderInfo info in receiverInfo.Providers)
		{
			if (info.Provider == provider)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Fills the specified providers list with any objects that are providing buffs for the specified receiver.
	/// </summary>
	/// <returns>The value of the buff for the specified receiver, or null if it is not buffed.</returns>
	public float? GetBuffProviders(IBuffReceiver receiver, ICollection<IBuffProvider> providers)
	{
		if (receiver == null)
		{
			throw new ArgumentNullException("receiver");
		}
		if (providers == null)
		{
			throw new ArgumentNullException("providers");
		}
		ReceiverInfo receiverInfo = _receivers[receiver];
		foreach (ProviderInfo providerInfo in receiverInfo.Providers)
		{
			providers.Add(providerInfo.Provider);
		}
		return receiverInfo.Value;
	}

	/// <summary>
	/// Fills the specified receivers list with any objects that are receiving buffs from the specified provider, along with their values.
	/// </summary>
	public void GetBuffReceivers(IBuffProvider provider, ICollection<(IBuffReceiver Receiver, float Value)> receivers)
	{
		if (provider == null)
		{
			throw new ArgumentNullException("provider");
		}
		if (receivers == null)
		{
			throw new ArgumentNullException("receivers");
		}
		ProviderInfo providerInfo = _providers[provider];
		foreach (ReceiverInfo receiverInfo in providerInfo.Receivers)
		{
			receivers.Add((receiverInfo.Receiver, receiverInfo.Value.Value));
		}
	}

	/// <summary>
	/// Fills <paramref name="receivers" /> with any receivers that intersect <paramref name="area" />.
	/// </summary>
	public void GetBuffReceiversForArea(Rect area, ICollection<IBuffReceiver> receivers)
	{
		if (receivers == null)
		{
			throw new ArgumentNullException("receivers");
		}
		using TempList<Geo<ReceiverInfo, Rect>> geos = TempList<Geo<ReceiverInfo, Rect>>.Alloc();
		_receiverTree.FindIntersectsWithApproximate(area, geos);
		for (int i = 0; i < geos.Count; i++)
		{
			receivers.Add(geos[i].Object.Receiver);
		}
	}

	/// <summary>
	/// Called when the value of a buff provider has changed.
	/// </summary>
	private void OnProviderValueChanged(object? sender, EventArgs e)
	{
		IBuffProvider provider = (IBuffProvider)sender;
		ProviderInfo providerInfo = _providers[provider];
		for (int i = 0; i < providerInfo.Receivers.Count; i++)
		{
			ReceiverInfo receiverInfo = providerInfo.Receivers[i];
			UpdateReceiverValue(receiverInfo);
		}
	}

	/// <summary>
	/// Updates the specified receiver's current value given the specified list of buff providers.
	/// </summary>
	private void UpdateReceiverValue(ReceiverInfo receiverInfo)
	{
		float? newValue = CalculateReceiverValue(receiverInfo);
		float? oldValue = receiverInfo.Value;
		receiverInfo.Value = newValue;
		if (newValue.HasValue)
		{
			if (oldValue.HasValue)
			{
				receiverInfo.Receiver.OnBuffUpdated(BuffType, newValue.Value);
			}
			else
			{
				receiverInfo.Receiver.OnBuffAdded(BuffType, newValue.Value);
			}
		}
		else if (oldValue.HasValue)
		{
			receiverInfo.Receiver.OnBuffRemoved(BuffType);
		}
	}

	/// <summary>
	/// Calculates the value of the specified receiver.
	/// </summary>
	private float? CalculateReceiverValue(ReceiverInfo receiverInfo, float? extraProviderValue = null)
	{
		return CalculateReceiverValue(receiverInfo.Providers, receiverInfo.Receiver, extraProviderValue);
	}

	/// <summary>
	/// Calculates the value of the specified receiver.
	/// </summary>
	private float? CalculateReceiverValue(IList<ProviderInfo> providers, IBuffReceiver receiver, float? extraProviderValue = null)
	{
		float? newValue = null;
		for (int i = 0; i < providers.Count; i++)
		{
			IBuffProvider provider = providers[i].Provider;
			float providerValue = provider.GetBuffValue(receiver);
			newValue = CombineBuffValues(newValue, providerValue);
		}
		if (extraProviderValue.HasValue)
		{
			newValue = CombineBuffValues(newValue, extraProviderValue.Value);
		}
		if (newValue.HasValue)
		{
			newValue = new float?(Mathx.Pow(newValue.Value, BuffType.Exponent) * BuffType.Multiplier).Value + BuffType.BaseValue;
			float minValue = BuffType.MinValue;
			IReadOnlyDictionary<ID<BuffType>, float> minBuffValues = receiver.MinBuffValues;
			if (minBuffValues != null && minBuffValues.TryGetValue(BuffType.BuffID, out var partMinValue))
			{
				minValue = Mathx.Max(minValue, partMinValue);
			}
			float maxValue = BuffType.MaxValue;
			IReadOnlyDictionary<ID<BuffType>, float> maxBuffValues = receiver.MaxBuffValues;
			if (maxBuffValues != null && maxBuffValues.TryGetValue(BuffType.BuffID, out var partMaxValue))
			{
				maxValue = Mathx.Min(maxValue, partMaxValue);
			}
			newValue = Mathx.Clamp(newValue.Value, minValue, maxValue);
		}
		return newValue;
	}

	/// <summary>
	/// Modifies the specified value by combining it with another value, returning the result.
	/// </summary>
	private float CombineBuffValues(float? value, float withValue)
	{
		if (!value.HasValue)
		{
			return withValue;
		}
		return BuffType.CombineMode switch
		{
			ValueCombineMode.Max => Mathx.Max(value.Value, withValue), 
			ValueCombineMode.Min => Mathx.Min(value.Value, withValue), 
			ValueCombineMode.Add => value.Value + withValue, 
			ValueCombineMode.Multiply => value.Value * withValue, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}
}
