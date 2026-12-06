using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Pathfinding;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Manages the nebula triangle grid for a particular simulation.
/// </summary>
internal class SimNebulasManager : SimComponent, IDisposable
{
	/// <summary>
	/// Stores the three corner coordinates of a triangle.
	/// </summary>
	private record struct Triangle(Vector2 P1Min, Vector2 P1Max, Vector2 P2Min, Vector2 P2Max, Vector2 P3Min, Vector2 P3Max, float A1 = 1f, float A2 = 1f, float A3 = 1f)
	{
		public Triangle(Vector2 p1, Vector2 p2, Vector2 p3, float a1 = 1f, float a2 = 1f, float a3 = 1f)
			: this(p1, p1, p2, p2, p3, p3, a1, a2, a3)
		{
		}
	}

	/// <summary>
	/// A dictionary key that can be used to access a particular region.
	/// </summary>
	private record struct RegionKey(IntVector2 Region, ID<NebulaTypeRules> Type);

	/// <summary>
	/// Renders a particular rectangular region of nebulas of a given type.
	/// </summary>
	private class RenderRegion : SceneComponent, IDisposable
	{
		private readonly SimNebulasManager _manager;

		private readonly NebulaTypeRules _type;

		private readonly RegionKey _key;

		private readonly IntRect _area;

		private GraphicsArray<NebulaTri>? _triangles;

		/// <summary>
		/// Gets the world-relative render bounds for this region.
		/// </summary>
		public Rect Bounds { get; }

		/// <summary>
		/// Creates a RenderRegion for the specified type and area of nebula.
		/// </summary>
		public RenderRegion(SimNebulasManager manager, NebulaTypeRules type, RegionKey key, IntRect area)
		{
			_manager = manager;
			_type = type;
			_key = key;
			_area = area;
			RenderBucket = -1068;
			float triSize = _manager.TriangleSize;
			Vector2 topLeft = _GetTopLeftCorner(new TriCoord(_area.Left, _area.Top));
			Vector2 botRight = _GetBottomRightCorner(new TriCoord(_area.Right - 1, _area.Bottom - 1));
			Bounds = Rect.FromEdges(topLeft.X, topLeft.Y, botRight.X, botRight.Y).Inflate(_type.DefaultVisualFeather.Max * _manager.Sim.Mode.GetNebulaSizeFactor());
			Vector2 _GetBottomRightCorner(TriCoord tri)
			{
				if (tri.IsUp)
				{
					return tri.GetCorner(1) * triSize;
				}
				tri.GetCorners(out var _, out var c1, out var c2);
				return new Vector2(c1.X * triSize, c2.Y * triSize);
			}
			Vector2 _GetTopLeftCorner(TriCoord tri)
			{
				if (tri.IsUp)
				{
					tri.GetCorners(out var c0, out var _, out var c2);
					return new Vector2(c2.X * triSize, c0.Y * triSize);
				}
				return tri.GetCorner(0) * triSize;
			}
		}

		/// <summary>
		/// Releases the video memory allocated by this RenderRegion.
		/// </summary>
		public void Dispose()
		{
			_triangles?.Dispose();
			_triangles = null;
		}

		/// <summary>
		/// Informs this RenderRegion that it needs to refresh its render geometry.
		/// </summary>
		public void NeedsRefresh()
		{
			_triangles?.Dispose();
			_triangles = null;
		}

		/// <summary>
		/// Renders a layer of nebulas. Assumes the appropriate material has already been set.
		/// </summary>
		public void Render()
		{
			App.Graphics.Draw(_triangles);
		}

		/// <summary>
		/// Should be called before this region is rendered to the minimap.
		/// </summary>
		/// <returns>Whether it should indeed be rendered to the minimap.</returns>
		public bool OnBeforeMinimapDraw()
		{
			if (_triangles == null && !Refresh())
			{
				return false;
			}
			return true;
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			if (_triangles != null || Refresh())
			{
				if (_type.MaterialLow != null || _type.NormalsMaterialLow != null || _type.DiffuseMaterialLow != null)
				{
					_AddToRenderList(_manager._toRenderLow);
				}
				if (_type.MaterialMiddle != null || _type.NormalsMaterialMiddle != null || _type.DiffuseMaterialMiddle != null)
				{
					_AddToRenderList(_manager._toRenderMiddle);
				}
				if (_type.MaterialHigh != null || _type.NormalsMaterialHigh != null || _type.DiffuseMaterialHigh != null)
				{
					_AddToRenderList(_manager._toRenderHigh);
				}
			}
			void _AddToRenderList(Dictionary<NebulaTypeRules, List<RenderRegion>> dict)
			{
				if (!dict.TryGetValue(_type, out List<RenderRegion> list))
				{
					dict.Add(_type, list = new List<RenderRegion>());
				}
				list.Add(this);
			}
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport? viewport, SceneCamera? camera, SceneRoot? root, RotRect viewRect)
		{
			return Bounds;
		}

		/// <summary>
		/// Refreshes the render geometry for this region of nebulas.
		/// </summary>
		/// <returns>True if there is anything to render.</returns>
		private bool Refresh()
		{
			float sizeFactor = _manager.Sim.Mode.GetNebulaSizeFactor();
			List<Triangle> triangles = new List<Triangle>();
			for (int y = _area.Top; y < _area.Bottom; y++)
			{
				for (int x = _area.Left; x < _area.Right; x++)
				{
					TriCoord tri = new TriCoord(x, y);
					ID<NebulaTypeRules> type = _manager[tri];
					if (type == _type.ID)
					{
						_manager.GetDrawTriangles(tri, _type, triangles, sizeFactor);
					}
					else
					{
						_manager.GetEmptyDrawTriangles(tri, _type, triangles, sizeFactor);
					}
				}
			}
			if (triangles.Count > 0)
			{
				NebulaTri[] array = new NebulaTri[triangles.Count];
				for (int i = 0; i < triangles.Count; i++)
				{
					Triangle t = triangles[i];
					Color color = Color.White;
					Color color2 = color;
					color2.A = color.A * t.A1;
					Color c1 = color2;
					color2 = color;
					color2.A = color.A * t.A2;
					Color c2 = color2;
					color2 = color;
					color2.A = color.A * t.A3;
					Color c3 = color2;
					NebulaVert v1 = new NebulaVert(t.P1Min, t.P1Max, c1);
					NebulaVert v2 = new NebulaVert(t.P2Min, t.P2Max, c2);
					NebulaVert v3 = new NebulaVert(t.P3Min, t.P3Max, c3);
					array[i] = new NebulaTri(v1, v2, v3);
				}
				_triangles = App.Graphics.CreateGraphicsArray(array, PerformanceMode.Immutable);
				return true;
			}
			RootNode.Components.Remove(this);
			_manager._regions.Remove(_key);
			return false;
		}
	}

