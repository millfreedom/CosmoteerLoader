using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Cosmoteer.Game.DebugTools;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Manages the part-networks for a ship.
/// </summary>
internal class ShipPartNetworkManager<TPart, TComponent, TPort> : PermanentShipComponent, IShipPartNetworkManager<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart> where TPort : IPartNetworkPort<TPart, TComponent, TPort>
{
	private readonly record struct RouteRegistrations(TPart Part, IEnumerable<PartNetworkRouteRules> Routes, object Key);

	private readonly record struct RouteDeregistrations(TPart Part, object Key);

	private enum DeferredProcessingStage
	{
		None,
		PreRouteDeregistration,
		PreRouteRegistration,
		RouteRegistration,
		Final
	}

	private readonly Dictionary<TPart, PartNode<TPart, TComponent>> _partNodes = new Dictionary<TPart, PartNode<TPart, TComponent>>();

	private readonly Dictionary<IPartNetworkRegistrable<TPart, TComponent>, ComponentNode<TPart, TComponent>> _componentNodes = new Dictionary<IPartNetworkRegistrable<TPart, TComponent>, ComponentNode<TPart, TComponent>>();

	private readonly PortHandler<TPart, TComponent, TPort> _portHandler;

	private readonly PartSubnetworkHandler<TPart, TComponent> _subnetworkHandler;

	private int _outstandingBatchOperations;

	private DeferredProcessingStage _processingStage;

	private readonly List<IPartNetworkRegistrable<TPart, TComponent>> _pendingRegistrations = new List<IPartNetworkRegistrable<TPart, TComponent>>();

	private readonly List<IPartNetworkRegistrable<TPart, TComponent>> _pendingDeregistrations = new List<IPartNetworkRegistrable<TPart, TComponent>>();

	private readonly List<TPort> _pendingPortRegistrations = new List<TPort>();

	private readonly List<TPort> _pendingPortDeregistrations = new List<TPort>();

	private readonly List<RouteRegistrations> _pendingRouteRegistrations = new List<RouteRegistrations>();

	private readonly List<RouteDeregistrations> _pendingRouteDeregistrations = new List<RouteDeregistrations>();

	private readonly List<NetworkRoute<TPart, TComponent>> _pendingDirectRouteRegistrations = new List<NetworkRoute<TPart, TComponent>>();

	private readonly List<NetworkRoute<TPart, TComponent>> _pendingDirectRouteDeregistrations = new List<NetworkRoute<TPart, TComponent>>();

	public IEnumerable<ComponentNode<TPart, TComponent>> ComponentNodes => _componentNodes.Values;

	private bool ShouldDeferRouteDeregistration
	{
		get
		{
			bool flag = _outstandingBatchOperations > 0;
			bool flag2 = flag;
			if (!flag2)
			{
				DeferredProcessingStage processingStage = _processingStage;
				bool flag3 = ((processingStage == DeferredProcessingStage.PreRouteDeregistration || processingStage == DeferredProcessingStage.Final) ? true : false);
				flag2 = flag3;
			}
			return flag2;
		}
	}

	private bool ShouldDeferRouteRegistration
	{
		get
		{
			if (!ShouldDeferRouteDeregistration)
			{
				return _processingStage == DeferredProcessingStage.PreRouteRegistration;
			}
			return true;
		}
	}

	Ship IShipPartNetworkManager<TPart, TComponent>.Ship => Ship;

	public event EventHandler<NetworkRoutesChangedArgs<TPart, TComponent>>? NetworkRoutesChanged;

	public event EventHandler<NetworkChangedArgs<TPart, TComponent>>? NetworkChanged;

	public ShipPartNetworkManager(Ship ship, CommonBasePartsManager<TPart> partsManager)
		: base(ship)
	{
		_subnetworkHandler = new PartSubnetworkHandler<TPart, TComponent>(this);
		partsManager.PartAdding += OnShipPartAdding;
		partsManager.PartRemoving += OnShipPartRemoving;
		partsManager.PartAdded += OnShipPartOperationEnded;
		partsManager.PartRemoved += OnShipPartOperationEnded;
		_portHandler = new PortHandler<TPart, TComponent, TPort>(this);
	}

