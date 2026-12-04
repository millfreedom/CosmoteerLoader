using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Scene2D;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// Renders the borders around the faction territories on the galaxy map.
/// </summary>
internal class FactionBordersRenderer : SceneComponent, IDisposable
{
	private readonly MapNodeManager _nodes;

	private readonly GraphicsList<Quad> _quads = new GraphicsList<Quad>(App.Graphics, PerformanceMode.Static);

	private bool _needsRefresh = true;

	/// <summary>
	/// Gets the career mode map rules.
	/// </summary>
	public MapRules Rules => GameApp.Rules.GalaxyMap;

	/// <summary>
	/// Creates the FactionBordersRenderer for the specified map nodes.
	/// </summary>
	public FactionBordersRenderer(MapNodeManager nodes)
	{
		if (nodes == null)
		{
			throw new ArgumentNullException("nodes");
		}
		_nodes = nodes;
		RenderBucket = 3;
		nodes.NodeAdded += OnNodeAdded;
		nodes.NodeRemoved += OnNodeRemoved;
		foreach (MapNode node in nodes)
		{
			OnNodeAdded(null, node);
		}
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this FactionBordersRenderer.
	/// </summary>
	public void Dispose()
	{
		_quads.Dispose();
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		RefreshQuads();
		App.Graphics.Clear(null, null, 0);
		StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
		App.Graphics.StencilBufferMode = new StencilBufferMode(1, 1, 1, StencilComparison.Greater, StencilModification.ReplaceWithReference);
		App.Graphics.SetToMaterial(Rules.FactionBorderSprite);
		_quads.Draw(App.Graphics);
		App.Graphics.StencilBufferMode = oldStencil;
	}

	/// <summary>
	/// If necessary, refreshes all of the quads that need to be rendered.
	/// </summary>
	private void RefreshQuads()
	{
		if (!_needsRefresh)
		{
			return;
		}
		_quads.Clear();
		ISprite sprite = Rules.FactionBorderSprite;
		Dictionary<ID<FactionRules>, Dictionary<Vector2, List<Vector2>>> segmentsByFaction = GetAllBorderSegments();
		foreach (var (faction, chain) in segmentsByFaction)
		{
			Color color = GameApp.Rules.GetFactionRules(faction).BorderColor;
			AddBezierBorderSegments(chain, sprite.Size.Y, sprite.Color * color, sprite.UVRect);
		}
		_quads.Trim();
		_needsRefresh = false;
	}

	/// <summary>
	/// Adds all of the border segments in the specified chain of bezier curves to the quad list.
	/// </summary>
	private void AddBezierBorderSegments(Dictionary<Vector2, List<Vector2>> segmentChain, float thickness, Color color, Rect uvRect)
	{
		Quad quad = default;
		foreach (KeyValuePair<Vector2, List<Vector2>> item in segmentChain)
		{
			item.Deconstruct(out var key, out var value);
			Vector2 p0 = key;
			List<Vector2> p1List = value;
			foreach (Vector2 item2 in p1List)
			{
				Vector2 p1 = item2;
				Vector2 curveP0;
				Vector2 curveP1;
				Vector2 curveP2;
				if (segmentChain.TryGetValue(p1, out List<Vector2> chainList))
				{
					Vector2 p2 = _GetNextChainLink(p0, p1, chainList);
					key = p0 + p1;
					curveP0 = key * 0.5f;
					curveP1 = p1;
					key = p1 + p2;
					curveP2 = key * 0.5f;
					float dist = curveP0.DistanceTo(in curveP1) + curveP1.DistanceTo(in curveP2);
					int segments = (int)Mathx.Ceiling(dist * Rules.FactionCurveSegmentsPerDistance);
					Vector2 s0 = _EvalCurvePoint(0f);
					Vector2 n0 = _EvalCurveNrml(0f);
					for (int i = 1; i <= segments; i++)
					{
						float t = (float)i / (float)segments;
						Vector2 s1 = _EvalCurvePoint(t);
						Vector2 n1 = _EvalCurveNrml(t);
						quad.V1.Location = s0;
						quad.V2.Location = s1;
						ref Vert v = ref quad.V3;
						key = n0 * thickness;
						v.Location = s0 + key;
						ref Vert v2 = ref quad.V4;
						key = n1 * thickness;
						v2.Location = s1 + key;
						quad.V1.Color = color;
						quad.V2.Color = color;
						quad.V3.Color = color;
						quad.V4.Color = color;
						quad.V1.TextureUV = uvRect.TopLeftCorner;
						quad.V2.TextureUV = uvRect.TopLeftCorner;
						quad.V3.TextureUV = uvRect.BottomLeftCorner;
						quad.V4.TextureUV = uvRect.BottomLeftCorner;
						_quads.Add(quad);
						s0 = s1;
						n0 = n1;
					}
				}
				Vector2 _EvalCurveNrml(float num)
				{
					return (2f * (1f - num) * (curveP1 - curveP0) + 2f * num * (curveP2 - curveP1)).Perp().Normalize();
				}
				Vector2 _EvalCurvePoint(float num)
				{
					return (1f - num).Squared() * curveP0 + 2f * (1f - num) * num * curveP1 + num.Squared() * curveP2;
				}
			}
		}
		static Vector2 _GetNextChainLink(Vector2 vector, Vector2 point, List<Vector2> list)
		{
			Direction p01Dir = vector.DirectionTo(in point);
			Angle minAngle = float.PositiveInfinity;
			Vector2 minAnglePoint = default;
			foreach (Vector2 p3 in list)
			{
				Angle a = p3.DirectionTo(in point).PositiveAngleTo(p01Dir);
				if ((float)a < (float)minAngle)
				{
					minAngle = a;
					minAnglePoint = p3;
				}
			}
			return minAnglePoint;
		}
	}

	/// <summary>
	/// Returns a collection with all of the border segments in the galaxy map, organized by faction.
	/// </summary>
	private Dictionary<ID<FactionRules>, Dictionary<Vector2, List<Vector2>>> GetAllBorderSegments()
	{
		Dictionary<ID<FactionRules>, Dictionary<Vector2, List<Vector2>>> ret = new Dictionary<ID<FactionRules>, Dictionary<Vector2, List<Vector2>>>();
		Dictionary<IntVector2, List<(Vector2, Vector2)>> unifierMap = new Dictionary<IntVector2, List<(Vector2, Vector2)>>();
		GeoTree<object, Vector2> imaginaryNodes = GetImaginaryNodes();
		foreach (MapNode node in _nodes)
		{
			ID<FactionRules>? controllingFaction = node.ControllingFaction;
			if (!controllingFaction.HasValue)
			{
				continue;
			}
			ID<FactionRules> faction = controllingFaction.GetValueOrDefault();
			if (!ret.TryGetValue(faction, out var segmentChain))
			{
				ret.Add(faction, segmentChain = new Dictionary<Vector2, List<Vector2>>());
			}
			List<(Segment, bool)> borderSegments = GetBorderSegments(node, unifierMap, imaginaryNodes);
			foreach (var item in borderSegments)
			{
				var (s, _) = item;
				if (item.Item2)
				{
					if (!segmentChain.TryGetValue(s.Point1, out var list))
					{
						segmentChain.Add(s.Point1, list = new List<Vector2>());
					}
					list.Add(s.Point2);
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns a list with the borders segments that should be rendered for the specified node.
	/// </summary>
	private List<(Segment Segment, bool HasBorder)> GetBorderSegments(MapNode node, Dictionary<IntVector2, List<(Vector2, Vector2)>> unifierMap, GeoTree<object?, Vector2> imaginaryNodes)
	{
		List<(Segment, bool)> ret = new List<(Segment, bool)>();
		Vector2 nodeLoc = node.Location;
		List<(Vector2, bool)> adjLocs = GetOrderedAdjacentNodes(node, imaginaryNodes);
		foreach (var item in adjLocs)
		{
			Vector2 adjLoc = item.Item1;
			bool hasBorder = item.Item2;
			Segment? borderSegment = GetBorderSegment(nodeLoc, adjLoc, adjLocs);
			if (borderSegment.HasValue)
			{
				Segment s = borderSegment.GetValueOrDefault();
				Vector2 p1 = UnifyPoint(s.Point1, unifierMap);
				Vector2 p2 = UnifyPoint(s.Point2, unifierMap);
				if (p1 != p2)
				{
					ret.Add((new Segment(in p1, in p2), hasBorder));
				}
			}
		}
		float borderRadius = Rules.FactionBorderRadius;
		if (ret.Count == 0)
		{
			Vector2 p3 = UnifyPoint(nodeLoc + new Vector2(borderRadius, 0f), unifierMap);
			Vector2 p4 = UnifyPoint(nodeLoc + new Vector2(0f, borderRadius), unifierMap);
			Vector2 p5 = UnifyPoint(nodeLoc + new Vector2(0f - borderRadius, 0f), unifierMap);
			Vector2 p6 = UnifyPoint(nodeLoc + new Vector2(0f, 0f - borderRadius), unifierMap);
			ret.Add((new Segment(in p3, in p4), true));
			ret.Add((new Segment(in p4, in p5), true));
			ret.Add((new Segment(in p5, in p6), true));
			ret.Add((new Segment(in p6, in p3), true));
			return ret;
		}
		Angle maxAngle = Rules.FactionMaxMissingBorderAngle;
		(Segment, bool) prevSegment = ret[ret.Count - 1];
		Vector2 prevEndPoint = prevSegment.Item1.Point2;
		for (int i = 0; i < ret.Count; i++)
		{
			(Segment, bool) curSegment = ret[i];
			Vector2 startPoint = ret[i].Item1.Point1;
			Vector2 endPoint = ret[i].Item1.Point2;
			if (startPoint.DistanceSquaredTo(in prevEndPoint) > Rules.FactionBorderPointUnifyTolerance.Squared())
			{
				Direction d1 = nodeLoc.DirectionTo(in prevEndPoint);
				Direction d2 = nodeLoc.DirectionTo(in startPoint);
				Angle a = d1.PositiveAngleTo(d2);
				int segments = (int)((float)a / (float)maxAngle) + 1;
				Angle anglePerSegment = (float)a / (float)segments;
				for (int j = 0; j < segments; j++)
				{
					Vector2 p7 = ((j == 0) ? prevEndPoint : UnifyPoint(nodeLoc + Vector2.FromAngle(d1 + (float)anglePerSegment * (float)j) * borderRadius, unifierMap));
					Vector2 p8 = ((j == segments - 1) ? startPoint : UnifyPoint(nodeLoc + Vector2.FromAngle(d1 + (float)anglePerSegment * (float)(j + 1)) * borderRadius, unifierMap));
					ret.Insert(i++, (new Segment(in p7, in p8), curSegment.Item2 || prevSegment.Item2));
				}
			}
			prevSegment = curSegment;
			prevEndPoint = endPoint;
		}
		return ret;
	}

	/// <summary>
	/// Returns a list with the locations of all the nodes nearby the specified node, ordered clockwise.
	/// </summary>
	private List<(Vector2 Loc, bool HasBorder)> GetOrderedAdjacentNodes(MapNode node, GeoTree<object?, Vector2> imaginaryNodes)
	{
		List<(Vector2, bool)> ret = new List<(Vector2, bool)>();
		Vector2 nodeLoc = node.Location;
		ID<FactionRules>? nodeFaction = node.ControllingFaction;
		Circle search = new Circle(in nodeLoc, Rules.FactionBorderRadius * 2f);
		foreach (MapNode other in _nodes.FindNodesWithin(search))
		{
			if (other != node)
			{
				ID<FactionRules>? otherFaction = other.ControllingFaction;
				ret.Add((other.Location, nodeFaction != otherFaction));
			}
		}
		foreach (Geo<object, Vector2> item in imaginaryNodes.FindWithin(search))
		{
			ret.Add((item.Position, true));
		}
		ret.Sort(((Vector2 Loc, bool HasBorder) a, (Vector2 Loc, bool HasBorder) b) => nodeLoc.DirectionTo(in a.Loc).CompareTo(nodeLoc.DirectionTo(in b.Loc)));
		return ret;
	}

	/// <summary>
	/// Returns the line segment, if any, that is the border between the specified nodes.
	/// </summary>
	private Segment? GetBorderSegment(Vector2 nodeLoc, Vector2 otherNodeLoc, List<(Vector2 Loc, bool HasBorder)> adjLocs)
	{
		Segment? segmentSeparating = GetSegmentSeparating(nodeLoc, otherNodeLoc);
		if (segmentSeparating.HasValue)
		{
			Segment seg = segmentSeparating.GetValueOrDefault();
			float minT = 0f;
			float maxT = 1f;
			foreach (var adjLoc2 in adjLocs)
			{
				Vector2 adjLoc = adjLoc2.Loc;
				if (!(adjLoc != otherNodeLoc))
				{
					continue;
				}
				segmentSeparating = GetSegmentSeparating(nodeLoc, adjLoc);
				if (!segmentSeparating.HasValue)
				{
					continue;
				}
				Segment adjSeg = segmentSeparating.GetValueOrDefault();
				if (GeometryHelpers.TryGetLineIntersectionT(in seg.Point1, in seg.Point2, in adjSeg.Point1, in adjSeg.Point2, out var t1))
				{
					if ((adjSeg.Point2 - adjSeg.Point1).Dot(otherNodeLoc - nodeLoc) > 0f)
					{
						minT = Mathx.Max(minT, t1);
					}
					else
					{
						maxT = Mathx.Min(maxT, t1);
					}
				}
			}
			if (minT < maxT)
			{
				return new Segment((1f - minT) * seg.Point1 + minT * seg.Point2, (1f - maxT) * seg.Point1 + maxT * seg.Point2);
			}
			return null;
		}
		return null;
	}

	/// <summary>
	/// Returns the line segment separating the specified nodes.
	/// </summary>
	private Segment? GetSegmentSeparating(Vector2 nodeLoc, Vector2 otherNodeLoc)
	{
		float borderRadius = Rules.FactionBorderRadius;
		return new Circle(in nodeLoc, borderRadius).FindPerimeterIntersection(new Circle(in otherNodeLoc, borderRadius));
	}

	/// <summary>
	/// Returns an existing point that is close enough to the specified point that they should be unified together.
	/// </summary>
	private Vector2 UnifyPoint(Vector2 point, Dictionary<IntVector2, List<(Vector2 OldLoc, Vector2 NewLoc)>> unifierMap)
	{
		float tolerance = Rules.FactionBorderPointUnifyTolerance;
		float sqrTolerance = tolerance.Squared();
		IntVector2 key = new IntVector2((int)Mathx.Floor(point.X / tolerance), (int)Mathx.Floor(point.Y / tolerance));
		Vector2 closestNew = point;
		float closestSqrDist = sqrTolerance;
		for (int y = key.Y - 1; y <= key.Y + 1; y++)
		{
			for (int x = key.X - 1; x <= key.X + 1; x++)
			{
				if (!unifierMap.TryGetValue(new IntVector2(x, y), out List<(Vector2, Vector2)> existingList))
				{
					continue;
				}
				foreach (var item in existingList)
				{
					Vector2 existingOld = item.Item1;
					Vector2 existingNew = item.Item2;
					float sqrDist = existingOld.DistanceSquaredTo(in point);
					if (sqrDist < closestSqrDist)
					{
						closestNew = existingNew;
						closestSqrDist = sqrDist;
					}
				}
			}
		}
		_AddPoint(closestNew);
		return closestNew;
		void _AddPoint(Vector2 newLoc)
		{
			if (!unifierMap.TryGetValue(key, out List<(Vector2, Vector2)> list))
			{
				unifierMap.Add(key, list = new List<(Vector2, Vector2)>());
			}
			list.Add((point, newLoc));
		}
	}

	/// <summary>
	/// Returns a GeoTree containing all of the imaginary nodes that should "push" in the borders around all of the perimeter nodes.
	/// </summary>
	private GeoTree<object?, Vector2> GetImaginaryNodes()
	{
		Angle angleDelta = (float)Angle.ThreeSixty / 8f;
		float radius = Rules.FactionBorderImaginaryNodeDistance;
		GeoTree<object, Vector2> ret = new GeoTree<object, Vector2>();
		foreach (MapNode node in _nodes)
		{
			Vector2 realNodeLoc = node.Location;
			for (int i = 0; i < 8; i++)
			{
				Vector2 imaginaryNodeLoc = realNodeLoc + Vector2.FromAngle((float)i * (float)angleDelta) * radius;
				Circle search = new Circle(in imaginaryNodeLoc, radius);
				if (!_nodes.HasNodesWithin(search, (MapNode n) => n != node))
				{
					ret.Add(null, imaginaryNodeLoc);
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Called when a MapNode is added to the galaxy map.
	/// </summary>
	private void OnNodeAdded(object? sender, MapNode node)
	{
		_needsRefresh = true;
		node.Moved += OnNodeChanged;
		node.ControllingFactionChanged += OnNodeChanged;
	}

	/// <summary>
	/// Called when a MapNode is removed from the galaxy map.
	/// </summary>
	private void OnNodeRemoved(object? sender, MapNode node)
	{
		_needsRefresh = true;
		node.Moved -= OnNodeChanged;
		node.ControllingFactionChanged -= OnNodeChanged;
	}

	/// <summary>
	/// Called when a MapNode is changed such that it requires the faction borders to be refreshed.
	/// </summary>
	private void OnNodeChanged(object? sender, EventArgs e)
	{
		_needsRefresh = true;
	}
}
