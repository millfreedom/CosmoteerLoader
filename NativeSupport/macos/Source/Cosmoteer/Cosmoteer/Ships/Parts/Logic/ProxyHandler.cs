using System;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Assists with managing the status of a proxied component.
/// </summary>
internal class ProxyHandler<TComponent> where TComponent : class
{
	private readonly Action<TComponent>? _onConnected;

	private readonly Action<TComponent>? _onDisconnected;

	private Part? _parentPart;

	private Part? _proxiedPart;

	private IPartComponentToggle? _proxyToggle;

	private int _proxyableIndex = -1;

	/// <summary>
	/// Gets the proxy rules.
	/// </summary>
	public ProxyRules Rules { get; }

	/// <summary>
	/// Gets the component that is currently being proxied by this handler, or null if it is currently not connected.
	/// </summary>
	public TComponent? ProxiedComponent
	{
		get;
		private set
		{
			if (value != field)
			{
				TComponent oldComponent = field;
				field = value;
				if (oldComponent != null)
				{
					_proxiedPart.ComponentRemoved -= OnProxiedPartComponentRemoved;
					_onDisconnected?.Invoke(oldComponent);
				}
				if (field != null)
				{
					_proxiedPart.ComponentRemoved += OnProxiedPartComponentRemoved;
					_onConnected?.Invoke(field);
				}
			}
		}
	}

	/// <summary>
	/// Creates a new ProxyHandler.
	/// </summary>
	public ProxyHandler(ProxyRules rules, Action<TComponent>? onConnected = null, Action<TComponent>? onDisconnected = null)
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
	/// Called when this component is added to a part.
	/// </summary>
	public void OnAddedToPart(Part part)
	{
		if (Rules.ProxyToggle.HasValue)
		{
			_proxyToggle = part.GetComponent<IPartComponentToggle>(Rules.ProxyToggle.Value);
			_proxyToggle.ToggleChanged += OnProxyToggleChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	public void OnRemovedFromPart(Part part)
	{
		if (_proxyToggle != null)
		{
			_proxyToggle.ToggleChanged -= OnProxyToggleChanged;
			_proxyToggle = null;
		}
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
		if (IsProxyToggleAllowingProxy())
		{
			ActivateProxy();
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
		if (IsProxyToggleAllowingProxy())
		{
			DeactivateProxy();
		}
		_parentPart = null;
	}

	private bool IsProxyToggleAllowingProxy()
	{
		if (_proxyToggle == null)
		{
			return true;
		}
		return _proxyToggle.IsToggleOn != Rules.InvertProxyToggle;
	}

	private void OnProxyToggleChanged(object? sender, EventArgs e)
	{
		if (_parentPart != null)
		{
			if (IsProxyToggleAllowingProxy())
			{
				ActivateProxy();
			}
			else
			{
				DeactivateProxy();
			}
		}
	}

	private void ActivateProxy()
	{
		if (Rules.PartLocation.HasValue)
		{
			IntVector2 cell = _parentPart.Rules.GetShipRelativeCell(Rules.PartLocation.Value, _parentPart.Location, _parentPart.Rotation, _parentPart.FlipX);
			Part proxiedPart = _parentPart.Ship.Parts[cell];
			if (proxiedPart != null)
			{
				OnProxiedPartAdded(proxiedPart);
			}
			_parentPart.Ship.Parts.RegisterCellAddHandler(cell, OnProxiedPartAdded);
			_parentPart.Ship.Parts.RegisterCellRemovingHandler(cell, OnProxiedPartRemoving);
		}
		else
		{
			OnProxiedPartAdded(_parentPart);
		}
	}

	private void DeactivateProxy()
	{
		if (Rules.PartLocation.HasValue)
		{
			IntVector2 cell = _parentPart.Rules.GetShipRelativeCell(Rules.PartLocation.Value, _parentPart.Location, _parentPart.Rotation, _parentPart.FlipX);
			_parentPart.Ship.Parts.UnregisterCellAddHandler(cell, OnProxiedPartAdded);
			_parentPart.Ship.Parts.UnregisterCellRemovingHandler(cell, OnProxiedPartRemoving);
			Part proxiedPart = _parentPart.Ship.Parts[cell];
			if (proxiedPart != null)
			{
				OnProxiedPartRemoving(proxiedPart);
			}
		}
		else
		{
			OnProxiedPartRemoving(_parentPart);
		}
	}

	/// <summary>
	/// Called when a potential proxy-able part is added to the ship.
	/// </summary>
	private void OnProxiedPartAdded(Part part)
	{
		for (int i = 0; i < Rules.ProxyableComponents.Length; i++)
		{
			ProxyRules.ProxyableComponent pc = Rules.ProxyableComponents[i];
			if (pc.PartCriteria == null || pc.PartCriteria.IsMatch(_parentPart, part))
			{
				_proxiedPart = part;
				if (part.TryGetComponent<TComponent>(pc.ComponentID, out TComponent c))
				{
					ProxiedComponent = c;
				}
				else
				{
					part.ComponentAdded += OnProxiedPartComponentAdded;
				}
				_proxyableIndex = i;
				break;
			}
		}
	}

	/// <summary>
	/// Called when a potential proxy-able part is about to be removed from the ship.
	/// </summary>
	private void OnProxiedPartRemoving(Part part)
	{
		if (_proxiedPart != null)
		{
			if (ProxiedComponent != null)
			{
				ProxiedComponent = null;
			}
			else
			{
				_proxiedPart.ComponentAdded -= OnProxiedPartComponentAdded;
			}
			_proxiedPart = null;
			_proxyableIndex = -1;
		}
	}

	/// <summary>
	/// Called when a component has been added to the proxied part.
	/// </summary>
	private void OnProxiedPartComponentAdded(Part part, PartComponent component)
	{
		if (component.Rules.ID == Rules.ProxyableComponents[_proxyableIndex].ComponentID && component is TComponent tComponent)
		{
			_proxiedPart.ComponentAdded -= OnProxiedPartComponentAdded;
			ProxiedComponent = tComponent;
		}
	}

	/// <summary>
	/// Called when a component has been removed from the proxied part.
	/// </summary>
	private void OnProxiedPartComponentRemoved(Part part, PartComponent component)
	{
		if ((object)component == ProxiedComponent)
		{
			ProxiedComponent = null;
			_proxiedPart.ComponentAdded += OnProxiedPartComponentAdded;
		}
	}
}
