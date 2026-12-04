using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Cosmoteer.Source.Ships.Blueprints;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal class NetworkPortBlueprintOverlayRenderer : IBlueprintOverlayRenderer, IDisposable
{
	private abstract class BaseNode
	{
		public int Index = -1;

		public int LowLink = int.MaxValue;

		public bool OnStack;

		public StrongComponent? Component;
	}

	private class NetworkNodeWrapper(ComponentNode<BlueprintPart, BlueprintPartComponent> underlyingNode) : BaseNode
	{
		private List<PortNode>? _outboundPortRoutes;

		public ComponentNode<BlueprintPart, BlueprintPartComponent> UnderlyingNode { get; } = underlyingNode;

		public IEnumerable<PortNode> OutboundPortRoutes
		{
			get
			{
				IEnumerable<PortNode> outboundPortRoutes = _outboundPortRoutes;
				return outboundPortRoutes ?? Enumerable.Empty<PortNode>();
			}
		}

		public void AddPortRoute(PortNode portNode)
		{
			if (_outboundPortRoutes == null)
			{
				_outboundPortRoutes = new List<PortNode>();
			}
			_outboundPortRoutes.Add(portNode);
		}
	}

	private class PortNode(BaseBlueprintPartNetworkPort port) : BaseNode
	{
		public NetworkNodeWrapper? EndpointNode;

		public BaseBlueprintPartNetworkPort Port { get; } = port;
	}

	private class StrongComponent
	{
		public readonly List<BaseNode> Nodes = new List<BaseNode>();

		public readonly List<StrongComponent> AccessibleNeighbours = new List<StrongComponent>();
	}

	private readonly record struct PrimaryPortData(BasePartNetworkPortRules Rules, BaseBlueprintPartNetworkPort? BlueprintPort);

	private readonly record struct PortDrawData(Vector2 Midpoint, Direction Direction, PartNetworkOverlayIcon Icon, PartNetworkOverlayIcon? ConnectedEdgeIcon, bool IsConnected, bool IsRoutableFromPrimary);

	private readonly record struct PartHighlightDrawData(BlueprintPart Part, Color Color);

	private readonly record struct RouteDrawData(Segment Route, bool Bidirectional, bool Connected, bool IsRoutableFromPrimary);

	private readonly record struct RouteDrawDataSet(BasePartNetworkRouteLine LineType, List<RouteDrawData> Data);

	private readonly record struct RouteHubDrawData(Vector2 Location, PartNetworkOverlayIcon Icon, bool IsRoutableFromPrimary);

	private readonly NetworkBlueprintValueOverlayHandler _valueOverlayHandler = new NetworkBlueprintValueOverlayHandler();

	private readonly List<PrimaryPortData> _primaryPorts = new List<PrimaryPortData>();

	private readonly HashSet<PortDrawData> _primaryPortsDrawData = new HashSet<PortDrawData>();

	private readonly HashSet<PortDrawData> _compatiblePortsDrawData = new HashSet<PortDrawData>();

	private readonly HashSet<PartHighlightDrawData> _partHighlightDrawData = new HashSet<PartHighlightDrawData>();

	private readonly List<RouteDrawDataSet> _routeDrawData = new List<RouteDrawDataSet>();

	private readonly List<RouteHubDrawData> _routeHubDrawData = new List<RouteHubDrawData>();

	private GraphicsList<AtlasQuad>? _atlasQuads;

	private GraphicsList<Quad>? _quads;

	private GraphicsList<Quad>? _lineBeginCapQuads;

	private GraphicsList<Quad>? _lineEndCapQuads;

	private RenderTarget? _routeRenderTarget;

	private readonly Stack<BaseNode> _nodeStack = new Stack<BaseNode>();

	private readonly List<BaseNode> _nodes = new List<BaseNode>();

	public static PartNetworkGuiRules Rules => GameApp.Rules.Game.GameGui.PartNetworks;

	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags)
	{
		_primaryPorts.Clear();
		_primaryPortsDrawData.Clear();
		_compatiblePortsDrawData.Clear();
		_partHighlightDrawData.Clear();
		_routeDrawData.Clear();
		_routeHubDrawData.Clear();
		_atlasQuads?.Clear();
		_quads?.Clear();
		_lineBeginCapQuads?.Clear();
		_lineEndCapQuads?.Clear();
		UpdatePrimaryPorts(ship, parts, settings);
		if (_primaryPorts.Count > 0)
		{
			GetCompatibleBlueprintPortDrawData(ship, flags);
		}
		_valueOverlayHandler.Refresh(ship, parts);
	}

	public void DrawEarly(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Draw(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void DrawLate(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		DrawPartHighlights(ship);
		UpdateRouteRenderTarget(ship.Sim);
		DrawRoutes(ship);
		DrawRouteHubs(ship);
		DrawPorts(ship, _primaryPortsDrawData);
		DrawPorts(ship, _compatiblePortsDrawData);
		DrawValueOverlays(ship);
	}

	public void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		DrawPartHighlights(ship);
		UpdateRouteRenderTarget(ship.Sim);
		DrawRoutes(ship);
		DrawRouteHubs(ship);
		DrawPorts(ship, _compatiblePortsDrawData);
		DrawValueOverlays(ship);
	}

	public void Dispose()
	{
		_valueOverlayHandler.Dispose();
		_atlasQuads?.Dispose();
		_quads?.Dispose();
		_lineBeginCapQuads?.Dispose();
		_lineEndCapQuads?.Dispose();
		_routeRenderTarget?.Dispose();
	}

	private void DrawValueOverlays(Ship ship)
	{
		_quads?.Clear();
		if (_quads == null)
		{
			_quads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		_valueOverlayHandler.Draw(ship, _quads);
	}

	private void UpdateRouteRenderTarget(SimRoot sim)
	{
		App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref _routeRenderTarget);
		_routeRenderTarget.SampleMode = TextureSampleMode.Linear;
	}

	private void DrawPartHighlights(Ship ship)
	{
		if (_partHighlightDrawData.Count == 0)
		{
			return;
		}
		_quads?.Clear();
		if (_quads == null)
		{
			_quads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (PartHighlightDrawData data in _partHighlightDrawData)
		{
			_quads.Add(new Quad(data.Part.Rect, data.Color));
		}
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw(_quads);
	}

	private void DrawRoutes(Ship ship)
	{
		if (_routeDrawData.Count == 0)
		{
			return;
		}
		_quads?.Clear();
		if (_quads == null)
		{
			_quads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		_lineBeginCapQuads?.Clear();
		if (_lineBeginCapQuads == null)
		{
			_lineBeginCapQuads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		_lineEndCapQuads?.Clear();
		if (_lineEndCapQuads == null)
		{
			_lineEndCapQuads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (RouteDrawDataSet dataSet in _routeDrawData)
		{
			if (!dataSet.LineType.RenderToSeparateTexture)
			{
				_DrawLines(dataSet);
				continue;
			}
			using (App.Graphics.PushRenderTarget(_routeRenderTarget))
			{
				App.Graphics.Clear(Color.Zero, null, null);
				_DrawLines(dataSet);
			}
			_routeRenderTarget.GenerateMipLevels();
			App.Graphics.SetToMaterial(_routeRenderTarget);
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
			{
				App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
			}
		}
		void _DrawLines(RouteDrawDataSet routeDrawDataSet)
		{
			foreach (RouteDrawData routeData in routeDrawDataSet.Data)
			{
				routeDrawDataSet.LineType.SetQuads(_quads, _lineBeginCapQuads, _lineEndCapQuads, routeData.Route, routeData.Connected, routeData.Bidirectional, routeData.IsRoutableFromPrimary);
			}
			routeDrawDataSet.LineType.Draw(_quads, _lineBeginCapQuads, _lineEndCapQuads);
		}
	}

	private void DrawRouteHubs(Ship ship)
	{
		if (_routeHubDrawData.Count == 0)
		{
			return;
		}
		_atlasQuads?.Clear();
		if (_atlasQuads == null)
		{
			_atlasQuads = new GraphicsList<AtlasQuad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (RouteHubDrawData data in _routeHubDrawData)
		{
			Rect rect = Rect.CenteredOn(data.Location, data.Icon.Sprite.Size);
			Color color = GetIconColor(data.Icon, data.IsRoutableFromPrimary);
			_atlasQuads.Add(new AtlasQuad(rect, color, 0f, 1f, data.Icon.Sprite, ship.Rules.ShipScale));
		}
		App.Graphics.SetToMaterial(Rules.OverlayIconMaterial);
		App.Graphics.Texture = Rules.OverlayIconAtlas;
		App.Graphics.Draw(_atlasQuads);
	}

	private void DrawPorts(Ship ship, ICollection<PortDrawData> dataToDraw)
	{
		if (dataToDraw.Count == 0)
		{
			return;
		}
		_atlasQuads?.Clear();
		if (_atlasQuads == null)
		{
			_atlasQuads = new GraphicsList<AtlasQuad>(App.Graphics, PerformanceMode.DynamicStreaming);
		}
		foreach (PortDrawData data in dataToDraw)
		{
			Rect rect = Rect.CenteredOn(data.Midpoint + Vector2.FromAngle(data.Direction) * data.Icon.EdgeOffset, data.Icon.Sprite.Size);
			Color color = GetIconColor(data.Icon, data.IsRoutableFromPrimary);
			_atlasQuads.Add(new AtlasQuad(rect, color, data.Direction, 0f, 1f, data.Icon.Sprite, ship.Rules.ShipScale));
			if (data.IsConnected && data.ConnectedEdgeIcon != null)
			{
				rect = Rect.CenteredOn(data.Midpoint, data.ConnectedEdgeIcon.Sprite.Size);
				color = GetIconColor(data.ConnectedEdgeIcon, data.IsRoutableFromPrimary);
				_atlasQuads.Add(new AtlasQuad(rect, color, data.Direction, 0f, 1f, data.ConnectedEdgeIcon.Sprite, ship.Rules.ShipScale));
			}
		}
		App.Graphics.SetToMaterial(Rules.OverlayIconMaterial);
		App.Graphics.Texture = Rules.OverlayIconAtlas;
		App.Graphics.Draw(_atlasQuads);
	}

	private static Color GetIconColor(PartNetworkOverlayIcon icon, bool isRoutable)
	{
		if (!isRoutable)
		{
			return icon.UnroutableColorFactor ?? Color.White;
		}
		return Color.White;
	}

	private void UpdatePrimaryPorts(Ship ship, IReadOnlyList<PartOverlayRenderData> primaryParts, IBlueprintOverlaySettingsProvider settings)
	{
		TempQueue<ComponentNode<BlueprintPart, BlueprintPartComponent>> highlightSpreadNodeQueue = null;
		TempHashSet<ComponentNode<BlueprintPart, BlueprintPartComponent>> visitedHighlightSpreadNodes = null;
		foreach (PartOverlayRenderData data in primaryParts)
		{
			if (data.Part != null)
			{
				_GetPortsFromBlueprint(data.Part);
			}
			else
			{
				_GetPortsFromRules(data.Info);
			}
		}
		highlightSpreadNodeQueue?.Dispose();
		visitedHighlightSpreadNodes?.Dispose();
		void _AddHighlightDrawData(BaseBlueprintPartNetworkPort? connectedPort)
		{
			if (connectedPort != null)
			{
				BasePartNetworkPortRules rules = connectedPort.Rules;
				if (rules != null && rules.Overlay.HighlightPartOnPrimaryConnection && connectedPort.Part != null)
				{
					_partHighlightDrawData.Add(new PartHighlightDrawData(connectedPort.Part, connectedPort.Rules.Overlay.PartHighlightColor));
					ID<PartComponentRules>? spreadHighlightThroughNetwork = connectedPort.Rules.Overlay.SpreadHighlightThroughNetwork;
					if (spreadHighlightThroughNetwork.HasValue)
					{
						ID<PartComponentRules> spreadThroughID = spreadHighlightThroughNetwork.GetValueOrDefault();
						IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent> component = connectedPort.Part.GetComponent<IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent>>(spreadThroughID);
						if (component != null)
						{
							ComponentNode<BlueprintPart, BlueprintPartComponent> spreadOrigin = component.NetworkNode;
							if (spreadOrigin != null)
							{
								highlightSpreadNodeQueue?.Clear();
								if (highlightSpreadNodeQueue == null)
								{
									highlightSpreadNodeQueue = TempQueue<ComponentNode<BlueprintPart, BlueprintPartComponent>>.Alloc();
								}
								visitedHighlightSpreadNodes?.Clear();
								if (visitedHighlightSpreadNodes == null)
								{
									visitedHighlightSpreadNodes = TempHashSet<ComponentNode<BlueprintPart, BlueprintPartComponent>>.Alloc();
								}
								highlightSpreadNodeQueue.Enqueue(spreadOrigin);
								ComponentNode<BlueprintPart, BlueprintPartComponent> node;
								while (highlightSpreadNodeQueue.TryDequeue(out node))
								{
									visitedHighlightSpreadNodes.Add(node);
									foreach (NetworkRoute<BlueprintPart, BlueprintPartComponent> route in node.OutboundRoutes)
									{
										if (!visitedHighlightSpreadNodes.Contains(route.Endpoint))
										{
											highlightSpreadNodeQueue.Enqueue(route.Endpoint);
										}
									}
									_partHighlightDrawData.Add(new PartHighlightDrawData(node.Component.Part, connectedPort.Rules.Overlay.PartHighlightColor));
								}
							}
						}
					}
				}
			}
		}
		void _AddPortDrawData(PartInfo info, BasePartNetworkPortRules rules, BaseBlueprintPartNetworkPort? bpPort)
		{
			bool drawIcon = ShouldDrawPortIcon(rules, isPrimary: true, bpPort);
			if (!drawIcon && bpPort == null)
			{
				return;
			}
			ID<PartNetworkOverlayIcon>? overlayIcon = rules.Overlay.OverlayIcon;
			PartNetworkOverlayIcon partNetworkOverlayIcon;
			if (overlayIcon.HasValue)
			{
				ID<PartNetworkOverlayIcon> iconID = overlayIcon.GetValueOrDefault();
				partNetworkOverlayIcon = Rules.OverlayIcons[iconID];
			}
			else
			{
				partNetworkOverlayIcon = Rules.DefaultPortSprite;
			}
			PartNetworkOverlayIcon portSprite = partNetworkOverlayIcon;
			overlayIcon = rules.Overlay.ConnectedEdgeIcon;
			object obj;
			if (overlayIcon.HasValue)
			{
				ID<PartNetworkOverlayIcon> edgeIconID = overlayIcon.GetValueOrDefault();
				obj = Rules.OverlayIcons[edgeIconID];
			}
			else
			{
				obj = null;
			}
			PartNetworkOverlayIcon connectedEdgeIcon = (PartNetworkOverlayIcon)obj;
			foreach (var cells in rules.GetPartCells())
			{
				if (drawIcon)
				{
					PortDrawData portData = GetPortDrawData(info, cells.receiver, cells.other, portSprite, connectedEdgeIcon, isConnected: false, isRoutableFromPrimary: true);
					_primaryPortsDrawData.Add(portData);
				}
				_AddHighlightDrawData(bpPort?.GetConnectedPort(cells.receiver, cells.other));
			}
		}
		void _GetPortsFromBlueprint(BlueprintPart part)
		{
			foreach (BaseBlueprintPartNetworkPort port in part.Components.OfType<BaseBlueprintPartNetworkPort>())
			{
				if (port.IncludeInBlueprintOverlay((ID<PartToggleGuiRules> id) => settings.GetToggleMode(ship, part, id)))
				{
					_primaryPorts.Add(new PrimaryPortData(port.Rules, port));
					_AddPortDrawData(part, port.Rules, port);
				}
			}
		}
		void _GetPortsFromRules(PartInfo info)
		{
			foreach (BasePartNetworkPortRules portRules in info.Rules.GetComponentsRecursive().OfType<BasePartNetworkPortRules>())
			{
				if (portRules.IncludeInBlueprintOverlay((ID<PartToggleGuiRules> id) => settings.GetToggleMode(ship, info, id)))
				{
					_primaryPorts.Add(new PrimaryPortData(portRules, null));
					_AddPortDrawData(info, portRules, null);
				}
			}
		}
	}

	private bool ShouldDrawPortIcon(BasePartNetworkPortRules rules, bool isPrimary, BaseBlueprintPartNetworkPort? port)
	{
		return rules.Overlay.IconDrawMode switch
		{
			PartNetworkPortOverlayIconDrawMode.Never => false, 
			PartNetworkPortOverlayIconDrawMode.Primary => isPrimary, 
			PartNetworkPortOverlayIconDrawMode.CanConnect => port == null || port.CanSupportNewConnection(blueprintPartsOnly: true) || _primaryPorts.Any((PrimaryPortData ppd) => ppd.BlueprintPort != null && port.IsConnectedTo(ppd.BlueprintPort)), 
			PartNetworkPortOverlayIconDrawMode.Always => true, 
			_ => throw new InvalidEnumArgumentException("IconDrawMode"), 
		};
	}

	private void GetStrongComponents(BlueprintPart bpPart, List<StrongComponent> components)
	{
		_nodeStack.Clear();
		_nodes.Clear();
		_InitializeNodes();
		int index = 0;
		foreach (BaseNode node in _nodes)
		{
			if (node.Index < 0)
			{
				_StrongConnect(node);
			}
		}
		foreach (StrongComponent component in components)
		{
			foreach (BaseNode node2 in component.Nodes)
			{
				if (!(node2 is NetworkNodeWrapper wrapper))
				{
					continue;
				}
				foreach (NetworkNodeWrapper neighbour in _GetAccessibleWrapperNeighbours(wrapper))
				{
					if (neighbour.Component != null && neighbour.Component != component && !component.AccessibleNeighbours.Contains(neighbour.Component))
					{
						component.AccessibleNeighbours.Add(neighbour.Component);
					}
				}
			}
		}
		bool _AreRulesCompatibleWithStatePort(BasePartNetworkPortRules p)
		{
			return _primaryPorts.Any((PrimaryPortData ppd) => ppd.Rules.HasCompatibleTypes(p) && p.HasCompatibleTypes(ppd.Rules));
		}
		IEnumerable<BaseNode> _GetAccessibleNeighbours(BaseNode origin)
		{
			if (!(origin is NetworkNodeWrapper wrapper2))
			{
				if (origin is PortNode { EndpointNode: not null } portNode)
				{
					yield return portNode.EndpointNode;
				}
			}
			else
			{
				foreach (PortNode outboundPortRoute in wrapper2.OutboundPortRoutes)
				{
					yield return outboundPortRoute;
				}
				foreach (NetworkRoute<BlueprintPart, BlueprintPartComponent> outboundRoute in wrapper2.UnderlyingNode.OutboundRoutes)
				{
					if (_nodes.TryFind((BaseNode baseNode) => baseNode is NetworkNodeWrapper networkNodeWrapper && networkNodeWrapper.UnderlyingNode == outboundRoute.Endpoint, out var node3))
					{
						yield return node3;
					}
				}
			}
		}
		IEnumerable<NetworkNodeWrapper> _GetAccessibleWrapperNeighbours(NetworkNodeWrapper origin)
		{
			foreach (NetworkRoute<BlueprintPart, BlueprintPartComponent> route in origin.UnderlyingNode.OutboundRoutes.Where((NetworkRoute<BlueprintPart, BlueprintPartComponent> r) => r.Endpoint.ParentNode == origin.UnderlyingNode.ParentNode))
			{
				yield return _nodes.OfType<NetworkNodeWrapper>().First((NetworkNodeWrapper n) => n.UnderlyingNode == route.Endpoint);
			}
		}
		void _InitializeNodes()
		{
			foreach (BlueprintPartComponent component2 in bpPart.Components)
			{
				if (component2 is IPartNetworkNodeProvider<BlueprintPart, BlueprintPartComponent> partNetworkNodeProvider)
				{
					ComponentNode<BlueprintPart, BlueprintPartComponent> networkNode = partNetworkNodeProvider.NetworkNode;
					if (networkNode != null)
					{
						if (_nodes.All((BaseNode n) => (n as NetworkNodeWrapper)?.UnderlyingNode != networkNode))
						{
							_nodes.Add(new NetworkNodeWrapper(networkNode));
						}
						continue;
					}
				}
				if (component2 is BaseBlueprintPartNetworkPort port)
				{
					if (_ShouldIncludePortRoutes(port))
					{
						PortNode portNode = new PortNode(port);
						_nodes.Add(portNode);
						ComponentNode<BlueprintPart, BlueprintPartComponent> endpoint = port.RouteEndpoint?.NetworkNode;
						if (endpoint != null)
						{
							if (!_nodes.TryFindOfType((NetworkNodeWrapper n) => n.UnderlyingNode == endpoint, out NetworkNodeWrapper endNode))
							{
								endNode = new NetworkNodeWrapper(endpoint);
								_nodes.Add(endNode);
							}
							portNode.EndpointNode = endNode;
						}
						ComponentNode<BlueprintPart, BlueprintPartComponent> source = port.RouteSource?.NetworkNode;
						if (source != null)
						{
							if (!_nodes.TryFindOfType((NetworkNodeWrapper n) => n.UnderlyingNode == source, out NetworkNodeWrapper sourceNode))
							{
								sourceNode = new NetworkNodeWrapper(source);
								_nodes.Add(sourceNode);
							}
							sourceNode.AddPortRoute(portNode);
						}
					}
				}
			}
		}
		bool _ShouldIncludePortRoutes(BaseBlueprintPartNetworkPort p)
		{
			if (p.IsActive)
			{
				return _AreRulesCompatibleWithStatePort(p.Rules);
			}
			return false;
		}
		void _StrongConnect(BaseNode baseNode)
		{
			baseNode.Index = index++;
			baseNode.LowLink = baseNode.Index;
			_nodeStack.Push(baseNode);
			baseNode.OnStack = true;
			foreach (BaseNode neighbour2 in _GetAccessibleNeighbours(baseNode))
			{
				if (neighbour2.Index < 0)
				{
					_StrongConnect(neighbour2);
					baseNode.LowLink = Mathx.Min(baseNode.LowLink, neighbour2.LowLink);
				}
				else if (neighbour2.OnStack)
				{
					baseNode.LowLink = Mathx.Min(baseNode.LowLink, neighbour2.LowLink);
				}
			}
			if (baseNode.LowLink == baseNode.Index)
			{
				StrongComponent component2 = new StrongComponent();
				components.Add(component2);
				BaseNode stackNode;
				do
				{
					stackNode = _nodeStack.Pop();
					stackNode.OnStack = false;
					component2.Nodes.Add(stackNode);
					stackNode.Component = component2;
				}
				while (stackNode != baseNode);
			}
		}
	}

	private void GetCompatibleBlueprintPortDrawData(Ship ship, BlueprintOverlayFlags flags)
	{
		TempHashSet<PartSubnetwork<BlueprintPart, BlueprintPartComponent>> primarySubnets = null;
		List<StrongComponent> strongComponents = new List<StrongComponent>();
		List<PortNode> portNodes = new List<PortNode>();
		foreach (BlueprintPart bpPart in ship.BlueprintParts)
		{
			strongComponents.Clear();
			GetStrongComponents(bpPart, strongComponents);
			if (strongComponents.Count == 0)
			{
				continue;
			}
			Rect partRect = bpPart.Rect;
			Vector2? partNetworkOverlayMidpoint = bpPart.Rules.PartNetworkOverlayMidpoint;
			Vector2 vector;
			if (partNetworkOverlayMidpoint.HasValue)
			{
				Vector2 midOffset = partNetworkOverlayMidpoint.GetValueOrDefault();
				vector = partRect.TopLeftCorner + midOffset;
			}
			else
			{
				vector = partRect.Center;
			}
			Vector2 center = vector;
			float offsetPerComponent = 1f / ((float)strongComponents.Count + 1f);
			PartNetworkOverlayIcon hubSprite = Rules.DefaultRouteHubSprite;
			for (int i = 0; i < strongComponents.Count; i++)
			{
				StrongComponent component = strongComponents[i];
				Vector2 offset = _GetOffset(offsetPerComponent, i);
				Vector2 componentCenter = center + offset;
				bool isRoutable = _TryGetComponentNode(component, out var firstNetNode) && _IsRoutableFromPrimary(firstNetNode);
				if (!flags.HasFlag(BlueprintOverlayFlags.NoPlacementInfo) || isRoutable)
				{
					portNodes.Clear();
					portNodes.AddRange(component.Nodes.OfType<PortNode>());
					bool drawHub = _AddComponentPortDrawData(bpPart, ref componentCenter, partRect, offset, isRoutable);
					_AddOutboundComponentRouteData(component, center, componentCenter, offsetPerComponent, isRoutable);
					if ((portNodes.Count > 1) & drawHub)
					{
						_routeHubDrawData.Add(new RouteHubDrawData(componentCenter, hubSprite, isRoutable));
					}
				}
			}
		}
		primarySubnets?.Dispose();
		bool _AddComponentPortDrawData(BlueprintPart blueprintPart, ref Vector2 reference, Rect rect, Vector2 componentOffset, bool isRoutableFromPrimary)
		{
			bool drawHub2 = false;
			foreach (PortNode portNode in portNodes)
			{
				ID<PartNetworkOverlayIcon>? overlayIcon = portNode.Port.Rules.Overlay.OverlayIcon;
				PartNetworkOverlayIcon partNetworkOverlayIcon;
				if (overlayIcon.HasValue)
				{
					ID<PartNetworkOverlayIcon> iconID = overlayIcon.GetValueOrDefault();
					partNetworkOverlayIcon = Rules.OverlayIcons[iconID];
				}
				else
				{
					partNetworkOverlayIcon = Rules.DefaultPortSprite;
				}
				PartNetworkOverlayIcon icon = partNetworkOverlayIcon;
				overlayIcon = portNode.Port.Rules.Overlay.ConnectedEdgeIcon;
				object obj;
				if (overlayIcon.HasValue)
				{
					ID<PartNetworkOverlayIcon> edgeIconID = overlayIcon.GetValueOrDefault();
					obj = Rules.OverlayIcons[edgeIconID];
				}
				else
				{
					obj = null;
				}
				PartNetworkOverlayIcon connectedEdgeIcon = (PartNetworkOverlayIcon)obj;
				foreach (var cells in portNode.Port.Rules.GetPartCells())
				{
					bool isConnected = portNode.Port.GetConnectedPort(cells.receiver, cells.other) != null;
					PortDrawData portData = GetPortDrawData(blueprintPart, cells.receiver, cells.other, icon, connectedEdgeIcon, isConnected, isRoutableFromPrimary);
					if (portNodes.Count == 1)
					{
						reference = portData.Midpoint;
					}
					else
					{
						portData = portData with
						{
							Midpoint = rect.ClampPoint(portData.Midpoint + componentOffset)
						};
					}
					bool shouldDrawPort = ShouldDrawPortIcon(portNode.Port.Rules, isPrimary: false, portNode.Port);
					if (shouldDrawPort && !_primaryPortsDrawData.Contains(portData))
					{
						_compatiblePortsDrawData.Add(portData);
					}
					if (portNodes.Count != 1 && _ShouldDrawPortRoutes(portNode.Port, isConnected))
					{
						ID<BasePartNetworkRouteLine>? routeLine = portNode.Port.Rules.Overlay.RouteLine;
						BasePartNetworkRouteLine basePartNetworkRouteLine;
						if (routeLine.HasValue)
						{
							ID<BasePartNetworkRouteLine> lineID = routeLine.GetValueOrDefault();
							basePartNetworkRouteLine = Rules.RouteLines[lineID];
						}
						else
						{
							basePartNetworkRouteLine = Rules.DefaultRouteLine;
						}
						BasePartNetworkRouteLine line = basePartNetworkRouteLine;
						if (!_routeDrawData.TryFind((RouteDrawDataSet d) => d.LineType == line, out var dataSet))
						{
							dataSet = new RouteDrawDataSet(line, new List<RouteDrawData>());
							_routeDrawData.Add(dataSet);
						}
						Vector2 offset2 = (shouldDrawPort ? (Vector2.FromAngle(portData.Direction) * icon.RouteLineOffset) : Vector2.Zero);
						Vector2 offsetStart = portData.Midpoint + offset2;
						dataSet.Data.Add(new RouteDrawData(new Segment(in offsetStart, in reference), Bidirectional: true, isConnected, isRoutableFromPrimary));
						if (icon.DrawLineToEdgeWhenConnected & isConnected & shouldDrawPort)
						{
							dataSet.Data.Add(new RouteDrawData(new Segment(portData.Midpoint, in offsetStart), Bidirectional: true, isConnected, isRoutableFromPrimary));
						}
						drawHub2 |= portNode.Port.Rules.Overlay.DrawRouteHub;
					}
				}
			}
			return drawHub2;
		}
		void _AddOutboundComponentRouteData(StrongComponent strongComponent, Vector2 partCenter, Vector2 point, float offsetFactorPerComponent, bool isRoutableFromPrimary)
		{
			foreach (StrongComponent accessibleComponent in strongComponent.AccessibleNeighbours)
			{
				int neighbourIndex = strongComponents.IndexOf(accessibleComponent);
				Vector2 neighbourCenter = partCenter + _GetOffset(offsetFactorPerComponent, neighbourIndex);
				BasePartNetworkRouteLine line = Rules.DefaultRouteLine;
				if (!_routeDrawData.TryFind((RouteDrawDataSet d) => d.LineType == line, out var dataSet))
				{
					dataSet = new RouteDrawDataSet(line, new List<RouteDrawData>());
					_routeDrawData.Add(dataSet);
				}
				dataSet.Data.Add(new RouteDrawData(new Segment(in point, in neighbourCenter), Bidirectional: false, Connected: true, isRoutableFromPrimary));
			}
		}
		static Vector2 _GetOffset(float factorPerComponent, int index)
		{
			float normalizedOffset = 1f - factorPerComponent * (float)(index + 1);
			float signedOffset = normalizedOffset - 0.5f;
			return new Vector2(signedOffset, signedOffset);
		}
		bool _IsRoutableFromPrimary(ComponentNode<BlueprintPart, BlueprintPartComponent> sourceNode)
		{
			if (primarySubnets == null)
			{
				primarySubnets = TempHashSet<PartSubnetwork<BlueprintPart, BlueprintPartComponent>>.Alloc();
				foreach (PrimaryPortData primaryPort in _primaryPorts)
				{
					PartSubnetwork<BlueprintPart, BlueprintPartComponent> primarySubnet = primaryPort.BlueprintPort?.RouteSource?.NetworkNode?.Subnetwork;
					if (primarySubnet != null)
					{
						primarySubnets.Add(primarySubnet);
					}
				}
			}
			foreach (PartSubnetwork<BlueprintPart, BlueprintPartComponent> subnet in primarySubnets)
			{
				if (subnet.IsNodeVisible(sourceNode))
				{
					return true;
				}
			}
			return false;
		}
		static bool _ShouldDrawPortRoutes(BaseBlueprintPartNetworkPort p, bool isConnected)
		{
			if (p.Rules.Overlay.RouteDrawMode != PartNetworkPortOverlayRouteDrawMode.Always)
			{
				return (p.Rules.Overlay.RouteDrawMode == PartNetworkPortOverlayRouteDrawMode.Connected) & isConnected;
			}
			return true;
		}
		static bool _TryGetComponentNode(StrongComponent c, [NotNullWhen(true)] out ComponentNode<BlueprintPart, BlueprintPartComponent>? componentNode)
		{
			foreach (BaseNode node in c.Nodes)
			{
				if (!(node is PortNode portNode))
				{
					if (node is NetworkNodeWrapper wrapperNode)
					{
						componentNode = wrapperNode.UnderlyingNode;
						return true;
					}
				}
				else
				{
					componentNode = portNode.Port.RouteSource?.NetworkNode ?? portNode.Port.RouteEndpoint?.NetworkNode;
					if (componentNode != null)
					{
						return true;
					}
				}
			}
			componentNode = null;
			return false;
		}
	}

	private static PortDrawData GetPortDrawData(PartInfo pi, IntVector2 rulesCellA, IntVector2 rulesCellB, PartNetworkOverlayIcon icon, PartNetworkOverlayIcon? connectedEdgeIcon, bool isConnected, bool isRoutableFromPrimary)
	{
		Vector2 a = (Vector2)rulesCellA + Vector2.Half;
		Vector2 b = (Vector2)rulesCellB + Vector2.Half;
		Vector2 shipA = pi.Rules.GetShipRelativePoint(a, pi.Location, pi.Rotation, pi.FlipX);
		Vector2 shipAToB = pi.Rules.GetShipRelativePoint(b, pi.Location, pi.Rotation, pi.FlipX) - shipA;
		return new PortDrawData(shipA + shipAToB / 2f, shipAToB.Direction, icon, connectedEdgeIcon, isConnected, isRoutableFromPrimary);
	}
}
