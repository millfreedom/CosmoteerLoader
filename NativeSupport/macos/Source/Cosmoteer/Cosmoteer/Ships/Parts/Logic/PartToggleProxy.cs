using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that acts as a proxy to a toggle component in another part.
/// </summary>
internal class PartToggleProxy : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private readonly ProxyHandler<IPartComponentToggle> _proxy;

	/// <summary>
	/// Gets the rules for this part toggle proxy component.
	/// </summary>
	public new PartToggleProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggleProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	public bool IsToggleOnAnticipated => _proxy.ProxiedComponent?.IsToggleOnAnticipated ?? Rules.IsOnWhenNotConnected;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new part toggle proxy component.
	/// </summary>
	public PartToggleProxy(PartToggleProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<IPartComponentToggle>(rules.ProxyRules, OnConnected, OnDisconnected);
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
	private void OnConnected(IPartComponentToggle component)
	{
		IsToggleOn = component.IsToggleOn;
		component.ToggleChanged += OnToggleChanged;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(IPartComponentToggle component)
	{
		component.ToggleChanged -= OnToggleChanged;
		IsToggleOn = Rules.IsOnWhenNotConnected;
	}

	/// <summary>
	/// Called when the toggle of the proxied component has changed.
	/// </summary>
	private void OnToggleChanged(object? sender, EventArgs e)
	{
		IsToggleOn = _proxy.ProxiedComponent.IsToggleOn;
	}
}
