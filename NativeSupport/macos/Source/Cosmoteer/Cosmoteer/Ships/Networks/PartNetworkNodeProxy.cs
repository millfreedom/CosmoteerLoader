using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Events;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part component that acts as a proxy for another <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkNodeProvider`2" /> component.
/// </summary>
internal class PartNetworkNodeProxy : PartComponent, IPartNetworkNodeProvider<Part, PartComponent>
{
	private readonly ProxyHandler<IPartNetworkNodeProvider<Part, PartComponent>> _proxy;

	public new PartNetworkNodeProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkNodeProxyRules>(base.Rules);
		}
	}

	public ComponentNode<Part, PartComponent>? NetworkNode => _proxy.ProxiedComponent?.NetworkNode;

	public event EventHandler<ValueChangedEventArgs<ComponentNode<Part, PartComponent>?>>? NetworkNodeChanged;

	public PartNetworkNodeProxy(PartNetworkNodeProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IPartNetworkNodeProvider<Part, PartComponent>>(rules.ProxyRules, OnConnected, OnDisconnected);
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_proxy.ProxiedComponent, "Proxy");
	}

	protected sealed override void OnAddedToPart(Part part)
	{
		_proxy.OnAddedToPart(Part);
	}

	protected sealed override void OnRemovedFromPart(Part part)
	{
		_proxy.OnRemovedFromPart(Part);
	}

	protected sealed override void OnPartAttached()
	{
		_proxy.OnPartAttached(Part);
	}

	protected sealed override void OnPartDetaching()
	{
		_proxy.OnPartDetaching(Part);
	}

	private void OnConnected(IPartNetworkNodeProvider<Part, PartComponent> component)
	{
		if (component.NetworkNode != null)
		{
			OnNetworkNodeChanged(component, new ValueChangedEventArgs<ComponentNode<Part, PartComponent>>(null, component.NetworkNode));
		}
		component.NetworkNodeChanged += OnNetworkNodeChanged;
	}

	private void OnDisconnected(IPartNetworkNodeProvider<Part, PartComponent> component)
	{
		component.NetworkNodeChanged -= OnNetworkNodeChanged;
		if (component.NetworkNode != null)
		{
			OnNetworkNodeChanged(component, new ValueChangedEventArgs<ComponentNode<Part, PartComponent>>(component.NetworkNode, null));
		}
	}

	private void OnNetworkNodeChanged(object? sender, ValueChangedEventArgs<ComponentNode<Part, PartComponent>?> e)
	{
		NetworkNodeChanged?.Invoke(sender, e);
	}
}
