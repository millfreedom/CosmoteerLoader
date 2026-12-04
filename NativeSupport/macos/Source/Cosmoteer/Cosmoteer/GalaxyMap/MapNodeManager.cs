using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Pathfinding;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// Stores a spatial collection of map nodes.
/// </summary>
internal class MapNodeManager : MapComponent, IDisposable, IReadOnlyCollection<MapNode>, IEnumerable<MapNode>, IEnumerable, INodeProvider<MapNode>, FtlGate.IMapNodeManagerMembers
{
	/// <summary>
	/// Contains members of MapNode that should only be called by MapNodeManager.
	/// </summary>
	public interface IMapNodeMembers
	{
		/// <summary>
		/// Gets or sets the location of this node.
		/// </summary>
		Vector2 Location { get; set; }

		/// <summary>
		/// Gets or sets the unique ID of this node.
		/// </summary>
		ObjectID UniqueID { get; set; }

		/// <summary>
		/// Adds a connection to another node.
		/// </summary>
		void AddConnection(MapNode other);

		/// <summary>
		/// Removes a connection to another node.
		/// </summary>
		void RemoveConnection(MapNode other);

		/// <summary>
		/// Removes all connections from this node.
		/// </summary>
		void ClearConnections();
	}

	private readonly List<MapNode> _nodes = new List<MapNode>();

	private readonly SortedDictionary<ObjectID, MapNode> _nodesByID = new SortedDictionary<ObjectID, MapNode>();

	private readonly GeoTree<MapNode, Vector2> _nodeTree = new GeoTree<MapNode, Vector2>();

	private readonly Dictionary<MapNode, int> _nodeTreeKeys = new Dictionary<MapNode, int>();

	private readonly ThreadLocal<AStarPathfinder<MapNode>> _pathfinders;

	private Circle? _bounds;

	private ObjectID _nextNodeID;

	private readonly ThreadLocal<bool> _requireJumpable = new ThreadLocal<bool>();

	/// <summary>
	/// Gets the MapNode at the specified index.
	/// </summary>
	public MapNode this[int index] => _nodes[index];

