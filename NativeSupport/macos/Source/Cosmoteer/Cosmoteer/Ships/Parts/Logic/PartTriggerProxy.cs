using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that acts as a proxy to a trigger component in another part.
/// </summary>
internal class PartTriggerProxy : PartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private readonly ProxyHandler<IPartComponentTrigger> _proxy;

	private IComponentTriggerProvider? _provider;

	public new PartTriggerProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTriggerProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new part trigger proxy component.
	/// </summary>
	public PartTriggerProxy(PartTriggerProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IPartComponentTrigger>(rules.ProxyRules, OnConnected, OnDisconnected);
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_proxy.ProxiedComponent, "Proxy");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		_proxy.OnAddedToPart(Part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_proxy.OnRemovedFromPart(Part);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		_proxy.OnPartAttached(Part);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		_proxy.OnPartDetaching(Part);
	}

	/// <summary>
	/// Called when this proxy is connected to the component it is proxying.
	/// </summary>
	private void OnConnected(IPartComponentTrigger component)
	{
		_provider = component.GetTriggerProvider(Rules.TriggerID.GetValueOrDefault());
		_provider.Triggered += OnTriggered;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(IPartComponentTrigger component)
	{
		_provider.Triggered -= OnTriggered;
	}

	/// <summary>
	/// Called when the proxied component is triggered.
	/// </summary>
	private void OnTriggered(object? sender, TriggerEventArgs e)
	{
		Triggered?.Invoke(this, e);
	}
}