	/// <summary>
	/// Stores vertex information for a single nebula triangle vertex.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private struct NebulaVert(Vector2 locMin, Vector2 locMax, Color color)
	{
		[VertexField(Semantic.Position, 0)]
		public Vector2 LocationMin = locMin;

		[VertexField(Semantic.Position, 1)]
		public Vector2 LocationMax = locMax;

		[VertexField(Semantic.Color, 0)]
		public Color Color = color;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 1, typeof(NebulaVert), new ushort[] { 0, 1, 2 })]
	private struct NebulaTri(NebulaVert v1, NebulaVert v2, NebulaVert v3)
	{
		public NebulaVert V1 = v1;

		public NebulaVert V2 = v2;

		public NebulaVert V3 = v3;
	}

	/// <summary>
	/// Contains members of ShipNebulasTracker that should only be called by SimNebulasManager.
	/// </summary>
	public interface IShipNebulasTrackerMembers
	{
		/// <summary>
		/// Sets the amount by which this ship is immersed in the specified type of nebula.
		/// 0.0 means the ship is not at all inside the nebula.
		/// 1.0 means the ship is fully inside the nebula.
		/// </summary>
		void SetNebulaStrength(NebulaTypeRules type, float strength, out float prevStrength, int? contiguityIndex);

		/// <summary>
		/// Sets all nebula strengths to 0.
		/// </summary>
		void Clear();
	}

	/// <summary>
	/// Contains members of SpaceCrew that should only be called by SimNebulasManager.
	/// </summary>
	public interface ISpaceCrewMembers
	{
		/// <summary>
		/// Gets or sets whether this SpaceCrew is inside a nebula that hides it to outside observers not within the same index.
		/// </summary>
		int? IsHiddenToSight { get; set; }
	}

	/// <summary>
	/// Contains members of Nugget that should only be called by the SimNebulasManager.
	/// </summary>
	public interface INuggetMembers
	{
		/// <summary>
		/// Gets or sets whether this nugget is inside a nebula that hides it to outside observers not within the same index.
		/// </summary>
		int? IsHiddenToSight { get; set; }
	}

	/// <summary>
	/// Implements IGameObjectTooltip to show a tooltip over unexplored areas.
	/// </summary>
	private class ToolTipSource : IGameObjectToolTip
	{
		private readonly SimRoot _sim;

		/// <summary>
		/// Gets the text to display on the tool-tip, or null to not display a tool-tip.
		/// </summary>
		public ITextProvider? ToolTipText => _sim.Nebulas.GetDominantInsideType(_sim.WorldMouseLoc, NebulaFeatherType.LogicalFeather, 0f, onlyIfExplored: true)?.TypeRules.ToolTipKey;

		/// <summary>
		/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
		/// </summary>
		public RotRect WorldRect => new RotRect(_sim.WorldMouseLoc, in Vector2.Zero, Direction.Zero);

		/// <summary>
		/// Gets whether this game object should display a tool-tip.
		/// </summary>
		public bool IsValid => true;

		/// <summary>
		/// Creates a ToolTipSource.
		/// </summary>
		public ToolTipSource(SimRoot sim)
		{
			_sim = sim;
		}
	}

	/// <summary>
	/// Stores state needed by a thread's pathfind operation.
	/// </summary>
	private class PathfinderState : INodeProvider<TriCoord>
	{
		private readonly SimNebulasManager _nebulas;

		private readonly AStarPathfinder<TriCoord> _pathfinder;

		private readonly HashSet<NebulaTypeRules> _treatAsPassable = new HashSet<NebulaTypeRules>();

		private HashSet<ID<SimObjectSpawner>>? _avoidDoodadTags;

		private bool _onlyIfExplored;

		private bool _avoidedNebulas;

		/// <summary>
		/// Creates a new PathfinderState object.
		/// </summary>
		public PathfinderState(SimNebulasManager nebulas)
		{
			_nebulas = nebulas;
			_pathfinder = new AStarPathfinder<TriCoord>(this);
			_pathfinder.EnableCaching = false;
			_pathfinder.EnableGroupIterationLimits = true;
		}

		/// <summary>
		/// Finds the shortest path between the specified start and end coordinates.
		/// </summary>
		public float FindShortestPath(Vector2 start, Vector2 end, ICollection<TriCoord>? path, out bool avoidedNebulas, bool onlyIfExplored = false, IReadOnlyCollection<NebulaTypeRules>? treatAsPassable = null, HashSet<ID<SimObjectSpawner>>? avoidDoodadTags = null)
		{
			_onlyIfExplored = onlyIfExplored;
			_avoidedNebulas = false;
			if (treatAsPassable != null)
			{
				_treatAsPassable.AddRange(treatAsPassable);
			}
			_avoidDoodadTags = avoidDoodadTags;
			TriCoord startTri = _nebulas.GetCoordUnderWorldPoint(start);
			TriCoord endTri = _nebulas.GetCoordUnderWorldPoint(end);
			using TempList<TriCoord> startingTris = TempList<TriCoord>.Alloc();
			NebulaTypeRules startType = _nebulas.GetTypeAt(startTri, onlyIfExplored);
			if (startType == null || !startType.DefaultAvoidDistance.HasValue || _treatAsPassable.Contains(startType))
			{
				startingTris.Add(startTri);
			}
			if (startingTris.Count == 0)
			{
				float triSize = _nebulas.TriangleSize;
				GetNearestCorner(startTri, start, triSize, out var _, out var _, out var _, out var opposite, out var left, out var right, out var leftsRight, out var rightsLeft);
				if (IsPassable(opposite, triSize))
				{
					startingTris.Add(opposite);
				}
				if (IsPassable(left, triSize))
				{
					startingTris.Add(left);
				}
				if (IsPassable(right, triSize))
				{
					startingTris.Add(right);
				}
				if (IsPassable(leftsRight, triSize))
				{
					startingTris.Add(leftsRight);
				}
				if (IsPassable(rightsLeft, triSize))
				{
					startingTris.Add(rightsLeft);
				}
			}
			float ret = _pathfinder.FindShortestPath(startingTris, endTri, path);
			_treatAsPassable.Clear();
			_avoidDoodadTags = null;
			avoidedNebulas = _avoidedNebulas;
			return ret;
		}

		/// <summary>
		/// Returns an enumerator that iterates through the nodes adjacent to the specified node.
		/// </summary>
		IEnumerable<TriCoord> INodeProvider<TriCoord>.GetAdjacentNodes(TriCoord node)
		{
			float triSize = _nebulas.TriangleSize;
			TriCoord adj0 = node.GetAtEdge(0);
			if (IsPassable(adj0, triSize))
			{
				yield return adj0;
			}
			TriCoord adj1 = node.GetAtEdge(1);
			if (IsPassable(adj1, triSize))
			{
				yield return adj1;
			}
			TriCoord adj2 = node.GetAtEdge(2);
			if (IsPassable(adj2, triSize))
			{
				yield return adj2;
			}
			bool isUp = node.IsUp;
			TriCoord adj0L = adj0.GetAtEdge((!isUp) ? 2 : 0);
			if (IsPassable(adj0L, triSize))
			{
				yield return adj0L;
			}
			TriCoord adj0R = adj0.GetAtEdge(isUp ? 1 : 0);
			if (IsPassable(adj0R, triSize))
			{
				yield return adj0R;
			}
			TriCoord adj1L = adj1.GetAtEdge(isUp ? 1 : 0);
			if (IsPassable(adj1L, triSize))
			{
				yield return adj1L;
			}
			TriCoord adj1R = adj1.GetAtEdge((!isUp) ? 1 : 2);
			if (IsPassable(adj1R, triSize))
			{
				yield return adj1R;
			}
			TriCoord adj2L = adj2.GetAtEdge((!isUp) ? 1 : 2);
			if (IsPassable(adj2L, triSize))
			{
				yield return adj2L;
			}
			TriCoord adj2R = adj2.GetAtEdge((!isUp) ? 2 : 0);
			if (IsPassable(adj2R, triSize))
			{
				yield return adj2R;
			}
			TriCoord opp0 = node.GetAtCorner(0);
			if (IsPassable(opp0, triSize))
			{
				yield return opp0;
			}
			TriCoord opp1 = node.GetAtCorner(1);
			if (IsPassable(opp1, triSize))
			{
				yield return opp1;
			}
			TriCoord opp2 = node.GetAtCorner(2);
			if (IsPassable(opp2, triSize))
			{
				yield return opp2;
			}
		}

		/// <summary>
		/// Returns the distance between the specified adjacent nodes.
		/// </summary>
		float INodeProvider<TriCoord>.GetDistanceBetween(TriCoord node1, TriCoord node2)
		{
			float baseDist = node1.Center.DistanceTo(node2.Center);
			NebulaTypeRules node2Type = _nebulas.GetTypeAt(node2, _onlyIfExplored);
			if (node2Type != null && !_treatAsPassable.Contains(node2Type))
			{
				if (node2Type.PathfindTravelCost > 1f)
				{
					_avoidedNebulas = true;
				}
				return baseDist * node2Type.PathfindTravelCost;
			}
			return baseDist;
		}

		/// <summary>
		/// Returns the estimated the distance between the specified not-necessarily-adjacent nodes.
		/// </summary>
		float INodeProvider<TriCoord>.EstimateDistanceBetween(TriCoord node1, TriCoord node2)
		{
			return node1.Center.DistanceTo(node2.Center);
		}

		/// <summary>
		/// Outputs the iteration group and the iteration limit for that group.
		/// </summary>
		void INodeProvider<TriCoord>.GetGroupAndIterationLimit(TriCoord fromNode, IReadOnlyDictionary<TriCoord, int> nodeGroups, TriCoord toNode, out int toGroup, out int groupIterationLimit)
		{
			groupIterationLimit = _nebulas.Rules.MaxPathfindIterations;
			ID<NebulaTypeRules> fromType = _nebulas[fromNode];
			ID<NebulaTypeRules> toType = _nebulas[toNode];
			if (!(fromType != toType) && nodeGroups.TryGetValue(fromNode, out toGroup))
			{
				return;
			}
			toGroup = nodeGroups.Count;
			if (toGroup <= 0)
			{
				return;
			}
			foreach (TriCoord adjNode in ((INodeProvider<TriCoord>)this).GetAdjacentNodes(toNode))
			{
				ID<NebulaTypeRules> adjType = _nebulas[adjNode];
				if (adjType == toType && nodeGroups.TryGetValue(adjNode, out var adjGroup))
				{
					toGroup = adjGroup;
					break;
				}
			}
		}

		/// <summary>
		/// Returns whether the specified triangle is passable during pathfinding.
		/// </summary>
		private bool IsPassable(TriCoord tri, float triSize)
		{
			Vector2 center = tri.Center * triSize;
			if (center.DistanceSquaredTo(in Vector2.Zero) < 100000f.Squared())
			{
				return !_nebulas.Sim.Doodads.ShouldAvoidLocation(center, _avoidDoodadTags);
			}
			return false;
		}
	}

	private readonly Dictionary<TriCoord, ID<NebulaTypeRules>> _grid = new Dictionary<TriCoord, ID<NebulaTypeRules>>();

	private readonly Dictionary<RegionKey, RenderRegion> _regions = new Dictionary<RegionKey, RenderRegion>();

	private readonly Dictionary<NebulaTypeRules, List<RenderRegion>> _toRenderLow = new Dictionary<NebulaTypeRules, List<RenderRegion>>();

	private readonly Dictionary<NebulaTypeRules, List<RenderRegion>> _toRenderMiddle = new Dictionary<NebulaTypeRules, List<RenderRegion>>();

	private readonly Dictionary<NebulaTypeRules, List<RenderRegion>> _toRenderHigh = new Dictionary<NebulaTypeRules, List<RenderRegion>>();

	private readonly Dictionary<ID<NebulaTypeRules>, List<Ship>> _shipsByNebulaType = new Dictionary<ID<NebulaTypeRules>, List<Ship>>();

	private readonly Dictionary<ID<NebulaTypeRules>, List<SpaceCrew>> _crewByNebulaType = new Dictionary<ID<NebulaTypeRules>, List<SpaceCrew>>();

	private readonly Dictionary<SpaceCrew, List<ID<NebulaTypeRules>>> _crewNebulaTypes = new Dictionary<SpaceCrew, List<ID<NebulaTypeRules>>>();

	private readonly Dictionary<TriCoord, int> _contiguityIndexes = new Dictionary<TriCoord, int>();

	private readonly Dictionary<(ID<NebulaTypeRules>, int), object?> _activeEffectStates = new Dictionary<(ID<NebulaTypeRules>, int), object>();

	private readonly Dictionary<ID<NebulaTypeRules>, MultiMediaEffectNode> _ambientMediaEffects = new Dictionary<ID<NebulaTypeRules>, MultiMediaEffectNode>();

	private bool _refreshEverything;

	private readonly ThreadLocal<PathfinderState> _pathfinderStates;

	private ToolTipSource _toolTip1;

	private ToolTipSource _toolTip2;

	private IntVector2 _toolTipMouseLoc;

	/// <summary>
	/// Gets the rules that apply to all nebula types.
	/// </summary>
	public NebulaRules Rules => GameApp.Rules.Nebulas;

	/// <summary>
	/// Gets the size of the nebula grid triangles, including any mode-specific size factor.
	/// </summary>
	public float TriangleSize => Rules.DefaultTriangleSize * Sim.Mode.GetNebulaSizeFactor();

	/// <summary>
	/// Gets or sets the type of nebula within the specified tri cell.
	/// A value of 'default' means there is no nebula.
	/// </summary>
	public ID<NebulaTypeRules> this[TriCoord tri]
	{
		get
		{
			_grid.TryGetValue(tri, out ID<NebulaTypeRules> type);
			return type;
		}
		set
		{
			ID<NebulaTypeRules> cur = this[tri];
			if (cur != value)
			{
				if (cur != default(ID<NebulaTypeRules>))
				{
					RemoveNebula(tri, cur);
				}
				if (value != default(ID<NebulaTypeRules>))
				{
					AddNebula(tri, value);
				}
				RefreshObjectsInTri(tri);
			}
		}
	}

	/// <summary>
	/// Gets or sets the current number of stasis pathfind operations made this tick so far.
	/// </summary>
	public int StasisPathfindsThisTick { get; set; }

	/// <summary>
	/// Creates the SimNebulaManager for the specified simulation.
	/// </summary>
	public SimNebulasManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = 8;
		_pathfinderStates = new ThreadLocal<PathfinderState>(() => new PathfinderState(this));
		sim.Components.Add(this);
		sim.Components.Add(new CustomDrawProxy(-1067, OnDrawLow));
		sim.Components.Add(new CustomDrawProxy(5035, OnDrawMiddle));
		sim.Components.Add(new CustomDrawProxy(5040, OnDrawHigh));
		sim.Ships.Added += OnShipAdded;
		sim.Ships.Removed += OnShipRemoved;
		sim.Crew.AddedSpaceCrew += OnSpaceCrewAdded;
		sim.Crew.RemovedSpaceCrew += OnSpaceCrewRemoved;
		_toolTip1 = new ToolTipSource(sim);
		_toolTip2 = new ToolTipSource(sim);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this SimNebulasManager.
	/// </summary>
	public void Dispose()
	{
		_pathfinderStates.Dispose();
	}

	/// <summary>
	/// Generates the integrity hash for all of the resource nuggets in the game.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_grid.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Removes all nebulas from the game.
	/// </summary>
	public void Clear()
	{
		List<TriCoord> toRemove = new List<TriCoord>(_grid.Keys);
		foreach (TriCoord tri in toRemove)
		{
			this[tri] = default;
		}
	}

	/// <summary>
	/// Returns the ID of the nebula at the specified triangle, or default if there is no nebula there.
	/// </summary>
	public ID<NebulaTypeRules> GetAt(TriCoord tri, bool onlyIfExplored = false)
	{
		ID<NebulaTypeRules> id = this[tri];
		if (onlyIfExplored && id != default(ID<NebulaTypeRules>) && !IsExplored(tri))
		{
			id = default;
		}
		return id;
	}

	/// <summary>
	/// Returns the rules for the nebula at the specified triangle, or null if there is no nebula there.
	/// </summary>
	public NebulaTypeRules? GetTypeAt(TriCoord tri, bool onlyIfExplored = false)
	{
		ID<NebulaTypeRules> id = GetAt(tri, onlyIfExplored);
		if (id != default(ID<NebulaTypeRules>))
		{
			return GameApp.Rules.GetNebulaTypeRules(id);
		}
		return null;
	}

	/// <summary>
	/// Returns the contiguity index for the nebula at the specified triangle, or null if there is no nebula there.
	/// This index can be used to determine whether nebulas are contiguous or not.
	/// </summary>
	public int? GetContiguityIndex(TriCoord tri)
	{
		if (!_grid.TryGetValue(tri, out ID<NebulaTypeRules> sourceType))
		{
			return null;
		}
		lock (_contiguityIndexes)
		{
			if (_contiguityIndexes.TryGetValue(tri, out var index))
			{
				return index;
			}
			int newIndex = _contiguityIndexes.Count;
			using TempStack<TriCoord> stack = TempStack<TriCoord>.Alloc();
			stack.Push(tri);
			while (stack.Count > 0)
			{
				tri = stack.Pop();
				if (_grid.TryGetValue(tri, out ID<NebulaTypeRules> triType) && triType == sourceType && _contiguityIndexes.TryAdd(tri, newIndex))
				{
					stack.Push(tri.GetAtEdge(0));
					stack.Push(tri.GetAtEdge(1));
					stack.Push(tri.GetAtEdge(2));
				}
			}
			return newIndex;
		}
	}

	/// <summary>
	/// Returns the coordinates of the triangle under the specified world-relative point.
	/// </summary>
	public TriCoord GetCoordUnderWorldPoint(Vector2 worldPoint)
	{
		return TriCoord.FromPoint(worldPoint / TriangleSize);
	}

	/// <summary>
	/// Returns a value between 0.0 and 1.0 indicating how deep the specified point is inside the specified type of nebula.
	/// </summary>
	public float GetInsideStrength(Vector2 worldPoint, ID<NebulaTypeRules> nebulaType, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		TriCoord nearestTri;
		return GetInsideStrength(worldPoint, nebulaType, out nearestTri, featherType, buffer, onlyIfExplored);
	}

	/// <summary>
	/// Returns a value between 0.0 and 1.0 indicating how deep the specified point is inside the specified type of nebula.
	/// </summary>
	public float GetInsideStrength(Vector2 worldPoint, ID<NebulaTypeRules> nebulaType, out TriCoord nearestTri, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		if (nebulaType == default(ID<NebulaTypeRules>))
		{
			throw new ArgumentException("Nebula type cannot be default.", "nebulaType");
		}
		float triSize = TriangleSize;
		TriCoord coord = GetCoordUnderWorldPoint(worldPoint);
		if (onlyIfExplored && !IsExplored(coord))
		{
			nearestTri = default;
			return 0f;
		}
		Vector2 center = coord.Center * triSize;
		GetNearestCorner(coord, worldPoint, triSize, out var corner, out var leftCorner, out var rightCorner, out var opposite, out var left, out var right, out var leftsRight, out var rightsLeft);
		return GetInsideStrengthImpl(worldPoint, nebulaType, featherType, buffer, coord, center, corner, leftCorner, rightCorner, opposite, left, right, leftsRight, rightsLeft, out nearestTri);
	}

	/// <summary>
	/// Returns a value between 0.0 and 1.0 indicating how deep the specified point is inside the specified type of nebula.
	/// </summary>
	public float GetInsideStrength(Vector2 worldPoint, NebulaTypeRules nebulaType, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		TriCoord nearestTri;
		return GetInsideStrength(worldPoint, nebulaType, out nearestTri, featherType, buffer, onlyIfExplored);
	}

	/// <summary>
	/// Returns a value between 0.0 and 1.0 indicating how deep the specified point is inside the specified type of nebula.
	/// </summary>
	public float GetInsideStrength(Vector2 worldPoint, NebulaTypeRules nebulaType, out TriCoord nearestTri, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		return GetInsideStrength(worldPoint, nebulaType.ID, out nearestTri, featherType, buffer, onlyIfExplored);
	}

	/// <summary>
	/// Outputs the types of nebula that contain the specified world-relative point, each with a "strength" value between 0.0 and 1.0 indicating how deep inside the nebula the point is.
	/// </summary>
	public void GetInsideTypes(Vector2 worldPoint, ICollection<NebulaStrengthInfo> strengths, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		if (strengths == null)
		{
			throw new ArgumentNullException("strengths");
		}
		float triSize = TriangleSize;
		TriCoord coord = GetCoordUnderWorldPoint(worldPoint);
		if (onlyIfExplored && !IsExplored(coord))
		{
			return;
		}
		Vector2 center = coord.Center * triSize;
		GetNearestCorner(coord, worldPoint, triSize, out var corner, out var leftCorner, out var rightCorner, out var opposite, out var left, out var right, out var leftsRight, out var rightsLeft);
		TempHashSet<ID<NebulaTypeRules>> possibleTypes = TempHashSet<ID<NebulaTypeRules>>.Alloc();
		try
		{
			_Add(coord);
			_Add(opposite);
			_Add(left);
			_Add(right);
			_Add(leftsRight);
			_Add(rightsLeft);
		}
		finally
		{
			if (possibleTypes != null)
			{
				((IDisposable)possibleTypes).Dispose();
			}
		}
		void _Add(TriCoord tc)
		{
			ID<NebulaTypeRules> type = this[tc];
			if (type != default(ID<NebulaTypeRules>) && possibleTypes.Add(type))
			{
				float str = GetInsideStrengthImpl(worldPoint, type, featherType, buffer, coord, center, corner, leftCorner, rightCorner, opposite, left, right, leftsRight, rightsLeft, out var nearestFilledTri);
				if (str > 0f)
				{
					strengths.Add(new NebulaStrengthInfo(type, str, nearestFilledTri));
				}
			}
		}
	}

	/// <summary>
	/// Outputs the types of nebula that contain the specified world-relative points, each with a "strength" value between 0.0 and 1.0 indicating how deep inside the nebula the point is.
	/// </summary>
	public void GetInsideTypes(IReadOnlyList<Vector2> worldPoints, ICollection<NebulaStrengthInfo> strengths, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		if (worldPoints == null)
		{
			throw new ArgumentNullException("worldPoints");
		}
		if (strengths == null)
		{
			throw new ArgumentNullException("strengths");
		}
		float triSize = TriangleSize;
		TempHashSet<ID<NebulaTypeRules>> possibleTypes = TempHashSet<ID<NebulaTypeRules>>.Alloc();
		try
		{
			TempList<NebulaStrengthInfo> lowestStrengths = TempList<NebulaStrengthInfo>.Alloc();
			try
			{
				for (int i = 0; i < worldPoints.Count; i++)
				{
					Vector2 worldPoint = worldPoints[i];
					TriCoord coord = GetCoordUnderWorldPoint(worldPoint);
					if (onlyIfExplored && !IsExplored(coord))
					{
						return;
					}
					Vector2 center = coord.Center * triSize;
					GetNearestCorner(coord, worldPoint, triSize, out var corner, out var leftCorner, out var rightCorner, out var opposite, out var left, out var right, out var leftsRight, out var rightsLeft);
					_Add(coord);
					_Add(opposite);
					_Add(left);
					_Add(right);
					_Add(leftsRight);
					_Add(rightsLeft);
					possibleTypes.Clear();
					void _Add(TriCoord tc)
					{
						ID<NebulaTypeRules> type = this[tc];
						if (type != default(ID<NebulaTypeRules>) && possibleTypes.Add(type))
						{
							float str = GetInsideStrengthImpl(worldPoint, type, featherType, buffer, coord, center, corner, leftCorner, rightCorner, opposite, left, right, leftsRight, rightsLeft, out var nearestFilledTri);
							for (int k = 0; k <= lowestStrengths.Count; k++)
							{
								if (k >= lowestStrengths.Count)
								{
									lowestStrengths.Add(new NebulaStrengthInfo(type, str, nearestFilledTri));
									break;
								}
								if (lowestStrengths[k].Type == type)
								{
									if (lowestStrengths[k].Strength > str)
									{
										lowestStrengths[k] = new NebulaStrengthInfo(type, str, nearestFilledTri);
									}
									break;
								}
							}
						}
					}
				}
				for (int j = 0; j < lowestStrengths.Count; j++)
				{
					if (lowestStrengths[j].Strength > 0f)
					{
						strengths.Add(lowestStrengths[j]);
					}
				}
			}
			finally
			{
				if (lowestStrengths != null)
				{
					((IDisposable)lowestStrengths).Dispose();
				}
			}
		}
		finally
		{
			if (possibleTypes != null)
			{
				((IDisposable)possibleTypes).Dispose();
			}
		}
	}

	/// <summary>
	/// Returns the highest-strength nebula that contains the specified world-relative point, or default if it is not contained within any nebulas.
	/// </summary>
	public NebulaStrengthInfo? GetDominantInsideType(Vector2 worldPoint, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		ID<NebulaTypeRules> bestType = default;
		float bestStrength = 0f;
		TriCoord nearestTri = default;
		using TempList<NebulaStrengthInfo> strengthsByID = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(worldPoint, strengthsByID, featherType, buffer, onlyIfExplored);
		for (int i = 0; i < strengthsByID.Count; i++)
		{
			NebulaStrengthInfo nsi = strengthsByID[i];
			if (nsi.Strength > bestStrength)
			{
				bestType = nsi.Type;
				bestStrength = nsi.Strength;
				nearestTri = nsi.NearestTri;
			}
		}
		return (bestType != default(ID<NebulaTypeRules>)) ? new NebulaStrengthInfo?(new NebulaStrengthInfo(bestType, bestStrength, nearestTri)) : ((NebulaStrengthInfo?)null);
	}

	/// <summary>
	/// Returns whether the specified world-relative point is inside any nebulas, optionally using the specified condition.
	/// </summary>
	public bool IsInside(Vector2 worldPoint, Predicate<NebulaStrengthInfo>? condition = null, NebulaFeatherType featherType = NebulaFeatherType.LogicalFeather, float buffer = 0f, bool onlyIfExplored = false)
	{
		using TempList<NebulaStrengthInfo> strengths = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(worldPoint, strengths, featherType, buffer, onlyIfExplored);
		if (strengths.Count == 0)
		{
			return false;
		}
		if (condition != null)
		{
			for (int i = 0; i < strengths.Count; i++)
			{
				if (condition(strengths[i]))
				{
					return true;
				}
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns a list of all the ships that are currently in the specified type of nebula.
	/// </summary>
	public IReadOnlyList<Ship> GetShipsInNebula(ID<NebulaTypeRules> nebulaType)
	{
		if (!_shipsByNebulaType.TryGetValue(nebulaType, out List<Ship> list))
		{
			_shipsByNebulaType.Add(nebulaType, list = new List<Ship>());
		}
		return list;
	}

	/// <summary>
	/// Determines the types of nebula (if any) that the specified ship is inside.
	/// </summary>
	public void RefreshShipNebulas(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		using (TempList<NebulaTypeRules> remainingTypes = TempList<NebulaTypeRules>.Alloc(Rules.NebulaTypes))
		{
			using TempList<NebulaStrengthInfo> insideTypes = TempList<NebulaStrengthInfo>.Alloc();
			GetInsideTypes(ship, insideTypes);
			for (int i = 0; i < insideTypes.Count; i++)
			{
				NebulaStrengthInfo nsi = insideTypes[i];
				_SetNebulaStrength(nsi.TypeRules, nsi.Strength, GetContiguityIndex(nsi.NearestTri));
				remainingTypes.Remove(nsi.TypeRules);
			}
			for (int j = 0; j < remainingTypes.Count; j++)
			{
				_SetNebulaStrength(remainingTypes[j], 0f, null);
			}
		}
		void _SetNebulaStrength(NebulaTypeRules type, float strength, int? contiguityIndex)
		{
			((IShipNebulasTrackerMembers)ship.Nebulas).SetNebulaStrength(type, strength, out float prevStrength, contiguityIndex);
			if (strength > 0f && prevStrength <= 0f)
			{
				if (!_shipsByNebulaType.TryGetValue(type.ID, out List<Ship> list))
				{
					_shipsByNebulaType.Add(type.ID, list = new List<Ship>());
				}
				list.Add(ship);
			}
			else if (strength <= 0f && prevStrength > 0f)
			{
				bool removed = _shipsByNebulaType[type.ID].Remove(ship);
			}
		}
	}

	/// <summary>
	/// Returns a list of all the crew that are currently in the specified type of nebula.
	/// </summary>
	public IReadOnlyList<SpaceCrew> GetCrewInNebula(ID<NebulaTypeRules> nebulaType)
	{
		if (!_crewByNebulaType.TryGetValue(nebulaType, out List<SpaceCrew> list))
		{
			_crewByNebulaType.Add(nebulaType, list = new List<SpaceCrew>());
		}
		return list;
	}

	/// <summary>
	/// Determines the types of nebula (if any) that the specified crew is inside.
	/// </summary>
	public void RefreshCrewNebulaType(SpaceCrew crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		using TempList<NebulaTypeRules> remainingTypes = TempList<NebulaTypeRules>.Alloc(Rules.NebulaTypes);
		int? hiddenIndex = null;
		using TempList<NebulaStrengthInfo> insideTypes = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(crew.DetWorldLocation, insideTypes);
		for (int i = 0; i < insideTypes.Count; i++)
		{
			NebulaStrengthInfo nsi = insideTypes[i];
			remainingTypes.Remove(nsi.TypeRules);
			if (!_crewNebulaTypes.TryGetValue(crew, out List<ID<NebulaTypeRules>> crewTypes))
			{
				_crewNebulaTypes.Add(crew, crewTypes = new List<ID<NebulaTypeRules>>());
			}
			if (!crewTypes.Contains(nsi.Type))
			{
				crewTypes.Add(nsi.Type);
				if (!_crewByNebulaType.TryGetValue(nsi.Type, out List<SpaceCrew> typeCrews))
				{
					_crewByNebulaType.Add(nsi.Type, typeCrews = new List<SpaceCrew>());
				}
				typeCrews.Add(crew);
			}
			float? hidesToOutsideObserversThreshold = nsi.TypeRules.HidesToOutsideObserversThreshold;
			if (hidesToOutsideObserversThreshold.HasValue)
			{
				float threshold = hidesToOutsideObserversThreshold.GetValueOrDefault();
				if (nsi.Strength >= threshold)
				{
					hiddenIndex = GetContiguityIndex(nsi.NearestTri);
				}
			}
		}
		if (_crewNebulaTypes.TryGetValue(crew, out List<ID<NebulaTypeRules>> oldCrewTypes))
		{
			for (int j = 0; j < remainingTypes.Count; j++)
			{
				NebulaTypeRules type = remainingTypes[j];
				if (oldCrewTypes.Remove(type.ID))
				{
					bool removed = _crewByNebulaType[type.ID].Remove(crew);
				}
			}
		}
		((ISpaceCrewMembers)crew).IsHiddenToSight = hiddenIndex;
	}

	/// <summary>
	/// Determines whether the specified nugget is hidden inside of a nebula.
	/// </summary>
	public void RefreshNuggetHiddenInNebula(Nugget nugget)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		int? hiddenIndex = null;
		using TempList<NebulaStrengthInfo> insideTypes = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(nugget.DetWorldLocation, insideTypes);
		for (int i = 0; i < insideTypes.Count; i++)
		{
			NebulaStrengthInfo nsi = insideTypes[i];
			float? hidesToOutsideObserversThreshold = nsi.TypeRules.HidesToOutsideObserversThreshold;
			if (hidesToOutsideObserversThreshold.HasValue)
			{
				float threshold = hidesToOutsideObserversThreshold.GetValueOrDefault();
				if (nsi.Strength >= threshold)
				{
					hiddenIndex = GetContiguityIndex(nsi.NearestTri);
					break;
				}
			}
		}
		((INuggetMembers)nugget).IsHiddenToSight = hiddenIndex;
	}

	/// <summary>
	/// Writes the current state of the game's nebulas to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Grid", _grid);
	}

	/// <summary>
	/// Reads the current state of the game's nebulas from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Dictionary<TriCoord, ID<NebulaTypeRules>> grid = reader.ReadFromPath<Dictionary<TriCoord, ID<NebulaTypeRules>>>("Grid");
		foreach (var (tri, type) in grid)
		{
			AddNebula(tri, type);
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the triangle coordinates that intersect the specified line segment.
	/// </summary>
	public void Raytrace(Vector2 start, Vector2 end, ICollection<TriCoord> coords)
	{
		Raytrace(new Segment(in start, in end), coords);
	}

	/// <summary>
	/// Fills the specified collection with all of the triangle coordinates that intersect the specified line segment.
	/// </summary>
	public void Raytrace(Segment s, ICollection<TriCoord> coords)
	{
		if (coords == null)
		{
			throw new ArgumentNullException("coords");
		}
		float triSize = TriangleSize;
		Vector2 start = s.Point1 / triSize;
		Vector2 end = s.Point2 / triSize;
		TriCoord coord = TriCoord.FromPoint(start);
		TriCoord endCoord = TriCoord.FromPoint(end);
		coord.GetCorners(out var c0, out var c1, out var c2);
		int cameFrom = -1;
		float minT = 0f;
		while (true)
		{
			coords.Add(coord);
			if (coord == endCoord)
			{
				break;
			}
			int bestTri = -1;
			float bestT = float.NegativeInfinity;
			_Intersect(c0, c1, 0);
			_Intersect(c1, c2, 1);
			_Intersect(c2, c0, 2);
			minT = bestT;
			if (bestTri == 0)
			{
				coord = coord.GetAtEdge(0);
				if (coord.IsUp)
				{
					c2 = c0;
					c0 = coord.GetCorner(0);
					cameFrom = 1;
				}
				else
				{
					c2 = c1;
					c1 = coord.GetCorner(1);
					cameFrom = 2;
				}
				continue;
			}
			if (bestTri == 1)
			{
				coord = coord.GetAtEdge(1);
				if (coord.IsUp)
				{
					c0 = c1;
					c1 = coord.GetCorner(1);
					cameFrom = 2;
				}
				else
				{
					c0 = c2;
					c2 = coord.GetCorner(2);
					cameFrom = 0;
				}
				continue;
			}
			if (bestTri == 2)
			{
				coord = coord.GetAtEdge(2);
				if (coord.IsUp)
				{
					c1 = c2;
					c2 = coord.GetCorner(2);
					cameFrom = 0;
				}
				else
				{
					c1 = c0;
					c0 = coord.GetCorner(0);
					cameFrom = 1;
				}
				continue;
			}
			break;
			float pathT;
			float edgeT;
			void _Intersect(Vector2 p0, Vector2 p1, int tri)
			{
				if (tri != cameFrom && GeometryHelpers.TryGetLineIntersectionT(in start, in end, in p0, in p1, out pathT, out edgeT) && edgeT >= 0f && edgeT <= 1f && pathT >= minT && pathT <= 1f && pathT > bestT)
				{
					bestTri = tri;
					bestT = pathT;
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified set by flood-filling out from the specified starting triangle to find all the contiguous nebulas of the specified type.
	/// </summary>
	public void FloodFill(TriCoord startTri, ID<NebulaTypeRules> nebulaType, Circle bounds, HashSet<TriCoord> coords)
	{
		float triSize = TriangleSize;
		TempQueue<TriCoord> queue = TempQueue<TriCoord>.Alloc();
		try
		{
			_TryEnqueue(startTri);
			TriCoord curTri;
			while (queue.TryDequeue(out curTri))
			{
				_TryEnqueue(curTri.GetAtEdge(0));
				_TryEnqueue(curTri.GetAtEdge(1));
				_TryEnqueue(curTri.GetAtEdge(2));
			}
		}
		finally
		{
			if (queue != null)
			{
				((IDisposable)queue).Dispose();
			}
		}
		void _TryEnqueue(TriCoord tri)
		{
			if (this[tri] == nebulaType)
			{
				Vector2 center = tri.Center * triSize;
				if (bounds.Contains(in center) && coords.Add(tri))
				{
					queue.Enqueue(tri);
				}
			}
		}
	}

	/// <summary>
	/// Returns the circle that should be avoided in order to not stray into the specified nebula.
	/// </summary>
	public Circle GetAvoidanceCircle(TriCoord tri, ID<NebulaTypeRules> triType, Vector2 curLoc, Vector2 destLoc)
	{
		float triSize = TriangleSize;
		Vector2 v = tri.Center;
		Vector2 center = v * triSize;
		Vector2 locForCorner = ((curLoc.DistanceSquaredTo(in center) < (0.57735026f * triSize).Squared()) ? curLoc : new Segment(in curLoc, in destLoc).FindClosestPoint(in center));
		GetNearestCorner(tri, locForCorner, triSize, out v, out var leftCorner, out var rightCorner, out var _, out var left, out var right, out var leftsRight, out var rightsLeft);
		bool hasLeft = this[left] == triType;
		bool hasRight = this[right] == triType;
		bool leftHasRight = this[leftsRight] == triType;
		bool rightHasLeft = this[rightsLeft] == triType;
		switch (GetConvexCornerType(hasLeft, hasRight, leftHasRight, rightHasLeft))
		{
		case 1:
			return new Circle(in leftCorner, 0.8660254f * triSize);
		case 2:
			return new Circle(in rightCorner, 0.8660254f * triSize);
		case 0:
		case 3:
			return new Circle(in center, 0.28867513f * triSize);
		default:
			throw new Exception("Unexpected corner type.");
		}
	}

	/// <summary>
	/// Fills the specified set with all of the triangle coordinates that are more-or-less inside the specified circle.
	/// </summary>
	public void GetApproxInside(Circle circle, HashSet<TriCoord> coords)
	{
		float triSize = TriangleSize;
		circle.Center /= triSize;
		circle.Radius /= triSize;
		using TempQueue<TriCoord> queue = TempQueue<TriCoord>.Alloc();
		queue.Enqueue(TriCoord.FromPoint(circle.Center));
		TriCoord tri;
		while (queue.TryDequeue(out tri))
		{
			if (circle.Contains(tri.Center) && coords.Add(tri))
			{
				queue.Enqueue(tri.GetAtEdge(0));
				queue.Enqueue(tri.GetAtEdge(1));
				queue.Enqueue(tri.GetAtEdge(2));
			}
		}
	}

	/// <summary>
	/// Fills the specified set with all of the nebula types that are more-or-less inside the specified circle.
	/// </summary>
	public void GetApproxInside(Circle circle, HashSet<ID<NebulaTypeRules>> types)
	{
		using TempHashSet<TriCoord> coords = TempHashSet<TriCoord>.Alloc();
		GetApproxInside(circle, coords);
		foreach (TriCoord coord in coords)
		{
			types.Add(this[coord]);
		}
	}

	/// <summary>
	/// Finds the shortest path between the specified start and end coordinates.
	/// </summary>
	public float FindShortestPath(Vector2 start, Vector2 end, ICollection<TriCoord>? path, out bool avoidedNebulas, bool onlyIfExplored = false, IReadOnlyCollection<NebulaTypeRules>? treatAsPassable = null, HashSet<ID<SimObjectSpawner>>? avoidDoodadTags = null)
	{
		return _pathfinderStates.Value.FindShortestPath(start, end, path, out avoidedNebulas, onlyIfExplored, treatAsPassable, avoidDoodadTags);
	}

	/// <summary>
	/// Returns whether the specified coordinate has been explored by the player.
	/// </summary>
	public bool IsExplored(TriCoord coord)
	{
		if (Sim.Mode is CareerSimModeManager simMode)
		{
			float triSize = TriangleSize;
			Circle c = new Circle(coord.Center * triSize, 0.57735026f * triSize);
			return simMode.Exploration.IsExplored(c);
		}
		return true;
	}

	/// <summary>
	/// Draws the nebulas onto the minimap.
	/// </summary>
	public void DrawOnMinimap(Color colorScale, RotRect viewRect)
	{
		using TempDictionary<NebulaTypeRules, TempList<RenderRegion>> toDraw = TempDictionary<NebulaTypeRules, TempList<RenderRegion>>.Alloc();
		foreach (var (key, region) in _regions)
		{
			NebulaTypeRules type = GameApp.Rules.GetNebulaTypeRules(key.Type);
			if (type.MaterialMinimap != null && viewRect.IntersectsWith(region.Bounds) && region.OnBeforeMinimapDraw())
			{
				if (!toDraw.TryGetValue(type, out var list))
				{
					toDraw.Add(type, list = TempList<RenderRegion>.Alloc());
				}
				list.Add(region);
			}
		}
		foreach (var (type2, list2) in toDraw)
		{
			DrawLayer(list2, type2.MaterialMinimap, null, null, null, null, colorScale, type2.LodBias, type2.DefaultVisualFeatherOverZoom, type2.DefaultVisualFeatherOverZoomExponent);
			list2.Dispose();
		}
	}

	/// <summary>
	/// Handles user input. By overriding this method, this component will be automatically inserted into the
	/// SceneRoot's Inputables collection.
	/// </summary>
	protected override void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		if (Game != null && !Game.Gui.Reacted && Sim.Camera.WorldUniformScale >= Rules.MinToolTipZoom && GetDominantInsideType(worldMouseLoc, NebulaFeatherType.LogicalFeather, 0f, onlyIfExplored: true)?.TypeRules.ToolTipKey != null)
		{
			if ((IntVector2)App.Mouse.Location != _toolTipMouseLoc)
			{
				ToolTipSource toolTip = _toolTip2;
				ToolTipSource toolTip2 = _toolTip1;
				_toolTip1 = toolTip;
				_toolTip2 = toolTip2;
				_toolTipMouseLoc = App.Mouse.Location;
			}
			Game.Gui.SetGameObjectForToolTip(_toolTip1);
		}
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		Vector2 viewCenter = Sim.WorldViewRect.Center;
		NebulaTypeRules[] nebulaTypes = Rules.NebulaTypes;
		foreach (NebulaTypeRules rules in nebulaTypes)
		{
			if (rules.AmbientMediaEffects == null)
			{
				continue;
			}
			float strength = GetInsideStrength(viewCenter, rules.ID, NebulaFeatherType.LogicalFeather, 0f, onlyIfExplored: true);
			MultiMediaEffectNode effects2;
			if (strength > 0f)
			{
				if (_ambientMediaEffects.TryGetValue(rules.ID, out MultiMediaEffectNode effects))
				{
					effects.Location = viewCenter;
					effects.Parameters.Intensity = strength;
					continue;
				}
				effects = MultiMediaEffectNode.Alloc(rules.AmbientMediaEffects, Sim, viewCenter);
				effects.Parameters.Intensity = strength;
				effects.PlayContinuous();
				_ambientMediaEffects.Add(rules.ID, effects);
			}
			else if (_ambientMediaEffects.Remove(rules.ID, out effects2))
			{
				effects2.EndContinuous();
			}
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (_refreshEverything)
		{
			foreach (Ship ship in Sim.Ships)
			{
				RefreshShipNebulas(ship);
			}
			foreach (SpaceCrew sc in Sim.Crew.InSpace)
			{
				RefreshCrewNebulaType(sc);
			}
			foreach (Nugget n in Sim.Nuggets)
			{
				RefreshNuggetHiddenInNebula(n);
			}
			_refreshEverything = false;
		}
		NebulaTypeRules[] nebulaTypes = Rules.NebulaTypes;
		foreach (NebulaTypeRules nebType in nebulaTypes)
		{
			if (nebType.ActiveEffects != null)
			{
				for (int j = 0; j < nebType.ActiveEffects.Length; j++)
				{
					NebulaActiveEffectRules effectRules = nebType.ActiveEffects[j];
					(ID<NebulaTypeRules>, int) stateKey = (nebType.ID, j);
					_activeEffectStates.TryGetValue(stateKey, out object state);
					effectRules.DoEffects(Sim, this, nebType, ref state);
					_activeEffectStates[stateKey] = state;
				}
			}
		}
	}

	/// <summary>
	/// Outputs the types of nebula that contain the specified ship, each with a "strength" value between 0.0 and 1.0 indicating how deep inside the nebula the point is.
	/// </summary>
	private void GetInsideTypes(Ship ship, ICollection<NebulaStrengthInfo> strengths)
	{
		IReadOnlyList<IntVector2> localPoints = ship.Parts.GetLocalConvexHullPoints();
		TempList<Vector2> worldPoints = TempList<Vector2>.Alloc();
		for (int i = 0; i < localPoints.Count; i++)
		{
			worldPoints.Add(ship.DetTransformPointToWorld(localPoints[i]));
		}
		GetInsideTypes(worldPoints, strengths);
	}

	/// <summary>
	/// Adds a nebula of the specified type to the specified tri.
	/// Assumes that the tri is empty.
	/// </summary>
	private void AddNebula(TriCoord tri, ID<NebulaTypeRules> type)
	{
		_grid[tri] = type;
		RefreshSurroundingRegions(tri, type);
		lock (_contiguityIndexes)
		{
			_contiguityIndexes.Clear();
		}
		_refreshEverything = true;
	}

	/// <summary>
	/// Removes a nebula of the specified type from the specified tri.
	/// Assumes that the existing tri is of the specified type.
	/// </summary>
	private void RemoveNebula(TriCoord tri, ID<NebulaTypeRules> type)
	{
		bool removed = _grid.Remove(tri);
		RefreshSurroundingRegions(tri, type);
		lock (_contiguityIndexes)
		{
			_contiguityIndexes.Clear();
		}
		_refreshEverything = true;
	}

	/// <summary>
	/// Refreshes the objects contained within the specified tri.
	/// </summary>
	private void RefreshObjectsInTri(TriCoord tri)
	{
		if (Sim.Ships.Count == 0)
		{
			return;
		}
		tri.GetCorners(out var c0, out var c1, out var c2);
		float triSize = TriangleSize;
		c0 *= triSize;
		c1 *= triSize;
		c2 *= triSize;
		Rect r = Rect.BoundPoints(in c0, in c1, in c2);
		r.Inflate(triSize);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(r, ships, approximate: true);
		for (int i = 0; i < ships.Count; i++)
		{
			RefreshShipNebulas(ships[i]);
		}
		using TempList<SpaceCrew> crew = TempList<SpaceCrew>.Alloc();
		Sim.Crew.DetFindSpaceCrewIntersectingWith(r, crew);
		for (int j = 0; j < crew.Count; j++)
		{
			RefreshCrewNebulaType(crew[j]);
		}
	}

	/// <summary>
	/// Called when the specified ship is added to the simulation.
	/// </summary>
	private void OnShipAdded(object? sender, Ship ship)
	{
		using TempList<NebulaStrengthInfo> insideTypes = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(ship, insideTypes);
		for (int i = 0; i < insideTypes.Count; i++)
		{
			NebulaStrengthInfo nsi = insideTypes[i];
			((IShipNebulasTrackerMembers)ship.Nebulas).SetNebulaStrength(nsi.TypeRules, nsi.Strength, out float _, GetContiguityIndex(nsi.NearestTri));
			if (!_shipsByNebulaType.TryGetValue(nsi.Type, out List<Ship> list))
			{
				_shipsByNebulaType.Add(nsi.Type, list = new List<Ship>());
			}
			list.Add(ship);
		}
	}

	/// <summary>
	/// Called when the specified ship is removed from the simulation.
	/// </summary>
	private void OnShipRemoved(object? sender, Ship ship)
	{
		for (int i = 0; i < ship.Nebulas.Count; i++)
		{
			bool removed = _shipsByNebulaType[ship.Nebulas[i].Type.ID].Remove(ship);
		}
		((IShipNebulasTrackerMembers)ship.Nebulas).Clear();
	}

	/// <summary>
	/// Called when the specified SpaceCrew is added to the simulation.
	/// </summary>
	private void OnSpaceCrewAdded(object? sender, SpaceCrew crew)
	{
		List<ID<NebulaTypeRules>> crewTypesList = null;
		int? hiddenIndex = null;
		using TempList<NebulaStrengthInfo> insideTypes = TempList<NebulaStrengthInfo>.Alloc();
		GetInsideTypes(crew.DetWorldLocation, insideTypes);
		for (int i = 0; i < insideTypes.Count; i++)
		{
			NebulaStrengthInfo nsi = insideTypes[i];
			if (crewTypesList == null)
			{
				crewTypesList = new List<ID<NebulaTypeRules>>();
			}
			crewTypesList.Add(nsi.Type);
			if (!_crewByNebulaType.TryGetValue(nsi.Type, out List<SpaceCrew> list))
			{
				_crewByNebulaType.Add(nsi.Type, list = new List<SpaceCrew>());
			}
			list.Add(crew);
			float? hidesToOutsideObserversThreshold = nsi.TypeRules.HidesToOutsideObserversThreshold;
			if (hidesToOutsideObserversThreshold.HasValue)
			{
				float threshold = hidesToOutsideObserversThreshold.GetValueOrDefault();
				if (nsi.Strength >= threshold)
				{
					hiddenIndex = GetContiguityIndex(nsi.NearestTri);
				}
			}
		}
		if (crewTypesList != null)
		{
			_crewNebulaTypes.Add(crew, crewTypesList);
		}
		((ISpaceCrewMembers)crew).IsHiddenToSight = hiddenIndex;
	}

	/// <summary>
	/// Called when the specified SpaceCrew is removed from the simulation.
	/// </summary>
	private void OnSpaceCrewRemoved(object? sender, SpaceCrew crew)
	{
		((ISpaceCrewMembers)crew).IsHiddenToSight = null;
		if (_crewNebulaTypes.Remove(crew, out List<ID<NebulaTypeRules>> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				bool removed = _crewByNebulaType[list[i]].Remove(crew);
			}
		}
	}

	/// <summary>
	/// Draws the lower layer of nebulas.
	/// </summary>
	private void OnDrawLow(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		foreach (var (typeRules, list2) in _toRenderLow)
		{
			DrawLayer(list2, typeRules.MaterialLow, typeRules.NormalsMaterialLow, typeRules.DiffuseMaterialLow, typeRules.SimpleMaterialLow, camera, Color.White, typeRules.LodBias, typeRules.DefaultVisualFeatherOverZoom, typeRules.DefaultVisualFeatherOverZoomExponent);
			list2.Clear();
		}
	}

	/// <summary>
	/// Draws the middle layer of nebulas.
	/// </summary>
	private void OnDrawMiddle(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		foreach (var (typeRules, list2) in _toRenderMiddle)
		{
			DrawLayer(list2, typeRules.MaterialMiddle, typeRules.NormalsMaterialMiddle, typeRules.DiffuseMaterialMiddle, typeRules.SimpleMaterialMiddle, camera, Color.White, typeRules.LodBias, typeRules.DefaultVisualFeatherOverZoom, typeRules.DefaultVisualFeatherOverZoomExponent);
			list2.Clear();
		}
	}

	/// <summary>
	/// Draws the upper layer of nebulas.
	/// </summary>
	private void OnDrawHigh(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		foreach (var (typeRules, list2) in _toRenderHigh)
		{
			DrawLayer(list2, typeRules.MaterialHigh, typeRules.NormalsMaterialHigh, typeRules.DiffuseMaterialHigh, typeRules.SimpleMaterialHigh, camera, Color.White, typeRules.LodBias, typeRules.DefaultVisualFeatherOverZoom, typeRules.DefaultVisualFeatherOverZoomExponent);
			list2.Clear();
		}
	}

	/// <summary>
	/// Draws a nebula layer to the screen.
	/// </summary>
	private void DrawLayer(List<RenderRegion> list, IMaterial? material, IMaterial? normalsMaterial, IMaterial? diffuseMaterial, IMaterial? simpleMaterial, SceneCamera? camera, Color color, float lodBias, Range<float> zoomTRange, float zoomExponent)
	{
		float adjustedLodBias = lodBias * Sim.Mode.GetNebulaSizeFactor();
		float percentScale = ((camera != null) ? (camera.Node.WorldUniformScale * adjustedLodBias / Sim.Camera.ViewController.Rules.MaxScale) : 1f);
		App.Graphics.SetFloat(ShaderConstantIDs.PercentScale, percentScale);
		float oldCamScale = App.Graphics.GetFloat(ShaderConstantIDs.CamScale);
		float camScale = camera?.Node.WorldUniformScale ?? 1f;
		App.Graphics.SetFloat(ShaderConstantIDs.CamScale, camScale);
		Vector2 parallaxLoc = camera?.Node.WorldLocation ?? default(Vector2);
		App.Graphics.SetVector2(ShaderConstantIDs.ParallaxLoc, parallaxLoc);
		float maxZoom = Sim.Rules.Camera.MaxScale;
		float zoomT = Mathx.InverseLerp(Mathx.Pow(zoomTRange.Min / maxZoom, zoomExponent), Mathx.Pow(zoomTRange.Max / maxZoom, zoomExponent), Mathx.Pow(Sim.Camera.WorldUniformScale / maxZoom, zoomExponent));
		App.Graphics.SetFloat(ShaderConstantIDs.ZoomT, zoomT);
		if (Settings.FancyNebulas)
		{
			if (material != null)
			{
				App.Graphics.SetToMaterial(material);
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= color;
				_Draw();
			}
			if (Sim.Rendering.NormalsTarget != null && normalsMaterial != null)
			{
				RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
				IntRect? oldViewport = App.Graphics.Viewport;
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, null);
				App.Graphics.SetToMaterial(normalsMaterial);
				App.Graphics.RenderTarget = Sim.Rendering.NormalsTarget;
				App.Graphics.Viewport = null;
				_Draw();
				App.Graphics.RenderTarget = oldRenderTarget;
				App.Graphics.Viewport = oldViewport;
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, Sim.Rendering.NormalsTarget);
			}
			if (Sim.Rendering.DiffuseTarget != null && diffuseMaterial != null)
			{
				RenderTarget oldRenderTarget2 = App.Graphics.RenderTarget;
				IntRect? oldViewport2 = App.Graphics.Viewport;
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, null);
				App.Graphics.SetToMaterial(diffuseMaterial);
				GraphicsManager graphics2 = App.Graphics;
				graphics2.Color *= color;
				App.Graphics.RenderTarget = Sim.Rendering.DiffuseTarget;
				App.Graphics.Viewport = null;
				_Draw();
				App.Graphics.RenderTarget = oldRenderTarget2;
				App.Graphics.Viewport = oldViewport2;
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, Sim.Rendering.DiffuseTarget);
			}
		}
		else if (simpleMaterial != null)
		{
			App.Graphics.SetToMaterial(simpleMaterial);
			GraphicsManager graphics3 = App.Graphics;
			graphics3.Color *= color;
			_Draw();
		}
		if (camera == null)
		{
			App.Graphics.SetFloat(ShaderConstantIDs.CamScale, oldCamScale);
		}
		void _Draw()
		{
			for (int i = 0; i < list.Count; i++)
			{
				list[i].Render();
			}
		}
	}

	/// <summary>
	/// Outputs a list of graphics triangles to render for the specified triangle cell.
	/// </summary>
	private void GetDrawTriangles(TriCoord tri, NebulaTypeRules typeRules, List<Triangle> list, float sizeFactor)
	{
		ID<NebulaTypeRules> triType = typeRules.ID;
		float triSize = Rules.DefaultTriangleSize * sizeFactor;
		float visualFeatherMin = typeRules.DefaultVisualFeather.Min * sizeFactor;
		float visualFeatherMax = typeRules.DefaultVisualFeather.Max * sizeFactor;
		TriCoord adj0 = tri.GetAtEdge(0);
		TriCoord adj1 = tri.GetAtEdge(1);
		TriCoord adj2 = tri.GetAtEdge(2);
		bool isUp = tri.IsUp;
		TriCoord adj0L = adj0.GetAtEdge((!isUp) ? 2 : 0);
		TriCoord adj0R = adj0.GetAtEdge(isUp ? 1 : 0);
		TriCoord adj1L = adj1.GetAtEdge(isUp ? 1 : 0);
		TriCoord adj1R = adj1.GetAtEdge((!isUp) ? 1 : 2);
		TriCoord adj2L = adj2.GetAtEdge((!isUp) ? 1 : 2);
		TriCoord adj2R = adj2.GetAtEdge((!isUp) ? 2 : 0);
		TriCoord opp0 = tri.GetAtCorner(0);
		TriCoord opp1 = tri.GetAtCorner(1);
		TriCoord opp2 = tri.GetAtCorner(2);
		bool has0 = this[adj0] == triType;
		bool has1 = this[adj1] == triType;
		bool has2 = this[adj2] == triType;
		bool has0L = this[adj0L] == triType;
		bool has0R = this[adj0R] == triType;
		bool has1L = this[adj1L] == triType;
		bool has1R = this[adj1R] == triType;
		bool has2L = this[adj2L] == triType;
		bool has2R = this[adj2R] == triType;
		bool hasOpp0 = this[opp0] == triType;
		bool hasOpp1 = this[opp1] == triType;
		bool hasOpp2 = this[opp2] == triType;
		int type0 = GetConvexCornerType(has2, has0, has2R, has0L);
		int type1 = GetConvexCornerType(has0, has1, has0R, has1L);
		int type2 = GetConvexCornerType(has1, has2, has1R, has2L);
		tri.GetCorners(out var corner0, out var corner1, out var corner2);
		corner0 *= triSize;
		corner1 *= triSize;
		corner2 *= triSize;
		if (_IsSimple(type0, has2, has0, has2R, has0L, hasOpp0) && _IsSimple(type1, has0, has1, has0R, has1L, hasOpp1) && _IsSimple(type2, has1, has2, has1R, has2L, hasOpp2))
		{
			list.Add(new Triangle(corner0, corner1, corner2));
			return;
		}
		Vector2 center = tri.Center * triSize;
		Vector2 m0 = (corner0 + corner1) / 2f;
		Vector2 m1 = (corner1 + corner2) / 2f;
		Vector2 m2 = (corner2 + corner0) / 2f;
		_AddCorner(corner0, type0, center, m2, m0, has2, has0, has2R, has0L, hasOpp0, GetConcaveCornerType(has1R, hasLeft: true, has2L, has1, hasOpp2) == 3, GetConcaveCornerType(has1L, has0R, hasRight: true, hasOpp1, has1) == 3);
		_AddCorner(corner1, type1, center, m0, m1, has0, has1, has0R, has1L, hasOpp1, GetConcaveCornerType(has2R, hasLeft: true, has0L, has2, hasOpp0) == 3, GetConcaveCornerType(has2L, has1R, hasRight: true, hasOpp2, has2) == 3);
		_AddCorner(corner2, type2, center, m1, m2, has1, has2, has1R, has2L, hasOpp2, GetConcaveCornerType(has0R, hasLeft: true, has1L, has0, hasOpp1) == 3, GetConcaveCornerType(has0L, has2R, hasRight: true, hasOpp0, has0) == 3);
		void _AddCorner(Vector2 corner3, int num, Vector2 center2, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool hasLeft, bool hasRight, bool leftHasRight, bool rightHasLeft, bool hasOpp3, bool leftIsFullConcave, bool rightIsFullConcave)
		{
			switch (num)
			{
			case 0:
				_AddSharp(corner3, center2, leftEdgeMiddle, rightEdgeMiddle, hasLeft, hasRight, leftHasRight, rightHasLeft, hasOpp3, leftIsFullConcave, rightIsFullConcave);
				break;
			case 1:
				_AddHalfRoundedLeft(corner3, center2, leftEdgeMiddle, rightEdgeMiddle, rightIsFullConcave);
				break;
			case 2:
				_AddHalfRoundedRight(corner3, center2, leftEdgeMiddle, rightEdgeMiddle, leftIsFullConcave);
				break;
			case 3:
				_AddFullRounded(center2, leftEdgeMiddle, rightEdgeMiddle, leftIsFullConcave, rightIsFullConcave);
				break;
			default:
				throw new Exception("Unexpected corner type.");
			}
		}
		void _AddFlatFeather(Vector2 cornerA, Vector2 cornerB)
		{
			Vector2 perpNrml = (cornerA - cornerB).Perp().Normalize();
			Vector2 deltaMin = perpNrml * visualFeatherMin;
			Vector2 deltaMax = perpNrml * visualFeatherMax;
			Vector2 p0Min = cornerA + deltaMin;
			Vector2 p0Max = cornerA + deltaMax;
			Vector2 p1Min = cornerB + deltaMin;
			Vector2 p1Max = cornerB + deltaMax;
			list.Add(new Triangle(cornerA, cornerA, p0Min, p0Max, p1Min, p1Max, 1f, 0f, 0f));
			list.Add(new Triangle(cornerA, cornerA, p1Min, p1Max, cornerB, cornerB, 1f, 0f));
		}
		void _AddFlatFeatherRestrictedA(Vector2 cornerA, Vector2 cornerB)
		{
			Vector2 perpNrml = (cornerA - cornerB).Perp().Normalize();
			Vector2 deltaMin0 = perpNrml * Mathx.Min(visualFeatherMin, triSize * 0.28867513f);
			Vector2 deltaMax0 = perpNrml * Mathx.Min(visualFeatherMax, triSize * 0.28867513f);
			Vector2 deltaMin1 = perpNrml * visualFeatherMin;
			Vector2 deltaMax1 = perpNrml * visualFeatherMax;
			Vector2 p0Min = cornerA + deltaMin0;
			Vector2 p0Max = cornerA + deltaMax0;
			Vector2 p1Min = cornerB + deltaMin1;
			Vector2 p1Max = cornerB + deltaMax1;
			list.Add(new Triangle(cornerA, cornerA, p0Min, p0Max, p1Min, p1Max, 1f, 0f, 0f));
			list.Add(new Triangle(cornerA, cornerA, p1Min, p1Max, cornerB, cornerB, 1f, 0f));
		}
		void _AddFlatFeatherRestrictedB(Vector2 cornerA, Vector2 cornerB)
		{
			Vector2 perpNrml = (cornerA - cornerB).Perp().Normalize();
			Vector2 deltaMin0 = perpNrml * visualFeatherMin;
			Vector2 deltaMax0 = perpNrml * visualFeatherMax;
			Vector2 deltaMin1 = perpNrml * Mathx.Min(visualFeatherMin, triSize * 0.28867513f);
			Vector2 deltaMax1 = perpNrml * Mathx.Min(visualFeatherMax, triSize * 0.28867513f);
			Vector2 p0Min = cornerA + deltaMin0;
			Vector2 p0Max = cornerA + deltaMax0;
			Vector2 p1Min = cornerB + deltaMin1;
			Vector2 p1Max = cornerB + deltaMax1;
			list.Add(new Triangle(cornerA, cornerA, p0Min, p0Max, p1Min, p1Max, 1f, 0f, 0f));
			list.Add(new Triangle(cornerA, cornerA, p1Min, p1Max, cornerB, cornerB, 1f, 0f));
		}
		void _AddFullRounded(Vector2 v, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool leftIsFullConcave, bool rightIsFullConcave)
		{
			float leftVisualFeatherMin = (leftIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			float leftVisualFeatherMax = (leftIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			float rightVisualFeatherMin = (rightIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			float rightVisualFeatherMax = (rightIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			Vector2 delta = leftEdgeMiddle - v;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 leftFeatherDeltaMin = delta + deltaNrml * leftVisualFeatherMin;
			Vector2 leftFeatherDeltaMax = delta + deltaNrml * leftVisualFeatherMax;
			Vector2 p1 = leftEdgeMiddle;
			Vector2 featherP1Min = v + leftFeatherDeltaMin;
			Vector2 featherP1Max = v + leftFeatherDeltaMax;
			for (int i = 1; i <= typeRules.SharpCurveEdges - 1; i++)
			{
				float t = (float)i / (float)typeRules.SharpCurveEdges;
				float a = t * ((float)Math.PI * 2f / 3f);
				Vector2 p2 = v + delta.RotateAroundOrigin(a);
				list.Add(new Triangle(v, p1, p2));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherDeltaMin;
					Vector2 featherDeltaMax;
					if (t < 0.5f)
					{
						featherDeltaMin = delta + deltaNrml * Mathx.Lerp(leftVisualFeatherMin, visualFeatherMin, t * 2f);
						featherDeltaMax = delta + deltaNrml * Mathx.Lerp(leftVisualFeatherMax, visualFeatherMax, t * 2f);
					}
					else
					{
						featherDeltaMin = delta + deltaNrml * Mathx.Lerp(visualFeatherMin, rightVisualFeatherMin, t * 2f - 1f);
						featherDeltaMax = delta + deltaNrml * Mathx.Lerp(visualFeatherMax, rightVisualFeatherMax, t * 2f - 1f);
					}
					Vector2 featherP2Min = v + featherDeltaMin.RotateAroundOrigin(a);
					Vector2 featherP2Max = v + featherDeltaMax.RotateAroundOrigin(a);
					list.Add(new Triangle(p1, p1, featherP1Min, featherP1Max, featherP2Min, featherP2Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p2, p2, p1, p1, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
			list.Add(new Triangle(v, p1, rightEdgeMiddle));
			if (visualFeatherMin > 0f || visualFeatherMax > 0f)
			{
				Vector2 rightFeatherDeltaMin = delta + deltaNrml * rightVisualFeatherMin;
				Vector2 rightFeatherDeltaMax = delta + deltaNrml * rightVisualFeatherMax;
				Vector2 featherP2Min2 = v + rightFeatherDeltaMin.RotateAroundOrigin((float)Math.PI * 2f / 3f);
				Vector2 featherP2Max2 = v + rightFeatherDeltaMax.RotateAroundOrigin((float)Math.PI * 2f / 3f);
				list.Add(new Triangle(p1, p1, featherP1Min, featherP1Max, featherP2Min2, featherP2Max2, 1f, 0f, 0f));
				list.Add(new Triangle(featherP2Min2, featherP2Max2, rightEdgeMiddle, rightEdgeMiddle, p1, p1, 0f));
			}
		}
		void _AddHalfRoundedLeft(Vector2 v, Vector2 p3, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool rightIsFullConcave)
		{
			Vector2 circleCenter = leftEdgeMiddle - (v - leftEdgeMiddle);
			Vector2 delta = rightEdgeMiddle - circleCenter;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 featherDeltaMin0 = delta + deltaNrml * (rightIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			Vector2 featherDeltaMax0 = delta + deltaNrml * (rightIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			Vector2 featherDeltaMin1 = delta + deltaNrml * visualFeatherMin;
			Vector2 featherDeltaMax1 = delta + deltaNrml * visualFeatherMax;
			Vector2 p1 = rightEdgeMiddle;
			Vector2 featherP1Min = circleCenter + featherDeltaMin0;
			Vector2 featherP1Max = circleCenter + featherDeltaMax0;
			for (int i = 1; i <= typeRules.DullCurveEdges; i++)
			{
				float t = (float)i / (float)typeRules.DullCurveEdges;
				float a = t * ((float)Math.PI / 6f);
				Vector2 p2 = circleCenter + delta.RotateAroundOrigin(0f - a);
				list.Add(new Triangle(p3, p2, p1));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherP2Min = circleCenter + Vector2.Lerp(in featherDeltaMin0, in featherDeltaMin1, t).RotateAroundOrigin(0f - a);
					Vector2 featherP2Max = circleCenter + Vector2.Lerp(in featherDeltaMax0, in featherDeltaMax1, t).RotateAroundOrigin(0f - a);
					list.Add(new Triangle(p1, p1, featherP2Min, featherP2Max, featherP1Min, featherP1Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p1, p1, p2, p2, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
			list.Add(new Triangle(p3, leftEdgeMiddle, p1));
		}
		void _AddHalfRoundedRight(Vector2 v, Vector2 p3, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool leftIsFullConcave)
		{
			Vector2 circleCenter = rightEdgeMiddle - (v - rightEdgeMiddle);
			Vector2 delta = leftEdgeMiddle - circleCenter;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 featherDeltaMin0 = delta + deltaNrml * (leftIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			Vector2 featherDeltaMax0 = delta + deltaNrml * (leftIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			Vector2 featherDeltaMin1 = delta + deltaNrml * visualFeatherMin;
			Vector2 featherDeltaMax1 = delta + deltaNrml * visualFeatherMax;
			Vector2 p1 = leftEdgeMiddle;
			Vector2 featherP1Min = circleCenter + featherDeltaMin0;
			Vector2 featherP1Max = circleCenter + featherDeltaMax0;
			for (int i = 1; i <= typeRules.DullCurveEdges; i++)
			{
				float t = (float)i / (float)typeRules.DullCurveEdges;
				float a = t * ((float)Math.PI / 6f);
				Vector2 p2 = circleCenter + delta.RotateAroundOrigin(a);
				list.Add(new Triangle(p3, p1, p2));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherP2Min = circleCenter + Vector2.Lerp(in featherDeltaMin0, in featherDeltaMin1, t).RotateAroundOrigin(a);
					Vector2 featherP2Max = circleCenter + Vector2.Lerp(in featherDeltaMax0, in featherDeltaMax1, t).RotateAroundOrigin(a);
					list.Add(new Triangle(p1, p1, featherP1Min, featherP1Max, featherP2Min, featherP2Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p2, p2, p1, p1, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
			list.Add(new Triangle(p3, p1, rightEdgeMiddle));
		}
		void _AddSharp(Vector2 vector, Vector2 p, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool hasLeft, bool hasRight, bool leftHasRight, bool rightHasLeft, bool flag, bool leftIsFullConcave, bool rightIsFullConcave)
		{
			list.Add(new Triangle(p, leftEdgeMiddle, vector));
			list.Add(new Triangle(p, vector, rightEdgeMiddle));
			if ((visualFeatherMin > 0f || visualFeatherMax > 0f) && !flag)
			{
				if ((hasRight & rightHasLeft) && !hasLeft)
				{
					if (leftIsFullConcave)
					{
						_AddFlatFeatherRestrictedA(leftEdgeMiddle, vector);
					}
					else
					{
						_AddFlatFeather(leftEdgeMiddle, vector);
					}
				}
				if ((hasLeft & leftHasRight) && !hasRight)
				{
					if (rightIsFullConcave)
					{
						_AddFlatFeatherRestrictedB(vector, rightEdgeMiddle);
					}
					else
					{
						_AddFlatFeather(vector, rightEdgeMiddle);
					}
				}
			}
		}
		bool _IsSimple(int num, bool hasLeft, bool hasRight, bool leftHasRight, bool rightHasLeft, bool flag)
		{
			if (num != 0)
			{
				return false;
			}
			if ((visualFeatherMin > 0f || visualFeatherMax > 0f) && !flag)
			{
				if ((hasRight & rightHasLeft) && !hasLeft)
				{
					return false;
				}
				if ((hasLeft & leftHasRight) && !hasRight)
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Outputs a list of graphics triangles to render for the specified *empty* triangle cell that's adjacent to the specified type of nebula.
	/// </summary>
	private void GetEmptyDrawTriangles(TriCoord tri, NebulaTypeRules typeRules, List<Triangle> list, float sizeFactor)
	{
		ID<NebulaTypeRules> triType = typeRules.ID;
		float triSize = Rules.DefaultTriangleSize * sizeFactor;
		float visualFeatherMin = typeRules.DefaultVisualFeather.Min * sizeFactor;
		float visualFeatherMax = typeRules.DefaultVisualFeather.Max * sizeFactor;
		TriCoord adj0 = tri.GetAtEdge(0);
		TriCoord adj1 = tri.GetAtEdge(1);
		TriCoord adj2 = tri.GetAtEdge(2);
		bool isUp = tri.IsUp;
		TriCoord adj0L = adj0.GetAtEdge((!isUp) ? 2 : 0);
		TriCoord adj0R = adj0.GetAtEdge(isUp ? 1 : 0);
		TriCoord adj1L = adj1.GetAtEdge(isUp ? 1 : 0);
		TriCoord adj1R = adj1.GetAtEdge((!isUp) ? 1 : 2);
		TriCoord adj2L = adj2.GetAtEdge((!isUp) ? 1 : 2);
		TriCoord adj2R = adj2.GetAtEdge((!isUp) ? 2 : 0);
		TriCoord opp0 = tri.GetAtCorner(0);
		TriCoord opp1 = tri.GetAtCorner(1);
		TriCoord opp2 = tri.GetAtCorner(2);
		bool hasAdj0 = this[adj0] == triType;
		bool hasAdj1 = this[adj1] == triType;
		bool hasAdj2 = this[adj2] == triType;
		bool hasAdj0L = this[adj0L] == triType;
		bool hasAdj0R = this[adj0R] == triType;
		bool hasAdj1L = this[adj1L] == triType;
		bool hasAdj1R = this[adj1R] == triType;
		bool hasAdj2L = this[adj2L] == triType;
		bool hasAdj2R = this[adj2R] == triType;
		bool hasOpp0 = this[opp0] == triType;
		bool hasOpp1 = this[opp1] == triType;
		bool hasOpp2 = this[opp2] == triType;
		int type0 = GetConcaveCornerType(hasOpp0, hasAdj2, hasAdj0, hasAdj2R, hasAdj0L);
		int type1 = GetConcaveCornerType(hasOpp1, hasAdj0, hasAdj1, hasAdj0R, hasAdj1L);
		int type2 = GetConcaveCornerType(hasOpp2, hasAdj1, hasAdj2, hasAdj1R, hasAdj2L);
		if (type0 > 0 || type1 > 0 || type2 > 0)
		{
			tri.GetCorners(out var corner0, out var corner1, out var corner2);
			corner0 *= triSize;
			corner1 *= triSize;
			corner2 *= triSize;
			Vector2 center = tri.Center * triSize;
			Vector2 m0 = (corner0 + corner1) / 2f;
			Vector2 m1 = (corner1 + corner2) / 2f;
			Vector2 m2 = (corner2 + corner0) / 2f;
			_AddCorner(corner0, type0, center, m2, m0, type2 == 3, type1 == 3);
			_AddCorner(corner1, type1, center, m0, m1, type0 == 3, type2 == 3);
			_AddCorner(corner2, type2, center, m1, m2, type1 == 3, type0 == 3);
		}
		void _AddCorner(Vector2 corner3, int num, Vector2 center2, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool leftIsFullConcave, bool rightIsFullConcave)
		{
			switch (num)
			{
			case 1:
				_AddHalfRoundedLeft(corner3, leftEdgeMiddle, rightEdgeMiddle, rightIsFullConcave);
				break;
			case 2:
				_AddHalfRoundedRight(corner3, leftEdgeMiddle, rightEdgeMiddle, leftIsFullConcave);
				break;
			case 3:
				_AddFullRounded(corner3, center2, leftEdgeMiddle, rightEdgeMiddle);
				break;
			default:
				throw new Exception("Unexpected corner type.");
			case -1:
			case 0:
				break;
			}
		}
		void _AddFullRounded(Vector2 p3, Vector2 v, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle)
		{
			Vector2 delta = leftEdgeMiddle - v;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 featherDeltaMin = delta - deltaNrml * Mathx.Min(visualFeatherMin, triSize * 0.28867513f);
			Vector2 featherDeltaMax = delta - deltaNrml * Mathx.Min(visualFeatherMax, triSize * 0.28867513f);
			Vector2 p1 = leftEdgeMiddle;
			Vector2 featherP1Min = v + featherDeltaMin;
			Vector2 featherP1Max = v + featherDeltaMax;
			for (int i = 1; i <= typeRules.SharpCurveEdges - 1; i++)
			{
				float a = (float)i / (float)typeRules.SharpCurveEdges * ((float)Math.PI * 2f / 3f);
				Vector2 p2 = v + delta.RotateAroundOrigin(a);
				list.Add(new Triangle(p3, p2, p1));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherP2Min = v + featherDeltaMin.RotateAroundOrigin(a);
					Vector2 featherP2Max = v + featherDeltaMax.RotateAroundOrigin(a);
					list.Add(new Triangle(p1, p1, featherP2Min, featherP2Max, featherP1Min, featherP1Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p1, p1, p2, p2, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
			list.Add(new Triangle(p3, rightEdgeMiddle, p1));
			if (visualFeatherMin > 0f || visualFeatherMax > 0f)
			{
				Vector2 featherP2Min2 = v + featherDeltaMin.RotateAroundOrigin((float)Math.PI * 2f / 3f);
				Vector2 featherP2Max2 = v + featherDeltaMax.RotateAroundOrigin((float)Math.PI * 2f / 3f);
				list.Add(new Triangle(p1, p1, featherP2Min2, featherP2Max2, featherP1Min, featherP1Max, 1f, 0f, 0f));
				list.Add(new Triangle(featherP2Min2, featherP2Max2, p1, p1, rightEdgeMiddle, rightEdgeMiddle, 0f));
			}
		}
		void _AddHalfRoundedLeft(Vector2 v, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool rightIsFullConcave)
		{
			Vector2 circleCenter = leftEdgeMiddle - (v - leftEdgeMiddle);
			Vector2 delta = rightEdgeMiddle - circleCenter;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 featherDeltaMin0 = delta - deltaNrml * (rightIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			Vector2 featherDeltaMax0 = delta - deltaNrml * (rightIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			Vector2 featherDeltaMin1 = delta - deltaNrml * visualFeatherMin;
			Vector2 featherDeltaMax1 = delta - deltaNrml * visualFeatherMax;
			Vector2 p1 = rightEdgeMiddle;
			Vector2 featherP1Min = circleCenter + featherDeltaMin0;
			Vector2 featherP1Max = circleCenter + featherDeltaMax0;
			for (int i = 1; i <= typeRules.DullCurveEdges; i++)
			{
				float t = (float)i / (float)typeRules.DullCurveEdges;
				float a = t * ((float)Math.PI / 6f);
				Vector2 p2 = circleCenter + delta.RotateAroundOrigin(0f - a);
				list.Add(new Triangle(v, p1, p2));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherP2Min = circleCenter + Vector2.Lerp(in featherDeltaMin0, in featherDeltaMin1, t).RotateAroundOrigin(0f - a);
					Vector2 featherP2Max = circleCenter + Vector2.Lerp(in featherDeltaMax0, in featherDeltaMax1, t).RotateAroundOrigin(0f - a);
					list.Add(new Triangle(p1, p1, featherP1Min, featherP1Max, featherP2Min, featherP2Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p2, p2, p1, p1, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
		}
		void _AddHalfRoundedRight(Vector2 v, Vector2 leftEdgeMiddle, Vector2 rightEdgeMiddle, bool leftIsFullConcave)
		{
			Vector2 circleCenter = rightEdgeMiddle - (v - rightEdgeMiddle);
			Vector2 delta = leftEdgeMiddle - circleCenter;
			Vector2 deltaNrml = delta.Normalize();
			Vector2 featherDeltaMin0 = delta - deltaNrml * (leftIsFullConcave ? Mathx.Min(visualFeatherMin, triSize * 0.28867513f) : visualFeatherMin);
			Vector2 featherDeltaMax0 = delta - deltaNrml * (leftIsFullConcave ? Mathx.Min(visualFeatherMax, triSize * 0.28867513f) : visualFeatherMax);
			Vector2 featherDeltaMin1 = delta - deltaNrml * visualFeatherMin;
			Vector2 featherDeltaMax1 = delta - deltaNrml * visualFeatherMax;
			Vector2 p1 = leftEdgeMiddle;
			Vector2 featherP1Min = circleCenter + featherDeltaMin0;
			Vector2 featherP1Max = circleCenter + featherDeltaMax0;
			for (int i = 1; i <= typeRules.DullCurveEdges; i++)
			{
				float t = (float)i / (float)typeRules.DullCurveEdges;
				float a = t * ((float)Math.PI / 6f);
				Vector2 p2 = circleCenter + delta.RotateAroundOrigin(a);
				list.Add(new Triangle(v, p2, p1));
				if (visualFeatherMin > 0f || visualFeatherMax > 0f)
				{
					Vector2 featherP2Min = circleCenter + Vector2.Lerp(in featherDeltaMin0, in featherDeltaMin1, t).RotateAroundOrigin(a);
					Vector2 featherP2Max = circleCenter + Vector2.Lerp(in featherDeltaMax0, in featherDeltaMax1, t).RotateAroundOrigin(a);
					list.Add(new Triangle(p1, p1, featherP2Min, featherP2Max, featherP1Min, featherP1Max, 1f, 0f, 0f));
					list.Add(new Triangle(featherP2Min, featherP2Max, p1, p1, p2, p2, 0f));
					featherP1Min = featherP2Min;
					featherP1Max = featherP2Max;
				}
				p1 = p2;
			}
		}
	}

	/// <summary>
	/// Returns the type of corner for convex corners given the presence of the specified triangles.
	/// 0 == sharp
	/// 1 == half rounded (blends with left)
	/// 2 == half rounded (blends with right)
	/// 3 == full rounded
	/// </summary>
	private static int GetConvexCornerType(bool hasLeft, bool hasRight, bool leftHasRight, bool rightHasLeft)
	{
		if (hasLeft)
		{
			if (hasRight | leftHasRight)
			{
				return 0;
			}
			return 1;
		}
		if (hasRight)
		{
			if (rightHasLeft)
			{
				return 0;
			}
			return 2;
		}
		return 3;
	}

	/// <summary>
	/// Returns the type of corner for concave corners given the presence of the specified triangles.
	/// -1 == none but points to flat edge
	/// 0 == none
	/// 1 == half rounded (blends with left)
	/// 2 == half rounded (blends with right)
	/// 3 == full rounded
	/// </summary>
	private static int GetConcaveCornerType(bool hasOpposite, bool hasLeft, bool hasRight, bool leftHasRight, bool rightHasLeft)
	{
		if (hasOpposite & leftHasRight & rightHasLeft)
		{
			if (hasLeft)
			{
				if (hasRight)
				{
					return 3;
				}
				return 2;
			}
			if (hasRight)
			{
				return 1;
			}
			return -1;
		}
		return 0;
	}

	/// <summary>
	/// Returns a value between 0.0 and 1.0 indicating how deep the specified point is inside the specified type of nebula.
	/// </summary>
	private float GetInsideStrengthImpl(Vector2 worldPoint, ID<NebulaTypeRules> nebulaType, NebulaFeatherType featherType, float buffer, TriCoord coord, Vector2 center, Vector2 corner, Vector2 leftCorner, Vector2 rightCorner, TriCoord opposite, TriCoord left, TriCoord right, TriCoord leftsRight, TriCoord rightsLeft, out TriCoord nearestFilledTri)
	{
		float sizeFactor = Sim.Mode.GetNebulaSizeFactor();
		float triSize = Rules.DefaultTriangleSize * sizeFactor;
		bool hasLeft = this[left] == nebulaType;
		bool hasRight = this[right] == nebulaType;
		bool leftHasRight = this[leftsRight] == nebulaType;
		bool rightHasLeft = this[rightsLeft] == nebulaType;
		Circle? circle;
		if (this[coord] == nebulaType)
		{
			nearestFilledTri = coord;
			int cornerType = GetConvexCornerType(hasLeft, hasRight, leftHasRight, rightHasLeft);
			circle = _GetCornerCircle(cornerType, corner, leftCorner, rightCorner, center, triSize);
			if (circle.HasValue)
			{
				Circle cornerCircle = circle.GetValueOrDefault();
				if (cornerCircle.Contains(in worldPoint))
				{
					return 1f;
				}
				NebulaTypeRules typeRules = GameApp.Rules.GetNebulaTypeRules(nebulaType);
				float feather = typeRules.GetDefaultFeatherDistance(featherType) * sizeFactor + buffer;
				float dist = cornerCircle.Center.DistanceTo(in worldPoint);
				return 1f - Mathx.InverseLerp(cornerCircle.Radius, cornerCircle.Radius + feather, dist);
			}
			return 1f;
		}
		NebulaTypeRules typeRules2 = GameApp.Rules.GetNebulaTypeRules(nebulaType);
		float feather2 = typeRules2.GetDefaultFeatherDistance(featherType) * sizeFactor + buffer;
		bool hasOpposite = this[opposite] == nebulaType;
		int cornerType2 = GetConcaveCornerType(hasOpposite, hasLeft, hasRight, leftHasRight, rightHasLeft);
		if (cornerType2 == -1)
		{
			nearestFilledTri = opposite;
			float dist2 = new Line(in corner, corner + (center - corner).Perp()).DistanceTo(in worldPoint);
			return 1f - Mathx.InverseLerp(0f, feather2, dist2);
		}
		circle = _GetCornerCircle(cornerType2, corner, leftCorner, rightCorner, center, triSize);
		if (circle.HasValue)
		{
			Circle cornerCircle2 = circle.GetValueOrDefault();
			nearestFilledTri = opposite;
			float dist3 = cornerCircle2.Center.DistanceTo(in worldPoint);
			return Mathx.InverseLerp(cornerCircle2.Radius - feather2, cornerCircle2.Radius, dist3);
		}
		if (feather2 > 0f)
		{
			float adjConvex = 0f;
			nearestFilledTri = default;
			if (hasLeft)
			{
				float value = _GetAdjConvex(left, new Line(in corner, in leftCorner));
				if (value > 0f)
				{
					nearestFilledTri = left;
					adjConvex = value;
				}
			}
			if (hasRight)
			{
				float value2 = _GetAdjConvex(right, new Line(in corner, in rightCorner));
				if (value2 > 0f)
				{
					nearestFilledTri = right;
					adjConvex = Mathx.Max(adjConvex, value2);
				}
			}
			return adjConvex;
		}
		nearestFilledTri = default;
		return 0f;
		float _GetAdjConvex(TriCoord adj, Line sharedEdge)
		{
			GetNearestCorner(adj, worldPoint, triSize, out var adjCorner, out var adjLeftCorner, out var adjRightCorner, out var _, out var adjLeft, out var adjRight, out var adjLeftsRight, out var adjRightsLeft);
			Vector2 adjCenter = adj.Center * triSize;
			bool adjHasLeft = this[adjLeft] == nebulaType;
			bool adjHasRight = this[adjRight] == nebulaType;
			bool adjLeftHasRight = this[adjLeftsRight] == nebulaType;
			bool adjRightHasLeft = this[adjRightsLeft] == nebulaType;
			int cornerType3 = GetConvexCornerType(adjHasLeft, adjHasRight, adjLeftHasRight, adjRightHasLeft);
			Circle? circle2 = _GetCornerCircle(cornerType3, adjCorner, adjLeftCorner, adjRightCorner, adjCenter, triSize);
			if (circle2.HasValue)
			{
				Circle cornerCircle3 = circle2.GetValueOrDefault();
				float dist4 = cornerCircle3.Center.DistanceTo(in worldPoint);
				return 1f - Mathx.InverseLerp(cornerCircle3.Radius, cornerCircle3.Radius + feather2, dist4);
			}
			float dist5 = sharedEdge.DistanceTo(in worldPoint);
			return 1f - Mathx.InverseLerp(0f, feather2, dist5);
		}
		static Circle? _GetCornerCircle(int num, Vector2 vector, Vector2 center2, Vector2 center3, Vector2 center4, float triangleSize)
		{
			return num switch
			{
				0 => (Circle?)null, 
				1 => new Circle(in center2, 0.8660254f * triangleSize), 
				2 => new Circle(in center3, 0.8660254f * triangleSize), 
				3 => new Circle(in center4, 0.28867513f * triangleSize), 
				_ => throw new Exception("Unexpected corner type."), 
			};
		}
	}

	/// <summary>
	/// Outputs information about the corner nearest to worldPoint.
	/// </summary>
	private static void GetNearestCorner(TriCoord coord, Vector2 worldPoint, float triSize, out Vector2 corner, out Vector2 leftCorner, out Vector2 rightCorner, out TriCoord opposite, out TriCoord left, out TriCoord right, out TriCoord leftsRight, out TriCoord rightsLeft)
	{
		bool isUp = coord.IsUp;
		coord.GetCorners(out var c0, out var c1, out var c2);
		c0 *= triSize;
		c1 *= triSize;
		c2 *= triSize;
		float dd0 = worldPoint.DistanceSquaredTo(in c0);
		float dd1 = worldPoint.DistanceSquaredTo(in c1);
		float dd2 = worldPoint.DistanceSquaredTo(in c2);
		if (dd0 <= dd1)
		{
			if (dd0 <= dd2)
			{
				corner = c0;
				leftCorner = c2;
				rightCorner = c1;
				opposite = coord.GetAtCorner(0);
				left = coord.GetAtEdge(2);
				right = coord.GetAtEdge(0);
				leftsRight = left.GetAtEdge((!isUp) ? 2 : 0);
				rightsLeft = right.GetAtEdge((!isUp) ? 2 : 0);
			}
			else
			{
				corner = c2;
				leftCorner = c1;
				rightCorner = c0;
				opposite = coord.GetAtCorner(2);
				left = coord.GetAtEdge(1);
				right = coord.GetAtEdge(2);
				leftsRight = left.GetAtEdge((!isUp) ? 1 : 2);
				rightsLeft = right.GetAtEdge((!isUp) ? 1 : 2);
			}
		}
		else if (dd1 <= dd2)
		{
			corner = c1;
			leftCorner = c0;
			rightCorner = c2;
			opposite = coord.GetAtCorner(1);
			left = coord.GetAtEdge(0);
			right = coord.GetAtEdge(1);
			leftsRight = left.GetAtEdge(isUp ? 1 : 0);
			rightsLeft = right.GetAtEdge(isUp ? 1 : 0);
		}
		else
		{
			corner = c2;
			leftCorner = c1;
			rightCorner = c0;
			opposite = coord.GetAtCorner(2);
			left = coord.GetAtEdge(1);
			right = coord.GetAtEdge(2);
			leftsRight = left.GetAtEdge((!isUp) ? 1 : 2);
			rightsLeft = right.GetAtEdge((!isUp) ? 1 : 2);
		}
	}

	/// <summary>
	/// Returns the dictionary key for the RenderRegion containing the specified nebula triangle.
	/// </summary>
	private IntVector2 GetRegionKey(TriCoord tri)
	{
		return new IntVector2(Mathx.DivRoundDown(tri.X, Rules.RegionSize.X), Mathx.DivRoundDown(tri.Y, Rules.RegionSize.Y));
	}

	/// <summary>
	/// Returns the RenderRegion for the specified key, creating it if necessary.
	/// </summary>
	private RenderRegion GetRegion(RegionKey key)
	{
		if (!_regions.TryGetValue(key, out RenderRegion region))
		{
			IntRect area = new IntRect(key.Region.X * Rules.RegionSize.X, key.Region.Y * Rules.RegionSize.Y, Rules.RegionSize.X, Rules.RegionSize.Y);
			NebulaTypeRules type = GameApp.Rules.GetNebulaTypeRules(key.Type);
			_regions.Add(key, region = new RenderRegion(this, type, key, area));
			Sim.Components.Add(region);
		}
		return region;
	}

	/// <summary>
	/// Refreshes all render regions that could be affected by the presence or absence of the specified nebula triangle.
	/// </summary>
	private void RefreshSurroundingRegions(TriCoord tri, ID<NebulaTypeRules> type)
	{
		TempHashSet<IntVector2> toRefresh = TempHashSet<IntVector2>.Alloc();
		try
		{
			_AddTri(tri);
			TriCoord adj0 = tri.GetAtEdge(0);
			TriCoord adj1 = tri.GetAtEdge(1);
			TriCoord adj2 = tri.GetAtEdge(2);
			bool isUp = tri.IsUp;
			TriCoord adj0L = adj0.GetAtEdge((!isUp) ? 2 : 0);
			TriCoord adj0R = adj0.GetAtEdge(isUp ? 1 : 0);
			TriCoord adj1L = adj1.GetAtEdge(isUp ? 1 : 0);
			TriCoord adj1R = adj1.GetAtEdge((!isUp) ? 1 : 2);
			TriCoord adj2L = adj2.GetAtEdge((!isUp) ? 1 : 2);
			TriCoord adj2R = adj2.GetAtEdge((!isUp) ? 2 : 0);
			TriCoord opp0 = tri.GetAtCorner(0);
			TriCoord opp1 = tri.GetAtCorner(1);
			TriCoord opp2 = tri.GetAtCorner(2);
			_AddTri(adj0);
			_AddTri(adj1);
			_AddTri(adj2);
			_AddTri(adj0L);
			_AddTri(adj0R);
			_AddTri(adj1L);
			_AddTri(adj1R);
			_AddTri(adj2L);
			_AddTri(adj2R);
			_AddTri(opp0);
			_AddTri(opp1);
			_AddTri(opp2);
			foreach (IntVector2 key in toRefresh)
			{
				GetRegion(new RegionKey(key, type)).NeedsRefresh();
			}
		}
		finally
		{
			if (toRefresh != null)
			{
				((IDisposable)toRefresh).Dispose();
			}
		}
		void _AddTri(TriCoord regionTri)
		{
			toRefresh.Add(GetRegionKey(regionTri));
		}
	}
}