	public bool TryGetNode(TPart part, [NotNullWhen(true)] out PartNode<TPart, TComponent>? node)
	{
		return _partNodes.TryGetValue(part, out node);
	}

	/// <summary>
	/// Requests network registration for an <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component, which will be notified via callback on confirmation.
	/// Any pending deregistration for the component will be cancelled.
	/// </summary>
	public void RequestComponentRegistration<TRegistrable>(TRegistrable component) where TRegistrable : TComponent, IPartNetworkRegistrable<TPart, TComponent>
	{
		if (_outstandingBatchOperations == 0 && _processingStage == DeferredProcessingStage.None)
		{
			RegisterComponentImmediate<TRegistrable>(component);
		}
		else if (!_pendingDeregistrations.Remove(component))
		{
			_pendingRegistrations.Add(component);
		}
	}

	/// <summary>
	/// Requests network deregistration for a previously registered or pending <see cref="T:Cosmoteer.Ships.Networks.IPartNetworkRegistrable`2" /> component, which will be notified via
	/// callback on confirmation.
	/// Any pending registration for the component will be cancelled.
	/// </summary>
	public void RequestComponentDeregistration<TRegistrable>(TRegistrable component) where TRegistrable : TComponent, IPartNetworkRegistrable<TPart, TComponent>
	{
		if (_outstandingBatchOperations == 0 && _processingStage == DeferredProcessingStage.None)
		{
			DeregisterComponentImmediate<TRegistrable>(component);
		}
		else if (!_pendingRegistrations.Remove(component))
		{
			_pendingDeregistrations.Add(component);
		}
	}

	/// <summary>
	/// Requests network and port registration for a port component, which will be notified via callback on confirmation.
	/// Any pending deregistration for the port will be cancelled.
	/// </summary>
	public void RequestPortRegistration(TPort port)
	{
		if (_outstandingBatchOperations == 0 && _processingStage == DeferredProcessingStage.None)
		{
			RegisterPortImmediate(port);
		}
		else if (!_pendingPortDeregistrations.Remove(port))
		{
			_pendingPortRegistrations.Add(port);
		}
	}

	/// <summary>
	/// Requests network and port deregistration for a previously registered or pending port component, which will be notified via
	/// callback on confirmation.
	/// Any pending registration for the component will be cancelled.
	/// </summary>
	/// <param name="port"></param>
	public void RequestPortDeregistration(TPort port)
	{
		if (_outstandingBatchOperations == 0 && _processingStage == DeferredProcessingStage.None)
		{
			DeregisterPortImmediate(port);
		}
		else if (!_pendingPortRegistrations.Remove(port))
		{
			_pendingPortDeregistrations.Add(port);
		}
	}

	/// <summary>
	/// Request network registration of potential routes between the components of a <paramref name="part" />, returning the key for the routes.
	/// The registered routes will be active whenever their components are present in the network.
	/// </summary>
	/// <param name="key">The key object to attach to the routes, or null to generate a key.</param>
	public object RequestRoutesRegistration(TPart part, IEnumerable<PartNetworkRouteRules> routes, object? key)
	{
		bool keyCreated = key == null;
		if (key == null)
		{
			key = new object();
		}
		if (!ShouldDeferRouteRegistration)
		{
			RegisterRoutesImmediate(part, routes, key);
			return key;
		}
		bool deregistered = false;
		if (!keyCreated)
		{
			deregistered = _CancelRouteDeregistrations();
		}
		if (!deregistered)
		{
			_pendingRouteRegistrations.Add(new RouteRegistrations(part, routes, key));
		}
		return key;
		bool _CancelRouteDeregistrations()
		{
			bool removed = false;
			for (int i = _pendingRouteDeregistrations.Count - 1; i >= 0; i--)
			{
				if (_pendingRouteDeregistrations[i].Key == key)
				{
					removed = true;
					_pendingRouteDeregistrations.RemoveAt(i);
				}
			}
			return removed;
		}
	}

