using System;
using System.Runtime.CompilerServices;
using Halfling.Geometry;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that acts as a chainable proxy to a component in another part, emulating its location and/or rotation.
/// </summary>
internal class PartChainableProxy : ChainablePartComponent
{
	private readonly ProxyHandler<PartComponent> _proxy;

	/// <summary>
	/// Gets the rules for this part chainable proxy component.
	/// </summary>
	public new PartChainableProxyRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartChainableProxyRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part chainable proxy component.
	/// </summary>
	public PartChainableProxy(PartChainableProxyRules rules)
		: base(rules)
	{
		_proxy = new ProxyHandler<PartComponent>(rules.ProxyRules, OnConnected, OnDisconnected);
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, _proxy.ProxiedComponent, "Proxy");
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
		if (Rules.MatchLocation)
		{
			if (component is ChainablePartComponent cpc)
			{
				cpc.LocationChanged += OnProxiedLocationChanged;
			}
			InvalidateLocation();
		}
		if (Rules.MatchRotation)
		{
			if (component is ChainablePartComponent cpc2)
			{
				cpc2.RotationChanged += OnProxiedRotationChanged;
			}
			InvalidateRotation();
		}
	}

	/// <summary>
	/// Called when this proxy is disconnected from the component it was proxying.
	/// </summary>
	private void OnDisconnected(PartComponent component)
	{
		if (Rules.MatchLocation)
		{
			if (component is ChainablePartComponent cpc)
			{
				cpc.LocationChanged -= OnProxiedLocationChanged;
			}
			InvalidateLocation();
		}
		if (Rules.MatchRotation)
		{
			if (component is ChainablePartComponent cpc2)
			{
				cpc2.RotationChanged -= OnProxiedRotationChanged;
			}
			InvalidateRotation();
		}
	}

	/// <summary>
	/// Called when the location of the connected component has been changed.
	/// </summary>
	private void OnProxiedLocationChanged(object? sender, EventArgs e)
	{
		InvalidateLocation();
	}

	/// <summary>
	/// Called when the rotation of the connected component has been changed.
	/// </summary>
	private void OnProxiedRotationChanged(object? sender, EventArgs e)
	{
		InvalidateRotation();
	}

	/// <summary>
	/// Called when necessary to recalculate the ship-relative location of this component.
	/// </summary>
	protected override Vector2 GetRulesLocation()
	{
		if (Rules.MatchLocation)
		{
			PartComponent pc = _proxy.ProxiedComponent;
			if (pc != null)
			{
				return Part.TransformPointToRules(pc.ShipLocation);
			}
		}
		return base.GetRulesLocation();
	}

	/// <summary>
	/// Called when necessary to recalculate the ship-relative rotation of this component.
	/// </summary>
	protected override Direction GetRulesRotation()
	{
		if (Rules.MatchRotation)
		{
			PartComponent pc = _proxy.ProxiedComponent;
			if (pc != null)
			{
				return Part.TransformDirectionToRules(pc.ShipDirection);
			}
		}
		return base.GetRulesRotation();
	}
}
