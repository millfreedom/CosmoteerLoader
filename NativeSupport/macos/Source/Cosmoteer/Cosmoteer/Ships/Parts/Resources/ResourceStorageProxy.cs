using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that acts as a proxy to a resource storage in another part.
/// </summary>
internal class ResourceStorageProxy : BaseResourceStorage, IComponentTriggerProvider
{
	private readonly ProxyHandler<IResourceStorage> _proxy;

	private int _resources;

	private int _maxResources;

	/// <summary>
	/// Gets the rules for this resource storage proxy.
	/// </summary>
	public new ResourceStorageProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceStorageProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public override int Resources
	{
		get
		{
			return Mathx.Min((int)((float)_resources * Rules.QuantityScale), Rules.LimitMaxResources);
		}
		set
		{
			if (_proxy.ProxiedComponent != null)
			{
				_proxy.ProxiedComponent.Resources = (int)Mathx.Ceiling((float)value / Rules.QuantityScale);
			}
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources => Mathx.Min((int)((float)_maxResources * Rules.QuantityScale), Rules.LimitMaxResources);

	/// <summary>
	/// Gets the amount of resources currently stored, including any additional resources
	/// in the anticipated resource supplies.
	/// </summary>
	public override int AnticipatedResources
	{
		get
		{
			int? num = _proxy.ProxiedComponent?.AnticipatedResources;
			if (num.HasValue)
			{
				int value = num.GetValueOrDefault();
				return (int)((float)value * Rules.QuantityScale);
			}
			return 0;
		}
	}

	/// <summary>
	/// Gets the amount of resources that is currently ready to use.
	/// </summary>
	public override int ResourcesReadyToUse
	{
		get
		{
			int? num = _proxy.ProxiedComponent?.ResourcesReadyToUse;
			if (num.HasValue)
			{
				int value = num.GetValueOrDefault();
				return (int)((float)value * Rules.QuantityScale);
			}
			return 0;
		}
	}

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public override event EventHandler<EventArgs>? MaxResourcesChanged;

	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new ResourceStorageProxy component.
	/// </summary>
	public ResourceStorageProxy(ResourceStorageProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IResourceStorage>(rules.ProxyRules, OnConnected, OnDisconnected);
	}

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public override void AddResources(int amount)
	{
		if (_proxy.ProxiedComponent != null)
		{
			int scaledDelta = ((amount >= 0) ? ((int)Mathx.Ceiling((float)amount / Rules.QuantityScale)) : ((int)Mathx.Floor((float)amount / Rules.QuantityScale)));
			_proxy.ProxiedComponent.AddResources(scaledDelta);
			Triggered?.Invoke(this, new TriggerEventArgs(scaledDelta));
		}
	}

	/// <summary>
	/// Returns the amount of resources that are anticipated to be delivered by this source to the specified storage.
	/// </summary>
	public override int GetAnticipatedResourcesFor(IResourceStorage storage)
	{
		if (storage == null)
		{
			throw new ArgumentNullException("storage");
		}
		IReadOnlyList<IAnticipatedResourceSource> anticipatedSources = GetAnticipatedResourceSources();
		if (anticipatedSources == null || anticipatedSources.Count == 0)
		{
			return 0;
		}
		int totalAnticipated = 0;
		for (int i = 0; i < anticipatedSources.Count; i++)
		{
			totalAnticipated += anticipatedSources[i].GetAnticipatedResourcesFor(this);
		}
		return (int)Mathx.Floor((float)totalAnticipated * Rules.QuantityScale);
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_proxy.ProxiedComponent, "Proxy");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_proxy.OnAddedToPart(Part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_proxy.OnRemovedFromPart(Part);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		_proxy.OnPartAttached(Part);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		_proxy.OnPartDetaching(Part);
	}

	/// <summary>
	/// Called when this proxy is connected to the component it is proxying.
	/// </summary>
	private void OnConnected(IResourceStorage component)
	{
		component.AddAnticipatedResourceSource(this);
		if (component.HasResources)
		{
			OnResourcesChanged(null, null);
		}
		if (component.MaxResources > 0)
		{
			OnMaxResourcesChanged(null, null);
		}
		component.ResourcesChanged += OnResourcesChanged;
		component.MaxResourcesChanged += OnMaxResourcesChanged;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(IResourceStorage component)
	{
		component.ResourcesChanged -= OnResourcesChanged;
		component.MaxResourcesChanged -= OnMaxResourcesChanged;
		component.RemoveAnticipatedResourceSource(this);
		OnMaxResourcesChanged(null, null);
		OnResourcesChanged(null, null);
	}

	/// <summary>
	/// Called when the resources of the proxied component has changed.
	/// </summary>
	private void OnResourcesChanged(object? sender, EventArgs? e)
	{
		int resources = _proxy.ProxiedComponent?.Resources ?? 0;
		if (resources != _resources)
		{
			_resources = resources;
			OnResourcesChanged();
		}
	}

	/// <summary>
	/// Called when the maximum resources of the proxied component has changed.
	/// </summary>
	private void OnMaxResourcesChanged(object? sender, EventArgs? e)
	{
		int maxResources = _proxy.ProxiedComponent?.MaxResources ?? 0;
		if (maxResources != _maxResources)
		{
			_maxResources = maxResources;
			MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
		}
	}
}