	/// <summary>
	/// Request network deregistration of all previously registered routes in a <paramref name="part" /> attached to a <paramref name="key" />.
	/// </summary>
	public void RequestRoutesDeregistration(TPart part, object key)
	{
		if (!ShouldDeferRouteDeregistration)
		{
			DeregisterRoutesImmediate(part, key);
		}
		else if (!_CancelRouteRegistrations())
		{
			_pendingRouteDeregistrations.Add(new RouteDeregistrations(part, key));
		}
		bool _CancelRouteRegistrations()
		{
			bool removed = false;
			for (int i = _pendingRouteRegistrations.Count - 1; i >= 0; i--)
			{
				if (_pendingRouteRegistrations[i].Key == key)
				{
					removed = true;
					_pendingRouteRegistrations.RemoveAt(i);
				}
			}
			return removed;
		}
	}

	/// <summary>
	/// Registers a <see cref="T:Cosmoteer.Ships.Networks.NetworkRoute`2" /> directly to its constituent <see cref="T:Cosmoteer.Ships.Networks.ComponentNode`2">ComponentNodes</see>.
	/// </summary>
	/// <remarks>Direct routes will not persist through re-registration of their components.</remarks>
	public void RegisterDirectRoute(NetworkRoute<TPart, TComponent> route)
	{
		if (!ShouldDeferRouteRegistration)
		{
			RegisterDirectRouteImmediate(route);
		}
		else if (!_pendingDirectRouteDeregistrations.Remove(route))
		{
			_pendingDirectRouteRegistrations.Add(route);
		}
	}

	/// <summary>
	/// Deregisters a previously registered <see cref="T:Cosmoteer.Ships.Networks.NetworkRoute`2" />, directly removing it from its constituent <see cref="T:Cosmoteer.Ships.Networks.ComponentNode`2">ComponentNodes</see>.
	/// </summary>
	public void DeregisterDirectRoute(NetworkRoute<TPart, TComponent> route)
	{
		if (!ShouldDeferRouteDeregistration)
		{
			DeregisterDirectRouteImmediate(route);
		}
		else if (!_pendingDirectRouteRegistrations.Remove(route))
		{
			_pendingDirectRouteDeregistrations.Add(route);
		}
	}

	/// <summary>
	/// Begin a batch operation on the network, deferring all operations until all ongoing operations are ended via <see cref="M:Cosmoteer.Ships.Networks.ShipPartNetworkManager`3.EndBatchOperation" />.
	/// </summary>
	public void BeginBatchOperation()
	{
		_outstandingBatchOperations++;
	}

	/// <summary>
	/// Ends a batch operation on the network, processing all deferred operations if there are no other ongoing batch operations.
	/// </summary>
	public void EndBatchOperation()
	{
		if (--_outstandingBatchOperations == 0 && _processingStage == DeferredProcessingStage.None)
		{
			ProcessAllPendingOperations();
		}
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_componentNodes.Count.GetIntegrityHash(iHash);
		_subnetworkHandler.GetIntegrityHash(iHash);
	}

	public void DrawDebug(GameDebugTools tools, TPart part)
	{
		if (!_partNodes.TryGetValue(part, out PartNode<TPart, TComponent> partNode))
		{
			return;
		}
		Dictionary<ComponentNode<TPart, TComponent>, ComponentDrawData> drawData = new Dictionary<ComponentNode<TPart, TComponent>, ComponentDrawData>();
		foreach (ComponentNode<TPart, TComponent> node in partNode)
		{
			if (node.Component is IPartNetworkDebugDrawable drawable)
			{
				drawData.Add(node, drawable.GetDebugDrawData());
			}
		}
		List<Segment> connectionsToDraw = new List<Segment>();
		foreach (var (node2, data) in drawData)
		{
			(RotRect, Color)[] toDraw = data.ToDraw;
			for (int i = 0; i < toDraw.Length; i++)
			{
				var (rect, color) = toDraw[i];
				App.Dev.DrawFilledRect(rect, color, tools.Sim);
			}
			foreach (NetworkRoute<TPart, TComponent> edge in node2.OutboundRoutes)
			{
				if (drawData.TryGetValue(edge.Endpoint, out var otherData))
				{
					Vector2 perpDirection = (otherData.ConnectionsRect.Center - data.ConnectionsRect.Center).Normalize().Perp();
					Segment segment = new Segment(data.ConnectionsRect.Center + perpDirection * -0.05f, otherData.ConnectionsRect.Center + perpDirection * -0.05f);
					Segment? originIntersection = segment.FindIntersection(in data.ConnectionsRect);
					Segment? endIntersection = segment.FindIntersection(in otherData.ConnectionsRect);
					if (originIntersection.HasValue)
					{
						segment.Point1 = originIntersection.Value.Point2;
					}
					if (endIntersection.HasValue)
					{
						segment.Point2 = endIntersection.Value.Point1;
					}
					connectionsToDraw.Add(segment);
				}
			}
		}
		foreach (Segment connection in connectionsToDraw)
		{
			App.Dev.DrawLine(connection, Color.Green, tools.Sim);
		}
	}

