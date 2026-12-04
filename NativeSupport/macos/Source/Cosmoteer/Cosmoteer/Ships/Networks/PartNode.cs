using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A part-network node representing a part and its contained networked components.
/// </summary>
internal class PartNode<TPart, TComponent> : IEnumerable<ComponentNode<TPart, TComponent>>, IEnumerable where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private record struct AvailableRoute(PartNetworkRouteRules Rules, object Key);

	private readonly Dictionary<ID<PartComponentRules>, ComponentNode<TPart, TComponent>> _components = new Dictionary<ID<PartComponentRules>, ComponentNode<TPart, TComponent>>();

	private readonly Dictionary<ID<PartComponentRules>, List<AvailableRoute>> _availableRoutes = new Dictionary<ID<PartComponentRules>, List<AvailableRoute>>();

	/// <summary>
	/// The part that the node represents.
	/// </summary>
	public TPart Part { get; }

	public PartNode(TPart part)
	{
		Part = part;
	}

	public ComponentNode<TPart, TComponent> AddComponent(TComponent component, ICollection<NetworkRoute<TPart, TComponent>> createdRoutes)
	{
		ComponentNode<TPart, TComponent> node = new ComponentNode<TPart, TComponent>(this, component);
		_components.Add(component.Rules.ID, node);
		AddRoutesForNode(node, createdRoutes);
		return node;
	}

	public void RemoveComponent(TComponent component, ICollection<NetworkRoute<TPart, TComponent>> destroyedRoutes)
	{
		if (!_components.Remove(component.Rules.ID, out ComponentNode<TPart, TComponent> node))
		{
			return;
		}
		foreach (NetworkRoute<TPart, TComponent> route in node.OutboundRoutes)
		{
			route.Endpoint.InboundRoutes.Remove(route);
			destroyedRoutes.Add(route);
		}
		foreach (NetworkRoute<TPart, TComponent> route2 in node.InboundRoutes)
		{
			route2.Origin.OutboundRoutes.Remove(route2);
			destroyedRoutes.Add(route2);
		}
		node.OutboundRoutes.Clear();
		node.InboundRoutes.Clear();
		node.ParentNode = null;
	}

	public object AddRoute(PartNetworkRouteRules rules, object? key, ICollection<NetworkRoute<TPart, TComponent>> createdRoutes)
	{
		if (key == null)
		{
			key = new object();
		}
		List<AvailableRoute> originRouteList = GetOrCreateRouteList(rules.Start);
		List<AvailableRoute> endpointRouteList = GetOrCreateRouteList(rules.End);
		originRouteList.Add(new AvailableRoute(rules, key));
		endpointRouteList.Add(new AvailableRoute(rules, key));
		if (TryGetRouteNodes(rules, out ComponentNode<TPart, TComponent> origin, out ComponentNode<TPart, TComponent> endpoint))
		{
			NetworkRoute<TPart, TComponent> route = new NetworkRoute<TPart, TComponent>(origin, endpoint, key);
			origin.OutboundRoutes.Add(route);
			endpoint.InboundRoutes.Add(route);
			createdRoutes.Add(route);
		}
		return key;
	}

	public object AddRoutes(IEnumerable<PartNetworkRouteRules> ruleset, object? key, ICollection<NetworkRoute<TPart, TComponent>> createdRoutes)
	{
		if (key == null)
		{
			key = new object();
		}
		foreach (PartNetworkRouteRules rules in ruleset)
		{
			AddRoute(rules, key, createdRoutes);
		}
		return key;
	}

	public void RemoveRoute(PartNetworkRouteRules rules, object key, ICollection<NetworkRoute<TPart, TComponent>> destroyedRoutes)
	{
		if (!TryGetRouteLists(rules, out List<AvailableRoute> originRoutes, out List<AvailableRoute> endpointRoutes) || !originRoutes.Remove(new AvailableRoute(rules, key)) || !endpointRoutes.Remove(new AvailableRoute(rules, key)) || !TryGetRouteNodes(rules, out ComponentNode<TPart, TComponent> origin, out ComponentNode<TPart, TComponent> endpoint))
		{
			return;
		}
		for (int i = 0; i < origin.OutboundRoutes.Count; i++)
		{
			NetworkRoute<TPart, TComponent> route = origin.OutboundRoutes[i];
			if (route.Endpoint == endpoint && route.Key == key)
			{
				origin.OutboundRoutes.RemoveAt(i);
				bool removedInbound = endpoint.InboundRoutes.Remove(route);
				destroyedRoutes.Add(route);
				break;
			}
		}
	}

	public void RemoveRoutes(object key, ICollection<NetworkRoute<TPart, TComponent>> destroyedRoutes)
	{
		foreach (List<AvailableRoute> routes in _availableRoutes.Values)
		{
			for (int i = routes.Count - 1; i >= 0; i--)
			{
				if (routes[i].Key == key)
				{
					routes.RemoveAt(i);
				}
			}
		}
		foreach (ComponentNode<TPart, TComponent> node in _components.Values)
		{
			for (int i2 = node.OutboundRoutes.Count - 1; i2 >= 0; i2--)
			{
				NetworkRoute<TPart, TComponent> route = node.OutboundRoutes[i2];
				if (route.Key == key)
				{
					node.OutboundRoutes.RemoveAt(i2);
					destroyedRoutes.Add(route);
				}
			}
		}
	}

	private bool TryGetRouteLists(PartNetworkRouteRules route, [NotNullWhen(true)] out List<AvailableRoute>? originRoutes, [NotNullWhen(true)] out List<AvailableRoute>? endpointRoutes)
	{
		endpointRoutes = null;
		if (_availableRoutes.TryGetValue(route.Start, out originRoutes))
		{
			return _availableRoutes.TryGetValue(route.End, out endpointRoutes);
		}
		return false;
	}

	private bool TryGetRouteNodes(PartNetworkRouteRules route, [NotNullWhen(true)] out ComponentNode<TPart, TComponent>? origin, [NotNullWhen(true)] out ComponentNode<TPart, TComponent>? endpoint)
	{
		endpoint = null;
		if (_components.TryGetValue(route.Start, out origin))
		{
			return _components.TryGetValue(route.End, out endpoint);
		}
		return false;
	}

	private List<AvailableRoute> GetOrCreateRouteList(ID<PartComponentRules> id)
	{
		if (!_availableRoutes.TryGetValue(id, out List<AvailableRoute> routeList))
		{
			routeList = new List<AvailableRoute>();
			_availableRoutes.Add(id, routeList);
		}
		return routeList;
	}

	private void AddRoutesForNode(ComponentNode<TPart, TComponent> node, ICollection<NetworkRoute<TPart, TComponent>> createdRoutes)
	{
		if (!_availableRoutes.TryGetValue(node.ID, out List<AvailableRoute> routes))
		{
			return;
		}
		foreach (AvailableRoute route in routes)
		{
			if (route.Rules.Start == node.ID)
			{
				_AddOutboundRoute(route);
			}
			else
			{
				_AddInboundRoute(route);
			}
		}
		void _AddInboundRoute(AvailableRoute toAdd)
		{
			if (_components.TryGetValue(toAdd.Rules.Start, out ComponentNode<TPart, TComponent> origin))
			{
				NetworkRoute<TPart, TComponent> route2 = new NetworkRoute<TPart, TComponent>(origin, node, toAdd.Key);
				origin.OutboundRoutes.Add(route2);
				node.InboundRoutes.Add(route2);
				createdRoutes.Add(route2);
			}
		}
		void _AddOutboundRoute(AvailableRoute toAdd)
		{
			if (_components.TryGetValue(toAdd.Rules.End, out ComponentNode<TPart, TComponent> endpoint))
			{
				NetworkRoute<TPart, TComponent> route2 = new NetworkRoute<TPart, TComponent>(node, endpoint, toAdd.Key);
				node.OutboundRoutes.Add(route2);
				endpoint.InboundRoutes.Add(route2);
				createdRoutes.Add(route2);
			}
		}
	}

	public IEnumerator<ComponentNode<TPart, TComponent>> GetEnumerator()
	{
		return _components.Values.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return _components.Values.GetEnumerator();
	}
}
