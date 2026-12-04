using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that acts as a proxy to a mode component in another part.
/// </summary>
internal class PartModeProxy : PartComponent, IPartComponentMode
{
	private readonly ProxyHandler<IPartComponentMode> _proxy;

	/// <summary>
	/// Gets the rules for this part mode proxy component.
	/// </summary>
	public new PartModeProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartModeProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current mode of this component.
	/// </summary>
	public int Mode => _proxy.ProxiedComponent?.Mode ?? Rules.ModeWhenNotConnected;

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ModeChanged;

	/// <summary>
	/// Creates a new part mode proxy component.
	/// </summary>
	public PartModeProxy(PartModeProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IPartComponentMode>(rules.ProxyRules, OnConnected, OnDisconnected);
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
	private void OnConnected(IPartComponentMode component)
	{
		if (component.Mode != Rules.ModeWhenNotConnected)
		{
			OnModeChanged(null, null);
		}
		component.ModeChanged += OnModeChanged;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(IPartComponentMode component)
	{
		component.ModeChanged -= OnModeChanged;
		if (component.Mode != Rules.ModeWhenNotConnected)
		{
			OnModeChanged(null, null);
		}
	}

	/// <summary>
	/// Called when the mode of the proxied component has changed.
	/// </summary>
	private void OnModeChanged(object? sender, EventArgs? e)
	{
		ModeChanged?.Invoke(this, EventArgs.Empty);
	}
}