	private void OnShipPartAdding(TPart obj)
	{
		BeginBatchOperation();
	}

	private void OnShipPartRemoving(object? sender, PartRemovalArgs<TPart> e)
	{
		BeginBatchOperation();
	}

	private void OnShipPartOperationEnded(TPart obj)
	{
		EndBatchOperation();
	}

	private void ProcessAllPendingOperations()
	{
		while (_NeedsProcessing())
		{
			ProcessPendingOperationsOnce();
		}
		bool _NeedsProcessing()
		{
			if (_pendingDeregistrations.Count == 0 && _pendingRegistrations.Count == 0 && _pendingPortDeregistrations.Count == 0 && _pendingPortRegistrations.Count == 0 && _pendingRouteDeregistrations.Count == 0 && _pendingRouteRegistrations.Count == 0 && _pendingDirectRouteDeregistrations.Count == 0)
			{
				return _pendingDirectRouteRegistrations.Count != 0;
			}
			return true;
		}
	}

	private void ProcessPendingOperationsOnce()
	{
		_processingStage = DeferredProcessingStage.PreRouteDeregistration;
		TempList<NetworkRoute<TPart, TComponent>> createdRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		TempList<NetworkRoute<TPart, TComponent>> destroyedRoutes;
		TempList<ComponentNode<TPart, TComponent>> addedComponents;
		TempList<ComponentNode<TPart, TComponent>> removedComponents;
		try
		{
			destroyedRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
			try
			{
				addedComponents = TempList<ComponentNode<TPart, TComponent>>.Alloc();
				try
				{
					removedComponents = TempList<ComponentNode<TPart, TComponent>>.Alloc();
					try
					{
						_DeregisterComponents();
						_DeregisterPorts();
						_processingStage = DeferredProcessingStage.PreRouteRegistration;
						_DeregisterRoutes();
						_DeregisterDirectRoutes();
						_RegisterComponents();
						_RegisterPorts();
						_processingStage = DeferredProcessingStage.RouteRegistration;
						_RegisterRoutes();
						_RegisterDirectRoutes();
						_processingStage = DeferredProcessingStage.Final;
						_pendingRegistrations.Clear();
						_pendingDeregistrations.Clear();
						_pendingPortRegistrations.Clear();
						_pendingPortDeregistrations.Clear();
						_pendingRouteRegistrations.Clear();
						_pendingRouteDeregistrations.Clear();
						_pendingDirectRouteRegistrations.Clear();
						_pendingDirectRouteDeregistrations.Clear();
						NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(createdRoutes, destroyedRoutes));
						NetworkChanged?.Invoke(this, new NetworkChangedArgs<TPart, TComponent>(addedComponents, removedComponents, createdRoutes, destroyedRoutes));
						foreach (ComponentNode<TPart, TComponent> component in addedComponents)
						{
							((IPartNetworkRegistrable<TPart, TComponent>)component.Component).OnNetworkRegistered();
						}
						_processingStage = DeferredProcessingStage.None;
					}
					finally
					{
						if (removedComponents != null)
						{
							((IDisposable)removedComponents).Dispose();
						}
					}
				}
				finally
				{
					if (addedComponents != null)
					{
						((IDisposable)addedComponents).Dispose();
					}
				}
			}
			finally
			{
				if (destroyedRoutes != null)
				{
					((IDisposable)destroyedRoutes).Dispose();
				}
			}
		}
		finally
		{
			if (createdRoutes != null)
			{
				((IDisposable)createdRoutes).Dispose();
			}
		}
		void _DeregisterComponents()
		{
			foreach (IPartNetworkRegistrable<TPart, TComponent> registrable in _pendingDeregistrations)
			{
				if (_componentNodes.Remove(registrable, out ComponentNode<TPart, TComponent> node))
				{
					node.ParentNode.RemoveComponent(node.Component, destroyedRoutes);
					removedComponents.Add(node);
					registrable.OnNetworkDeregistered(this, node.Subnetwork);
				}
			}
		}
		void _DeregisterDirectRoutes()
		{
			foreach (NetworkRoute<TPart, TComponent> directRoute in _pendingDirectRouteDeregistrations)
			{
				if (directRoute.Origin.ParentNode != null && directRoute.Endpoint.ParentNode != null)
				{
					bool originRemoved = directRoute.Origin.OutboundRoutes.Remove(directRoute);
					bool endpointRemoved = directRoute.Endpoint.InboundRoutes.Remove(directRoute);
					destroyedRoutes.Add(directRoute);
				}
			}
		}
		void _DeregisterPorts()
		{
			foreach (TPort port in _pendingPortDeregistrations)
			{
				_portHandler.DeregisterPort(port);
			}
		}
		void _DeregisterRoutes()
		{
			foreach (RouteDeregistrations route in _pendingRouteDeregistrations)
			{
				if (_partNodes.TryGetValue(route.Part, out PartNode<TPart, TComponent> partNode))
				{
					partNode.RemoveRoutes(route.Key, destroyedRoutes);
				}
			}
		}
		void _RegisterComponents()
		{
			foreach (IPartNetworkRegistrable<TPart, TComponent> registrable in _pendingRegistrations)
			{
				TComponent component2 = Unsafe.As<TComponent>(registrable);
				PartNode<TPart, TComponent> partNode = GetOrCreatePartNode(component2.Part);
				ComponentNode<TPart, TComponent> node = partNode.AddComponent(component2, createdRoutes);
				_componentNodes.Add(registrable, node);
				addedComponents.Add(node);
				registrable.OnNetworkRegistering(node);
			}
		}
		void _RegisterDirectRoutes()
		{
			foreach (NetworkRoute<TPart, TComponent> route in _pendingDirectRouteRegistrations)
			{
				route.Origin.OutboundRoutes.Add(route);
				route.Endpoint.InboundRoutes.Add(route);
				createdRoutes.Add(route);
			}
		}
		void _RegisterPorts()
		{
			foreach (TPort port in _pendingPortRegistrations)
			{
				_portHandler.RegisterPort(port);
			}
		}
		void _RegisterRoutes()
		{
			foreach (RouteRegistrations registration in _pendingRouteRegistrations)
			{
				PartNode<TPart, TComponent> node = GetOrCreatePartNode(registration.Part);
				node.AddRoutes(registration.Routes, registration.Key, createdRoutes);
			}
		}
	}

	private void RegisterComponentImmediate<TRegistrable>(TRegistrable component) where TRegistrable : TComponent, IPartNetworkRegistrable<TPart, TComponent>
	{
		using TempList<NetworkRoute<TPart, TComponent>> createdRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		PartNode<TPart, TComponent> partNode = GetOrCreatePartNode(component.Part);
		ComponentNode<TPart, TComponent> node = partNode.AddComponent((TComponent)(object)component, createdRoutes);
		_componentNodes.Add(component, node);
		component.OnNetworkRegistering(node);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(createdRoutes, null));
		EventHandler<NetworkChangedArgs<TPart, TComponent>>? eventHandler = NetworkChanged;
		if (eventHandler != null)
		{
			int num = 1;
			List<ComponentNode<TPart, TComponent>> list = new List<ComponentNode<TPart, TComponent>>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = node;
			eventHandler(this, new NetworkChangedArgs<TPart, TComponent>(list, null, createdRoutes, null));
		}
		component.OnNetworkRegistered();
	}

	private void DeregisterComponentImmediate<TRegistrable>(TRegistrable component) where TRegistrable : TComponent, IPartNetworkRegistrable<TPart, TComponent>
	{
		if (!_componentNodes.Remove(component, out ComponentNode<TPart, TComponent> node))
		{
			return;
		}
		using TempList<NetworkRoute<TPart, TComponent>> destroyedRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		node.ParentNode.RemoveComponent((TComponent)(object)component, destroyedRoutes);
		component.OnNetworkDeregistered(this, node.Subnetwork);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(null, destroyedRoutes));
		EventHandler<NetworkChangedArgs<TPart, TComponent>>? eventHandler = NetworkChanged;
		if (eventHandler != null)
		{
			int num = 1;
			List<ComponentNode<TPart, TComponent>> list = new List<ComponentNode<TPart, TComponent>>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = node;
			eventHandler(this, new NetworkChangedArgs<TPart, TComponent>(null, list, null, destroyedRoutes));
		}
	}

	private void RegisterPortImmediate(TPort port)
	{
		_portHandler.RegisterPort(port);
	}

	private void DeregisterPortImmediate(TPort port)
	{
		_portHandler.DeregisterPort(port);
	}

	private void RegisterRoutesImmediate(TPart part, IEnumerable<PartNetworkRouteRules> routes, object key)
	{
		using TempList<NetworkRoute<TPart, TComponent>> createdRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		PartNode<TPart, TComponent> partNode = GetOrCreatePartNode(part);
		partNode.AddRoutes(routes, key, createdRoutes);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(createdRoutes, null));
		NetworkChanged?.Invoke(this, new NetworkChangedArgs<TPart, TComponent>(null, null, createdRoutes, null));
	}

	private void DeregisterRoutesImmediate(TPart part, object key)
	{
		if (!_partNodes.TryGetValue(part, out PartNode<TPart, TComponent> node))
		{
			return;
		}
		using TempList<NetworkRoute<TPart, TComponent>> destroyedRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		node.RemoveRoutes(key, destroyedRoutes);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(null, destroyedRoutes));
		NetworkChanged?.Invoke(this, new NetworkChangedArgs<TPart, TComponent>(null, null, null, destroyedRoutes));
	}

	private void RegisterDirectRouteImmediate(NetworkRoute<TPart, TComponent> route)
	{
		route.Origin.OutboundRoutes.Add(route);
		route.Endpoint.InboundRoutes.Add(route);
		using TempList<NetworkRoute<TPart, TComponent>> createdRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		createdRoutes.Add(route);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(createdRoutes, null));
		NetworkChanged?.Invoke(this, new NetworkChangedArgs<TPart, TComponent>(null, null, createdRoutes, null));
	}

	private void DeregisterDirectRouteImmediate(NetworkRoute<TPart, TComponent> route)
	{
		bool originRemoved = route.Origin.OutboundRoutes.Remove(route);
		bool endpointRemoved = route.Endpoint.InboundRoutes.Remove(route);
		if (!originRemoved && !endpointRemoved)
		{
			return;
		}
		using TempList<NetworkRoute<TPart, TComponent>> destroyedRoutes = TempList<NetworkRoute<TPart, TComponent>>.Alloc();
		destroyedRoutes.Add(route);
		NetworkRoutesChanged?.Invoke(this, new NetworkRoutesChangedArgs<TPart, TComponent>(null, destroyedRoutes));
		NetworkChanged?.Invoke(this, new NetworkChangedArgs<TPart, TComponent>(null, null, null, destroyedRoutes));
	}

	private PartNode<TPart, TComponent> GetOrCreatePartNode(TPart part)
	{
		if (!_partNodes.TryGetValue(part, out PartNode<TPart, TComponent> node))
		{
			node = new PartNode<TPart, TComponent>(part);
			_partNodes.Add(part, node);
		}
		return node;
	}
}
