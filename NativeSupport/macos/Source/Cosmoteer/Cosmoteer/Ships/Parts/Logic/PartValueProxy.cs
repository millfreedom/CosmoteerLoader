using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that acts as a proxy to a value component in another part.
/// </summary>
internal class PartValueProxy : PartComponent, IPartComponentValue, IComponentValueProvider
{
	private readonly ProxyHandler<IPartComponentValue> _proxy;

	/// <summary>
	/// Gets the rules for this part value proxy component.
	/// </summary>
	public new PartValueProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value => _proxy.ProxiedComponent?.Value ?? Rules.ValueWhenNotConnected;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new part value proxy component.
	/// </summary>
	public PartValueProxy(PartValueProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IPartComponentValue>(rules.ProxyRules, OnConnected, OnDisconnected);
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
	private void OnConnected(IPartComponentValue component)
	{
		if (!component.Value.Equals(Rules.ValueWhenNotConnected))
		{
			OnValueChanged(null, null);
		}
		component.ValueChanged += OnValueChanged;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(IPartComponentValue component)
	{
		component.ValueChanged -= OnValueChanged;
		if (!component.Value.Equals(Rules.ValueWhenNotConnected))
		{
			OnValueChanged(null, null);
		}
	}

	/// <summary>
	/// Called when the value of the proxied component has changed.
	/// </summary>
	private void OnValueChanged(object? sender, EventArgs? e)
	{
		ValueChanged?.Invoke(this, EventArgs.Empty);
	}
}
