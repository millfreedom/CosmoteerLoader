using System;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part toggle component that is "on" when depending on the presence of another component in either its own or a different part.
/// </summary>
internal class ComponentPresenceToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private readonly ProxyHandler<PartComponent> _proxy;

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
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new component presence toggle component.
	/// </summary>
	public ComponentPresenceToggle(ComponentPresenceToggleRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<PartComponent>(rules.ProxyRules, OnConnected, OnDisconnected);
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		PartDebugger.DoExpandableComponentGui(gui, _proxy.ProxiedComponent, "Proxy");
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
	private void OnConnected(PartComponent component)
	{
		IsToggleOn = true;
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(PartComponent component)
	{
		IsToggleOn = false;
	}
}