	/// <summary>
	/// Gets the MapNode that corresponds to the specified ID, or null if there is no such node.
	/// </summary>
	public MapNode? this[ObjectID id]
	{
		get
		{
			_nodesByID.TryGetValue(id, out MapNode ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets the number of MapNodes in the galaxy map.
	/// </summary>
	public int NodeCount => _nodes.Count;

	/// <summary>
	/// Gets the number of MapNodes in the galaxy map.
	/// </summary>
	int IReadOnlyCollection<MapNode>.Count => NodeCount;

	/// <summary>
	/// Returns all of the connections between map nodes. Only one connection will be returned for each pair of node.
	/// </summary>
	public IEnumerable<(MapNode Node1, MapNode Node2)> Connections
	{
		get
		{
			using IEnumerator<MapNode> enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				MapNode node = enumerator.Current;
				foreach (MapNode adj in node.Connections)
				{
					if (node.CompareTo(adj) < 0)
					{
						yield return (Node1: node, Node2: adj);
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the circular bounds around all the MapNodes in the galaxy map.
	/// </summary>
	public Circle Bounds
	{
		get
		{
			Circle? bounds = _bounds;
			if (!bounds.HasValue)
			{
				_bounds = Circle.BoundPoints(_nodeTree.Positions);
			}
			return _bounds.Value;
		}
	}

	/// <summary>
	/// Gets or sets the node that should be used as the "from" node when rendering a path to the FTL destination.
	/// If null, the actual current node will be used.
	/// </summary>
	public MapNode? OverridePathFromNode { get; set; }

	/// <summary>
	/// Invoked when a MapNode is added to the map.
	/// </summary>
	public event EventHandler<MapNode>? NodeAdded;

	/// <summary>
	/// Invoked when a MapNode is removed from the map.
	/// </summary>
	public event EventHandler<MapNode>? NodeRemoved;

	/// <summary>
	/// Creates a new MapNodeManager.
	/// </summary>
	public MapNodeManager(MapRoot map)
		: base(map)
	{
		RenderBucket = 2;
		_pathfinders = new ThreadLocal<AStarPathfinder<MapNode>>(() => new AStarPathfinder<MapNode>(this), trackAllValues: true);
		++_nextNodeID;
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(Game, "SwitchedSimulation", OnSwitchedSimulation);
		map.Components.Add(this);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this MapNodeManager.
	/// </summary>
	public void Dispose()
	{
		_pathfinders.Dispose();
		_requireJumpable.Dispose();
	}

	/// <summary>
	/// Generates the integrity hash for the map nodes.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_nodes.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified MapNode to the galaxy map.
	/// </summary>
	public void AddNode(MapNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (node.Game != Game)
		{
			throw new ArgumentException("The specified node was not created for this game.", "node");
		}
		while (node.UniqueID == default(ObjectID) || _nodesByID.ContainsKey(node.UniqueID))
		{
			((IMapNodeMembers)node).UniqueID = _nextNodeID++;
		}
		_nodes.Add(node);
		_nodesByID.Add(node.UniqueID, node);
		int key = _nodeTree.AddGetKey(node, node.Location);
		_nodeTreeKeys.Add(node, key);
		ClearPathfinderCaches();
		_bounds = null;
		NodeAdded?.Invoke(this, node);
	}

	/// <summary>
	/// Removes the specified MapNode from the galaxy map.
	/// Any connections between this node and any other nodes will also be removed.
	/// </summary>
	public void RemoveNode(MapNode node, bool removeConnections = true, bool removeFromSimArchive = true)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		_nodesByID.TryGetValue(node.UniqueID, out MapNode cur);
		if (node != cur)
		{
			throw new ArgumentException("The specified MapNode is not contained by this MapNodeManager.", "node");
		}
		_nodes.Remove(node);
		_nodesByID.Remove(node.UniqueID);
		_nodeTree.Remove(_nodeTreeKeys[node]);
		_nodeTreeKeys.Remove(node);
		if (removeConnections)
		{
			foreach (MapNode adj in node.Connections)
			{
				((IMapNodeMembers)adj).RemoveConnection(node);
			}
			((IMapNodeMembers)node).ClearConnections();
		}
		if (removeFromSimArchive)
		{
			Game.SimArchive.RemoveSim(node);
		}
		ClearPathfinderCaches();
		_bounds = null;
		NodeRemoved?.Invoke(this, node);
	}

	/// <summary>
	/// Moves a node to a new location.
	/// </summary>
	public void MoveNode(MapNode node, Vector2 newLoc)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		RemoveNode(node, removeConnections: false, removeFromSimArchive: false);
		((IMapNodeMembers)node).Location = newLoc;
		AddNode(node);
		ClearPathfinderCaches();
		_bounds = null;
	}

	/// <summary>
	/// Removes all nodes from the galaxy map.
	/// </summary>
	public void Clear()
	{
		using (IEnumerator<MapNode> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				MapNode node = enumerator.Current;
				((IMapNodeMembers)node).ClearConnections();
			}
		}
		_nodesByID.Clear();
		_nodeTree.Clear();
		ClearPathfinderCaches();
		_bounds = null;
	}

	/// <summary>
	/// Adds an FTL connection between two nodes.
	/// </summary>
	public void AddConnection(MapNode node1, MapNode node2)
	{
		if (node1 == null)
		{
			throw new ArgumentNullException("node1");
		}
		if (node2 == null)
		{
			throw new ArgumentNullException("node2");
		}
		if (!ContainsNode(node1))
		{
			throw new ArgumentException("Does not contain node1.", "node1");
		}
		if (!ContainsNode(node2))
		{
			throw new ArgumentException("Does not contain node2.", "node2");
		}
		((IMapNodeMembers)node1).AddConnection(node2);
		((IMapNodeMembers)node2).AddConnection(node1);
		ClearPathfinderCaches();
	}

	/// <summary>
	/// Removes an FTL connection between two nodes.
	/// </summary>
	public void RemoveConnection(MapNode node1, MapNode node2)
	{
		if (node1 == null)
		{
			throw new ArgumentNullException("node1");
		}
		if (node2 == null)
		{
			throw new ArgumentNullException("node2");
		}
		if (!ContainsNode(node1))
		{
			throw new ArgumentException("Does not contain node1.", "node1");
		}
		if (!ContainsNode(node2))
		{
			throw new ArgumentException("Does not contain node2.", "node2");
		}
		((IMapNodeMembers)node1).RemoveConnection(node2);
		((IMapNodeMembers)node2).RemoveConnection(node1);
		ClearPathfinderCaches();
	}

	/// <summary>
	/// Draws the FTL path to the specified destination node.
	/// </summary>
	public void DrawCoursePath(MapNode dest)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		using TempList<MapNode> path = TempList<MapNode>.Alloc();
		float length = Map.Nodes.FindPathBetween(OverridePathFromNode ?? Game.CurrentMapNode, dest, path, requireJumpable: true);
		if (!float.IsPositiveInfinity(length))
		{
			float curLength = 0f;
			for (int i = 0; i < path.Count - 1; i++)
			{
				Vector2 start = path[i].Location;
				Vector2 end = path[i + 1].Location;
				curLength += start.DistanceTo(in end);
				float scale = Mathx.Sqrt(Map.Camera.Node.WorldUniformScale);
				Rules.CourseLine.Draw(start, end, Color.White, scale, 0f - curLength - (float)App.Clock.Time * Rules.CourseLinePulseSpeed);
			}
		}
	}

	/// <summary>
	/// Draws an FTL path line between the specified points.
	/// </summary>
	public void DrawCourseLine(Vector2 start, Vector2 end, Color? colorFactor = null)
	{
		float scale = Mathx.Sqrt(Map.Camera.Node.WorldUniformScale);
		Rules.CourseLine.Draw(start, end, colorFactor ?? Color.White, scale, (float)(-App.Clock.Time) * Rules.CourseLinePulseSpeed);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the MapNodes.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the MapNodes.
	/// </summary>
	public IEnumerator<MapNode> GetEnumerator()
	{
		return _nodes.GetEnumerator();
	}

	/// <summary>
	/// Returns whether the galaxy map contains the specified node.
	/// </summary>
	public bool ContainsNode(MapNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		return this[node.UniqueID] == node;
	}

	/// <summary>
	/// Puts all of the nodes within the specified shape into the specified collection.
	/// </summary>
	public void FindNodesWithin<TShape>(TShape shape, ICollection<MapNode> found) where TShape : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (shape == null)
		{
			throw new ArgumentNullException("shape");
		}
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<MapNode, Vector2>> list = TempList<Geo<MapNode, Vector2>>.Alloc();
		_nodeTree.FindWithin(shape, list);
		int count = list.Count;
		for (int i = 0; i < count; i++)
		{
			found.Add(list[i].Object);
		}
	}

	/// <summary>
	/// Returns all of the nodes within the specified shape.
	/// </summary>
	public IEnumerable<MapNode> FindNodesWithin<TShape>(TShape shape) where TShape : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (shape == null)
		{
			throw new ArgumentNullException("shape");
		}
		foreach (Geo<MapNode, Vector2> item in _nodeTree.FindWithin(shape))
		{
			yield return item.Object;
		}
	}

	/// <summary>
	/// Returns whether there are any map nodes within the specified shape.
	/// </summary>
	public bool HasNodesWithin<TShape>(TShape shape, Predicate<MapNode>? condition = null) where TShape : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (shape == null)
		{
			throw new ArgumentNullException("shape");
		}
		if (condition != null)
		{
			return _nodeTree.HasWithin(shape, uint.MaxValue, (Geo<MapNode, Vector2> geo) => condition(geo.Object));
		}
		return _nodeTree.HasWithin(shape);
	}

	/// <summary>
	/// Finds the shortest FTL jump path between the specified nodes.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	/// <returns>The total distance of the shortest path found, or positive infinity if no path could be found.</returns>
	public float FindPathBetween(MapNode from, MapNode to, ICollection<MapNode>? path, bool requireJumpable)
	{
		_requireJumpable.Value = requireJumpable;
		return _pathfinders.Value.FindShortestPath(from, to, path);
	}

	/// <summary>
	/// Returns the distance of the shortest path between the specified nodes, or positive infinity if no path could be found.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	public float FindDistanceBetween(MapNode from, MapNode to, bool requireJumpable)
	{
		_requireJumpable.Value = requireJumpable;
		return _pathfinders.Value.FindShortestPath(from, to, null);
	}

	/// <summary>
	/// Finds the shortest path from the current node to the specified node.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	/// <returns>The total distance of the shortest path found, or positive infinity if no path could be found.</returns>
	public float FindPathTo(MapNode to, ICollection<MapNode>? path, bool requireJumpable)
	{
		return FindPathBetween(Game.CurrentMapNode, to, path, requireJumpable);
	}

	/// <summary>
	/// Returns the distance of the shortest path from the current node to the specified node, or positive infinity if no path could be found.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	public float FindDistanceTo(MapNode to, bool requireJumpable)
	{
		return FindDistanceBetween(Game.CurrentMapNode, to, requireJumpable);
	}

	/// <summary>
	/// Returns the first node in the path to the specified node, or null if there is no path.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	public MapNode? GetFirstNodeInPathTo(MapNode dest, bool requireJumpable)
	{
		using TempList<MapNode> path = TempList<MapNode>.Alloc();
		FindPathTo(dest, path, requireJumpable);
		return (path.Count >= 2) ? path[1] : null;
	}

	/// <summary>
	/// Returns the last node in the path to the specified node, or null if there is no path.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	public MapNode? GetLastNodeInPathTo(MapNode dest, bool requireJumpable)
	{
		using TempList<MapNode> path = TempList<MapNode>.Alloc();
		FindPathTo(dest, path, requireJumpable);
		object result;
		if (path.Count < 2)
		{
			result = null;
		}
		else
		{
			result = path[path.Count - 2];
		}
		return (MapNode?)result;
	}

	/// <summary>
	/// Starting at the specified node, returns all nodes in closest-first order.
	/// </summary>
	/// <param name="requireJumpable">If true, then only path connections that can be jumped through by the player will be traversed.</param>
	public IEnumerable<(MapNode, float Distance)> SearchAllNodesFrom(MapNode node, bool requireJumpable)
	{
		_requireJumpable.Value = requireJumpable;
		return _pathfinders.Value.FindAllShortestPaths(node);
	}

	/// <summary>
	/// Returns the map node that is underneath the mouse cursor.
	/// </summary>
	public MapNode? GetNodeUnderCursor(Predicate<MapNode>? condition = null)
	{
		MapNode closest = GetNodeClosestTo(Map.WorldMouseLoc, condition);
		float radius = Mathx.Sqrt(Map.Camera.Node.UniformScale) * Rules.NodeClickRadius;
		if (closest != null && closest.Location.DistanceTo(Map.WorldMouseLoc) < radius / 2f)
		{
			return closest;
		}
		return null;
	}

	/// <summary>
	/// Returns the connection that is underneath the mouse cursor.
	/// </summary>
	public (MapNode Node1, MapNode Node2)? GetConnectionUnderCursor()
	{
		(MapNode, MapNode)? closest = null;
		float closestSqrDist = float.MaxValue;
		float sqrDistThreshold = Mathx.Sqrt(Map.Camera.Node.UniformScale) * Rules.ConnectionClickDistance;
		foreach (var connection in Connections)
		{
			float sqrDist = new Segment(connection.Node1.Location, connection.Node2.Location).DistanceSquaredTo(Map.WorldMouseLoc);
			if (sqrDist <= sqrDistThreshold.Squared() && sqrDist < closestSqrDist)
			{
				closest = connection;
			}
		}
		return closest;
	}

	/// <summary>
	/// Returns the map node that is closest to the specified point, or null if there are no map nodes.
	/// </summary>
	public MapNode? GetNodeClosestTo(Vector2 point, Predicate<MapNode>? condition = null)
	{
		if (condition != null)
		{
			foreach (var geo in _nodeTree.FindClosest(point))
			{
				if (condition(geo.Geo.Object))
				{
					return geo.Geo.Object;
				}
			}
			return null;
		}
		return _nodeTree.FindSingleClosest(point)?.Geo.Object;
	}

	/// <summary>
	/// Returns whether there are any existing connections that would overlap a new connection.
	/// </summary>
	public bool HasIntersectingConnections(MapNode existingNode, Vector2 newNode)
	{
		if (existingNode == null)
		{
			throw new ArgumentNullException("existingNode");
		}
		Segment s1 = new Segment(existingNode.Location, in newNode);
		using (IEnumerator<MapNode> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				MapNode n1 = enumerator.Current;
				if (n1 == existingNode)
				{
					continue;
				}
				foreach (MapNode n2 in n1.Connections)
				{
					if (n2 != existingNode && s1.IntersectsWith(new Segment(n1.Location, n2.Location)))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the player can make an FTL jump to the specified node.
	/// </summary>
	public bool CanJumpTo(MapNode dest)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (dest != Game.CurrentMapNode)
		{
			return !float.IsPositiveInfinity(FindPathTo(dest, null, requireJumpable: true));
		}
		return false;
	}

	/// <summary>
	/// Reads the contents of this MapNodeManager from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Clear();
		using SerialState state = SerialState.BeginOperation();
		Queue<Action> postReadActions = new Queue<Action>();
		state.SetCustomObject(postReadActions);
		List<MapNode> nodes = reader.ReadFromPath<List<MapNode>>("Nodes");
		Action action;
		while (postReadActions.TryDequeue(out action))
		{
			action();
		}
		foreach (MapNode node in nodes)
		{
			AddNode(node);
		}
	}

	/// <summary>
	/// Writes the contents of this MapNodeManager to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<MapNode> nodes = new List<MapNode>(this);
		writer.WriteToPath("Nodes", nodes);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the nodes adjacent to the specified node.
	/// </summary>
	IEnumerable<MapNode> INodeProvider<MapNode>.GetAdjacentNodes(MapNode node)
	{
		if (_requireJumpable.Value)
		{
			return _Iterate();
		}
		return node.Connections;
		IEnumerable<MapNode> _Iterate()
		{
			foreach (MapNode toNode in node.Connections)
			{
				if (Game.Mode.CanJumpBetween(node, toNode))
				{
					yield return toNode;
				}
			}
		}
	}

	/// <summary>
	/// Returns the distance between the specified adjacent nodes.
	/// </summary>
	float INodeProvider<MapNode>.GetDistanceBetween(MapNode node1, MapNode node2)
	{
		return node1.Location.DistanceTo(node2.Location);
	}

	/// <summary>
	/// Returns the estimated the distance between the specified not-necessarily-adjacent nodes.
	/// </summary>
	float INodeProvider<MapNode>.EstimateDistanceBetween(MapNode node1, MapNode node2)
	{
		return node1.Location.DistanceTo(node2.Location);
	}

	/// <summary>
	/// Called by an FtlGate when it is added to the current game simulation.
	/// </summary>
	void FtlGate.IMapNodeManagerMembers.OnFtlGateAdded(FtlGate gate)
	{
		ClearPathfinderCaches();
	}

	/// <summary>
	/// Called by an FtlGate when it is removed from the current game simulation.
	/// </summary>
	void FtlGate.IMapNodeManagerMembers.OnFtlGateRemoved(FtlGate gate)
	{
		ClearPathfinderCaches();
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		float scale = Mathx.Sqrt(camera.Node.WorldUniformScale);
		MapNode curUnderCursor = GetNodeUnderCursor();
		if (curUnderCursor != null && !Game.Gui.Reacted)
		{
			Game.Gui.SetGameObjectForToolTip(curUnderCursor, Map.Viewport);
		}
		using (App.Graphics.PushTransformMultiply(Node.WorldTransform))
		{
			foreach (MapNode node in _nodes)
			{
				node.DrawConnections(scale);
			}
			Game.Gui.GetSelectionState()?.DrawMapUnderlay(scale);
			if (Game.DestinationMapNode.Displayed != null)
			{
				DrawCoursePath(Game.DestinationMapNode.Displayed);
				float t = Mathx.InverseLerp(Game.DestinationChangedTime, Game.DestinationChangedTime + Rules.DestNodeFromTime, App.Clock.Time);
				Color colorFactor = Color.Lerp(in Rules.DestNodeFromColor, in Color.White, t);
				float scaleFactor = Mathx.Lerp(Rules.DestNodeFromScale, 1f, t);
				Angle extraAngle = Angle.Lerp(Rules.DestNodeFromRot, Angle.Zero, t);
				Game.DestinationMapNode.Displayed.DrawDestination(camera.Node.UniformScale * scaleFactor, camera.Node.Rotation + extraAngle, colorFactor);
			}
			if (Game.Gui.RootWidget.SelfActive)
			{
				Game.CurrentMapNode.DrawSelection(camera.Node.UniformScale, camera.Node.Rotation);
			}
			Time time = App.Clock.Time;
			Time? time2 = (Game.Gui.GetSelectionState() as MapFtlJumpState)?.TimeActivated;
			Time? ftlModeTime = time - time2;
			foreach (MapNode node2 in _nodes)
			{
				node2.Draw(scale, camera.Node.Rotation, ftlModeTime);
				Game.Mode.DrawMapNodeExtras(node2, scale, camera.Node.Rotation);
			}
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
			{
				foreach (MapNode node3 in _nodes)
				{
					node3.DrawName(scale, camera.Node.Rotation, curUnderCursor == node3, ftlModeTime.HasValue);
				}
			}
			if (Game.Gui.RootWidget.SelfActive)
			{
				Game.Gui.GetSelectionState()?.DrawMapOverlay(scale);
			}
		}
	}

	/// <summary>
	/// Called when the current simulation has been switched.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		ClearPathfinderCaches();
	}

	/// <summary>
	/// Clears the cache of all pathfinder objects.
	/// </summary>
	private void ClearPathfinderCaches()
	{
		foreach (AStarPathfinder<MapNode> pathfinder in _pathfinders.Values)
		{
			pathfinder.ClearCache();
		}
	}
}
