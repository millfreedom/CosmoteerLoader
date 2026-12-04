using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Buffs;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Assists with managing a list of components that are proxied via buffs.
/// </summary>
internal class BuffMultiProxyHandler<TComponent> where TComponent : class
{
	private readonly Action<TComponent>? _onConnected;

	private readonly Action<TComponent>? _onDisconnected;

	private Part? _parentPart;

	private readonly Dictionary<Part, int> _proxiedParts = new Dictionary<Part, int>();

	private readonly List<TComponent> _proxiedComponents = new List<TComponent>();

	private PartBuffProvider[]? _outgoingBuffProviders;

	/// <summary>
	/// Gets the buff multi proxy rules.
	/// </summary>
	public BuffMultiProxyRules Rules { get; }

	/// <summary>
	/// Gets the list of components that are currently being proxied by this handler.
	/// </summary>
	public IReadOnlyList<TComponent> ProxiedComponents => _proxiedComponents;

	/// <summary>
	/// Creates a new BuffMultiProxyHandler.
	/// </summary>
	public BuffMultiProxyHandler(BuffMultiProxyRules rules, Action<TComponent>? onConnected = null, Action<TComponent>? onDisconnected = null)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		_onConnected = onConnected;
		_onDisconnected = onDisconnected;
	}

	/// <summary>
	/// Should be called when the parent component's part has been added to a ship.
	/// </summary>
	public void OnPartAttached(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_parentPart = part;
		if (Rules.IncomingBuffTypes != null)
		{
			part.BuffProviderAdded += OnIncomingBuffProviderAdded;
			part.BuffProviderRemoved += OnIncomingBuffProviderRemoved;
			BuffType[] incomingBuffTypes = Rules.IncomingBuffTypes;
			foreach (BuffType buffType in incomingBuffTypes)
			{
				using TempList<IBuffProvider> providers = TempList<IBuffProvider>.Alloc();
				part.GetBuffProviders(buffType, providers);
				foreach (IBuffProvider provider in providers)
				{
					OnIncomingBuffProviderAdded(buffType, provider);
				}
			}
		}
		if (Rules.OutgoingBuffProviders == null)
		{
			return;
		}
		_outgoingBuffProviders = new PartBuffProvider[Rules.OutgoingBuffProviders.Length];
		for (int j = 0; j < Rules.OutgoingBuffProviders.Length; j++)
		{
			PartBuffProvider provider2 = part.GetComponent<PartBuffProvider>(Rules.OutgoingBuffProviders[j]);
			provider2.BuffReceiverAdded += OnOutgoingBuffReceiverAdded;
			provider2.BuffReceiverRemoved += OnOutgoingBuffReceiverRemoved;
			_outgoingBuffProviders[j] = provider2;
			using TempList<(IBuffReceiver, float)> receivers = TempList<(IBuffReceiver, float)>.Alloc();
			provider2.GetBuffReceivers(receivers);
			foreach (var item in receivers)
			{
				IBuffReceiver r = item.Item1;
				OnOutgoingBuffReceiverAdded(r);
			}
		}
	}

	/// <summary>
	/// Should be called when the parent component's part is about to be detached from its ship.
	/// </summary>
	public void OnPartDetaching(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (Rules.IncomingBuffTypes != null)
		{
			part.BuffProviderAdded -= OnIncomingBuffProviderAdded;
			part.BuffProviderRemoved -= OnIncomingBuffProviderRemoved;
			BuffType[] incomingBuffTypes = Rules.IncomingBuffTypes;
			foreach (BuffType buffType in incomingBuffTypes)
			{
				using TempList<IBuffProvider> providers = TempList<IBuffProvider>.Alloc();
				part.GetBuffProviders(buffType, providers);
				foreach (IBuffProvider provider in providers)
				{
					OnIncomingBuffProviderRemoved(buffType, provider);
				}
			}
		}
		if (_outgoingBuffProviders != null)
		{
			PartBuffProvider[] outgoingBuffProviders = _outgoingBuffProviders;
			foreach (PartBuffProvider provider2 in outgoingBuffProviders)
			{
				provider2.BuffReceiverAdded -= OnOutgoingBuffReceiverAdded;
				provider2.BuffReceiverRemoved -= OnOutgoingBuffReceiverRemoved;
				using TempList<(IBuffReceiver, float)> receivers = TempList<(IBuffReceiver, float)>.Alloc();
				provider2.GetBuffReceivers(receivers);
				foreach (var item in receivers)
				{
					IBuffReceiver r = item.Item1;
					OnOutgoingBuffReceiverRemoved(r);
				}
			}
			_outgoingBuffProviders = null;
		}
		_parentPart = null;
	}

	/// <summary>
	/// Called when an incoming buff provider is added.
	/// </summary>
	private void OnIncomingBuffProviderAdded(BuffType buffType, IBuffProvider provider)
	{
		if (provider is PartComponent pc && Rules.IncomingBuffTypes.Contains(buffType, null))
		{
			AddProxiedPart(pc.Part);
		}
	}

	/// <summary>
	/// Called when an incoming buff provider is removed.
	/// </summary>
	private void OnIncomingBuffProviderRemoved(BuffType buffType, IBuffProvider provider)
	{
		if (provider is PartComponent pc && Rules.IncomingBuffTypes.Contains(buffType, null))
		{
			RemoveProxiedPart(pc.Part);
		}
	}

	/// <summary>
	/// Called when an outgoing buff receiver is added.
	/// </summary>
	private void OnOutgoingBuffReceiverAdded(IBuffReceiver receiver)
	{
		if (receiver is Part part)
		{
			AddProxiedPart(part);
		}
	}

	/// <summary>
	/// Called when an outgoing buff receiver is removed.
	/// </summary>
	private void OnOutgoingBuffReceiverRemoved(IBuffReceiver receiver)
	{
		if (receiver is Part part)
		{
			RemoveProxiedPart(part);
		}
	}

	/// <summary>
	/// Adds or increments the reference count of the specified proxied part.
	/// </summary>
	private void AddProxiedPart(Part part)
	{
		if (_proxiedParts.TryGetValue(part, out var count))
		{
			_proxiedParts[part] = count + 1;
			return;
		}
		_proxiedParts.Add(part, 1);
		ID<PartComponentRules>[] componentIDs = Rules.ComponentIDs;
		foreach (ID<PartComponentRules> id in componentIDs)
		{
			if (part.TryGetComponent<TComponent>(id, out TComponent c))
			{
				_proxiedComponents.Add(c);
				_onConnected?.Invoke(c);
			}
		}
		part.ComponentAdded += OnProxiedPartComponentAdded;
		part.ComponentRemoved += OnProxiedPartComponentRemoved;
	}

	/// <summary>
	/// Removes or decrements the reference count of the specified proxied part.
	/// </summary>
	private void RemoveProxiedPart(Part part)
	{
		int count = _proxiedParts[part];
		if (count > 1)
		{
			_proxiedParts[part] = count - 1;
			return;
		}
		ID<PartComponentRules>[] componentIDs = Rules.ComponentIDs;
		foreach (ID<PartComponentRules> id in componentIDs)
		{
			if (part.TryGetComponent<TComponent>(id, out TComponent c))
			{
				_proxiedComponents.Remove(c);
				_onDisconnected?.Invoke(c);
			}
		}
		part.ComponentRemoved -= OnProxiedPartComponentRemoved;
		part.ComponentAdded -= OnProxiedPartComponentAdded;
		_proxiedParts.Remove(part);
	}

	/// <summary>
	/// Called when a component has been added to the proxied part.
	/// </summary>
	private void OnProxiedPartComponentAdded(Part part, PartComponent component)
	{
		if (Rules.ComponentIDs.Contains(component.Rules.ID) && component is TComponent tComponent)
		{
			_proxiedComponents.Add(tComponent);
			_onConnected?.Invoke(tComponent);
		}
	}

	/// <summary>
	/// Called when a component has been removed from the proxied part.
	/// </summary>
	private void OnProxiedPartComponentRemoved(Part part, PartComponent component)
	{
		if (Rules.ComponentIDs.Contains(component.Rules.ID) && component is TComponent tComponent)
		{
			_proxiedComponents.Remove(tComponent);
			_onDisconnected?.Invoke(tComponent);
		}
	}
}
