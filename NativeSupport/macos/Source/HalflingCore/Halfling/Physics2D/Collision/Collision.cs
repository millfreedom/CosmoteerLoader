using System.Collections.Generic;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision;

/// <summary>
/// Collision methods
/// </summary>
public static class Collision
{
	private static class EPCollider
	{
		/// <summary>
		/// This holds polygon B expressed in frame A.
		/// </summary>
		internal struct TempPolygon
		{
			public Vector2[] Vertices;

			public Vector2[] Normals;

			public int Count;

			internal TempPolygon(int maxPolygonVertices)
			{
				Vertices = new Vector2[maxPolygonVertices];
				Normals = new Vector2[maxPolygonVertices];
				Count = 0;
			}
		}

		public static void Collide(ref Manifold manifold, EdgeShape edgeA, ref Transform xfA, PolygonShape polygonB, ref Transform xfB)
		{
			TempPolygon tempPolygonB = new TempPolygon(8);
			Vector2 normal0 = default;
			Vector2 normal2 = default;
			Transform.Divide(ref xfB, ref xfA, out var xf);
			Vector2 centroidB = Transform.Multiply(polygonB.MassData.Centroid, ref xf);
			Vector2 v0 = edgeA.Vertex0;
			Vector2 v1 = edgeA._vertex1;
			Vector2 v2 = edgeA._vertex2;
			Vector2 v3 = edgeA.Vertex3;
			bool hasVertex0 = edgeA.HasVertex0;
			bool hasVertex3 = edgeA.HasVertex3;
			Vector2 edge1 = v2 - v1;
			edge1 = Vector2.Normalize(edge1);
			Vector2 normal3 = new Vector2(edge1.Y, 0f - edge1.X);
			float offset1 = Vector2.Dot(normal3, centroidB - v1);
			float offset2 = 0f;
			float offset3 = 0f;
			bool convex1 = false;
			bool convex2 = false;
			if (hasVertex0)
			{
				Vector2 edge2 = v1 - v0;
				edge2 = Vector2.Normalize(edge2);
				normal0 = new Vector2(edge2.Y, 0f - edge2.X);
				convex1 = MathUtils.Cross(ref edge2, ref edge1) >= 0f;
				offset2 = Vector2.Dot(normal0, centroidB - v0);
			}
			if (hasVertex3)
			{
				Vector2 edge3 = v3 - v2;
				edge3 = Vector2.Normalize(edge3);
				normal2 = new Vector2(edge3.Y, 0f - edge3.X);
				convex2 = MathUtils.Cross(ref edge1, ref edge3) > 0f;
				offset3 = Vector2.Dot(normal2, centroidB - v2);
			}
			bool front;
			Vector2 normal4;
			Vector2 lowerLimit;
			Vector2 upperLimit;
			if (hasVertex0 & hasVertex3)
			{
				if (convex1 & convex2)
				{
					front = offset2 >= 0f || offset1 >= 0f || offset3 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal0;
						upperLimit = normal2;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal3;
						upperLimit = -normal3;
					}
				}
				else if (convex1)
				{
					front = offset2 >= 0f || (offset1 >= 0f && offset3 >= 0f);
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal0;
						upperLimit = normal3;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal2;
						upperLimit = -normal3;
					}
				}
				else if (convex2)
				{
					front = offset3 >= 0f || (offset2 >= 0f && offset1 >= 0f);
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal3;
						upperLimit = normal2;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal3;
						upperLimit = -normal0;
					}
				}
				else
				{
					front = offset2 >= 0f && offset1 >= 0f && offset3 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal3;
						upperLimit = normal3;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal2;
						upperLimit = -normal0;
					}
				}
			}
			else if (hasVertex0)
			{
				if (convex1)
				{
					front = offset2 >= 0f || offset1 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal0;
						upperLimit = -normal3;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = normal3;
						upperLimit = -normal3;
					}
				}
				else
				{
					front = offset2 >= 0f && offset1 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = normal3;
						upperLimit = -normal3;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = normal3;
						upperLimit = -normal0;
					}
				}
			}
			else if (hasVertex3)
			{
				if (convex2)
				{
					front = offset1 >= 0f || offset3 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = -normal3;
						upperLimit = normal2;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal3;
						upperLimit = normal3;
					}
				}
				else
				{
					front = offset1 >= 0f && offset3 >= 0f;
					if (front)
					{
						normal4 = normal3;
						lowerLimit = -normal3;
						upperLimit = normal3;
					}
					else
					{
						normal4 = -normal3;
						lowerLimit = -normal2;
						upperLimit = normal3;
					}
				}
			}
			else
			{
				front = offset1 >= 0f;
				if (front)
				{
					normal4 = normal3;
					lowerLimit = -normal3;
					upperLimit = -normal3;
				}
				else
				{
					normal4 = -normal3;
					lowerLimit = normal3;
					upperLimit = normal3;
				}
			}
			tempPolygonB.Count = polygonB.Vertices.Count;
			for (int i = 0; i < polygonB.Vertices.Count; i++)
			{
				tempPolygonB.Vertices[i] = Transform.Multiply(polygonB.Vertices[i], ref xf);
				tempPolygonB.Normals[i] = Complex.Multiply(polygonB.Normals[i], ref xf.q);
			}
			float radius = 2f * Settings.PolygonRadius;
			manifold.PointCount = 0;
			EPAxis edgeAxis = ComputeEdgeSeparation(ref tempPolygonB, ref normal4, ref v1, front);
			if (edgeAxis.Type == EPAxisType.Unknown || edgeAxis.Separation > radius)
			{
				return;
			}
			EPAxis polygonAxis = ComputePolygonSeparation(ref tempPolygonB, ref normal4, ref v1, ref v2, ref lowerLimit, ref upperLimit, radius);
			if (polygonAxis.Type != EPAxisType.Unknown && polygonAxis.Separation > radius)
			{
				return;
			}
			EPAxis primaryAxis;
			if (polygonAxis.Type != EPAxisType.Unknown)
			{
				primaryAxis = ((!(polygonAxis.Separation > 0.98f * edgeAxis.Separation + 0.001f)) ? edgeAxis : polygonAxis);
			}
			else
			{
				primaryAxis = edgeAxis;
			}
			FixedArray2<ClipVertex> ie = default;
			ReferenceFace rf = default;
			if (primaryAxis.Type == EPAxisType.EdgeA)
			{
				manifold.Type = ManifoldType.FaceA;
				int bestIndex = 0;
				float bestValue = Vector2.Dot(normal4, tempPolygonB.Normals[0]);
				for (int j = 1; j < tempPolygonB.Count; j++)
				{
					float value = Vector2.Dot(normal4, tempPolygonB.Normals[j]);
					if (value < bestValue)
					{
						bestValue = value;
						bestIndex = j;
					}
				}
				int i2 = bestIndex;
				int i3 = ((i2 + 1 < tempPolygonB.Count) ? (i2 + 1) : 0);
				ClipVertex c0 = ie[0];
				c0.V = tempPolygonB.Vertices[i2];
				c0.ID.Features.IndexA = 0;
				c0.ID.Features.IndexB = (byte)i2;
				c0.ID.Features.TypeA = 1;
				c0.ID.Features.TypeB = 0;
				ie[0] = c0;
				ClipVertex c1 = ie[1];
				c1.V = tempPolygonB.Vertices[i3];
				c1.ID.Features.IndexA = 0;
				c1.ID.Features.IndexB = (byte)i3;
				c1.ID.Features.TypeA = 1;
				c1.ID.Features.TypeB = 0;
				ie[1] = c1;
				if (front)
				{
					rf.i1 = 0;
					rf.i2 = 1;
					rf.v1 = v1;
					rf.v2 = v2;
					rf.normal = normal3;
				}
				else
				{
					rf.i1 = 1;
					rf.i2 = 0;
					rf.v1 = v2;
					rf.v2 = v1;
					rf.normal = -normal3;
				}
			}
			else
			{
				manifold.Type = ManifoldType.FaceB;
				ClipVertex c2 = ie[0];
				c2.V = v1;
				c2.ID.Features.IndexA = 0;
				c2.ID.Features.IndexB = (byte)primaryAxis.Index;
				c2.ID.Features.TypeA = 0;
				c2.ID.Features.TypeB = 1;
				ie[0] = c2;
				ClipVertex c3 = ie[1];
				c3.V = v2;
				c3.ID.Features.IndexA = 0;
				c3.ID.Features.IndexB = (byte)primaryAxis.Index;
				c3.ID.Features.TypeA = 0;
				c3.ID.Features.TypeB = 1;
				ie[1] = c3;
				rf.i1 = primaryAxis.Index;
				rf.i2 = ((rf.i1 + 1 < tempPolygonB.Count) ? (rf.i1 + 1) : 0);
				rf.v1 = tempPolygonB.Vertices[rf.i1];
				rf.v2 = tempPolygonB.Vertices[rf.i2];
				rf.normal = tempPolygonB.Normals[rf.i1];
			}
			rf.sideNormal1 = new Vector2(rf.normal.Y, 0f - rf.normal.X);
			rf.sideNormal2 = -rf.sideNormal1;
			rf.sideOffset1 = Vector2.Dot(rf.sideNormal1, rf.v1);
			rf.sideOffset2 = Vector2.Dot(rf.sideNormal2, rf.v2);
			int np = ClipSegmentToLine(out var clipPoints1, ref ie, rf.sideNormal1, rf.sideOffset1, rf.i1);
			if (np < 2)
			{
				return;
			}
			np = ClipSegmentToLine(out var clipPoints2, ref clipPoints1, rf.sideNormal2, rf.sideOffset2, rf.i2);
			if (np < 2)
			{
				return;
			}
			if (primaryAxis.Type == EPAxisType.EdgeA)
			{
				manifold.LocalNormal = rf.normal;
				manifold.LocalPoint = rf.v1;
			}
			else
			{
				manifold.LocalNormal = polygonB.Normals[rf.i1];
				manifold.LocalPoint = polygonB.Vertices[rf.i1];
			}
			int pointCount = 0;
			for (int k = 0; k < 2; k++)
			{
				float separation = Vector2.Dot(rf.normal, clipPoints2[k].V - rf.v1);
				if (separation <= radius)
				{
					ManifoldPoint cp = manifold.Points[pointCount];
					if (primaryAxis.Type == EPAxisType.EdgeA)
					{
						Transform.Divide(clipPoints2[k].V, ref xf, out cp.LocalPoint);
						cp.Id = clipPoints2[k].ID;
					}
					else
					{
						cp.LocalPoint = clipPoints2[k].V;
						cp.Id.Features.TypeA = clipPoints2[k].ID.Features.TypeB;
						cp.Id.Features.TypeB = clipPoints2[k].ID.Features.TypeA;
						cp.Id.Features.IndexA = clipPoints2[k].ID.Features.IndexB;
						cp.Id.Features.IndexB = clipPoints2[k].ID.Features.IndexA;
					}
					manifold.Points[pointCount] = cp;
					pointCount++;
				}
			}
			manifold.PointCount = pointCount;
		}

		private static EPAxis ComputeEdgeSeparation(ref TempPolygon polygonB, ref Vector2 normal, ref Vector2 v1, bool front)
		{
			EPAxis axis = default;
			axis.Type = EPAxisType.EdgeA;
			axis.Index = ((!front) ? 1 : 0);
			axis.Separation = float.MaxValue;
			for (int i = 0; i < polygonB.Count; i++)
			{
				float s = Vector2.Dot(normal, polygonB.Vertices[i] - v1);
				if (s < axis.Separation)
				{
					axis.Separation = s;
				}
			}
			return axis;
		}

		private static EPAxis ComputePolygonSeparation(ref TempPolygon polygonB, ref Vector2 normal, ref Vector2 v1, ref Vector2 v2, ref Vector2 lowerLimit, ref Vector2 upperLimit, float radius)
		{
			EPAxis axis = default;
			axis.Type = EPAxisType.Unknown;
			axis.Index = -1;
			axis.Separation = float.MinValue;
			Vector2 perp = new Vector2(0f - normal.Y, normal.X);
			for (int i = 0; i < polygonB.Count; i++)
			{
				Vector2 n = -polygonB.Normals[i];
				float s1 = Vector2.Dot(n, polygonB.Vertices[i] - v1);
				float s2 = Vector2.Dot(n, polygonB.Vertices[i] - v2);
				float s3 = Mathx.Min(s1, s2);
				if (s3 > radius)
				{
					axis.Type = EPAxisType.EdgeB;
					axis.Index = i;
					axis.Separation = s3;
					return axis;
				}
				if (Vector2.Dot(n, perp) >= 0f)
				{
					if (Vector2.Dot(n - upperLimit, normal) < 0f - Settings.AngularSlop)
					{
						continue;
					}
				}
				else if (Vector2.Dot(n - lowerLimit, normal) < 0f - Settings.AngularSlop)
				{
					continue;
				}
				if (s3 > axis.Separation)
				{
					axis.Type = EPAxisType.EdgeB;
					axis.Index = i;
					axis.Separation = s3;
				}
			}
			return axis;
		}
	}

	/// <summary>
	/// Test overlap between the two shapes.
	/// </summary>
	/// <param name="shapeA">The first shape.</param>
	/// <param name="indexA">The index for the first shape.</param>
	/// <param name="shapeB">The second shape.</param>
	/// <param name="indexB">The index for the second shape.</param>
	/// <param name="xfA">The transform for the first shape.</param>
	/// <param name="xfB">The transform for the seconds shape.</param>
	/// <returns></returns>
	public static bool TestOverlap(Shape shapeA, int indexA, Shape shapeB, int indexB, ref Transform xfA, ref Transform xfB)
	{
		DistanceInput _input = default;
		_input.ProxyA.Reset(shapeA, indexA);
		_input.ProxyB.Reset(shapeB, indexB);
		_input.TransformA = xfA;
		_input.TransformB = xfB;
		_input.UseRadii = true;
		Distance.ComputeDistance(out var output, out var _, _input);
		return output.Distance < 1.1920929E-06f;
	}

	public static void GetPointStates(out FixedArray2<PointState> state1, out FixedArray2<PointState> state2, ref Manifold manifold1, ref Manifold manifold2)
	{
		state1 = default;
		state2 = default;
		for (int i = 0; i < manifold1.PointCount; i++)
		{
			ContactID id = manifold1.Points[i].Id;
			state1[i] = PointState.Remove;
			for (int j = 0; j < manifold2.PointCount; j++)
			{
				if (manifold2.Points[j].Id.Key == id.Key)
				{
					state1[i] = PointState.Persist;
					break;
				}
			}
		}
		for (int k = 0; k < manifold2.PointCount; k++)
		{
			ContactID id2 = manifold2.Points[k].Id;
			state2[k] = PointState.Add;
			for (int l = 0; l < manifold1.PointCount; l++)
			{
				if (manifold1.Points[l].Id.Key == id2.Key)
				{
					state2[k] = PointState.Persist;
					break;
				}
			}
		}
	}

	/// <summary>
	/// Compute the collision manifold between two circles.
	/// </summary>
	public static void CollideCircles(ref Manifold manifold, CircleShape circleA, ref Transform xfA, CircleShape circleB, ref Transform xfB)
	{
		manifold.PointCount = 0;
		Vector2 pA = Transform.Multiply(ref circleA._position, ref xfA);
		Vector2 pB = Transform.Multiply(ref circleB._position, ref xfB);
		Vector2 d = pB - pA;
		float distSqr = Vector2.Dot(d, d);
		float radius = circleA.Radius + circleB.Radius;
		if (!(distSqr > radius * radius))
		{
			manifold.Type = ManifoldType.Circles;
			manifold.LocalPoint = circleA.Position;
			manifold.LocalNormal = Vector2.Zero;
			manifold.PointCount = 1;
			ManifoldPoint p0 = manifold.Points[0];
			p0.LocalPoint = circleB.Position;
			p0.Id.Key = 0u;
			manifold.Points[0] = p0;
		}
	}

	/// <summary>
	/// Compute the collision manifold between a polygon and a circle.
	/// </summary>
	/// <param name="manifold">The manifold.</param>
	/// <param name="polygonA">The polygon A.</param>
	/// <param name="xfA">The transform of A.</param>
	/// <param name="circleB">The circle B.</param>
	/// <param name="xfB">The transform of B.</param>
	public static void CollidePolygonAndCircle(ref Manifold manifold, PolygonShape polygonA, ref Transform xfA, CircleShape circleB, ref Transform xfB)
	{
		manifold.PointCount = 0;
		Vector2 c = Transform.Multiply(ref circleB._position, ref xfB);
		Vector2 cLocal = Transform.Divide(ref c, ref xfA);
		int normalIndex = 0;
		float separation = float.MinValue;
		float radius = polygonA.Radius + circleB.Radius;
		int vertexCount = polygonA.Vertices.Count;
		for (int i = 0; i < vertexCount; i++)
		{
			Vector2 value1 = polygonA.Normals[i];
			Vector2 value2 = cLocal - polygonA.Vertices[i];
			float s = value1.X * value2.X + value1.Y * value2.Y;
			if (s > radius)
			{
				return;
			}
			if (s > separation)
			{
				separation = s;
				normalIndex = i;
			}
		}
		int vertIndex1 = normalIndex;
		int vertIndex2 = ((vertIndex1 + 1 < vertexCount) ? (vertIndex1 + 1) : 0);
		Vector2 v1 = polygonA.Vertices[vertIndex1];
		Vector2 v2 = polygonA.Vertices[vertIndex2];
		if (separation < 1.1920929E-07f)
		{
			manifold.PointCount = 1;
			manifold.Type = ManifoldType.FaceA;
			manifold.LocalNormal = polygonA.Normals[normalIndex];
			manifold.LocalPoint = 0.5f * (v1 + v2);
			ManifoldPoint p0 = manifold.Points[0];
			p0.LocalPoint = circleB.Position;
			p0.Id.Key = 0u;
			manifold.Points[0] = p0;
			return;
		}
		float u1 = (cLocal.X - v1.X) * (v2.X - v1.X) + (cLocal.Y - v1.Y) * (v2.Y - v1.Y);
		float u2 = (cLocal.X - v2.X) * (v1.X - v2.X) + (cLocal.Y - v2.Y) * (v1.Y - v2.Y);
		if (u1 <= 0f)
		{
			float r = (cLocal.X - v1.X) * (cLocal.X - v1.X) + (cLocal.Y - v1.Y) * (cLocal.Y - v1.Y);
			if (!(r > radius * radius))
			{
				manifold.PointCount = 1;
				manifold.Type = ManifoldType.FaceA;
				manifold.LocalNormal = cLocal - v1;
				float factor = 1f / Mathx.Sqrt(manifold.LocalNormal.X * manifold.LocalNormal.X + manifold.LocalNormal.Y * manifold.LocalNormal.Y);
				manifold.LocalNormal.X = manifold.LocalNormal.X * factor;
				manifold.LocalNormal.Y = manifold.LocalNormal.Y * factor;
				manifold.LocalPoint = v1;
				ManifoldPoint p0b = manifold.Points[0];
				p0b.LocalPoint = circleB.Position;
				p0b.Id.Key = 0u;
				manifold.Points[0] = p0b;
			}
		}
		else if (u2 <= 0f)
		{
			float r2 = (cLocal.X - v2.X) * (cLocal.X - v2.X) + (cLocal.Y - v2.Y) * (cLocal.Y - v2.Y);
			if (!(r2 > radius * radius))
			{
				manifold.PointCount = 1;
				manifold.Type = ManifoldType.FaceA;
				manifold.LocalNormal = cLocal - v2;
				float factor2 = 1f / Mathx.Sqrt(manifold.LocalNormal.X * manifold.LocalNormal.X + manifold.LocalNormal.Y * manifold.LocalNormal.Y);
				manifold.LocalNormal.X = manifold.LocalNormal.X * factor2;
				manifold.LocalNormal.Y = manifold.LocalNormal.Y * factor2;
				manifold.LocalPoint = v2;
				ManifoldPoint p0c = manifold.Points[0];
				p0c.LocalPoint = circleB.Position;
				p0c.Id.Key = 0u;
				manifold.Points[0] = p0c;
			}
		}
		else
		{
			Vector2 faceCenter = 0.5f * (v1 + v2);
			Vector2 value3 = cLocal - faceCenter;
			Vector2 value4 = polygonA.Normals[vertIndex1];
			float separation2 = value3.X * value4.X + value3.Y * value4.Y;
			if (!(separation2 > radius))
			{
				manifold.PointCount = 1;
				manifold.Type = ManifoldType.FaceA;
				manifold.LocalNormal = polygonA.Normals[vertIndex1];
				manifold.LocalPoint = faceCenter;
				ManifoldPoint p0d = manifold.Points[0];
				p0d.LocalPoint = circleB.Position;
				p0d.Id.Key = 0u;
				manifold.Points[0] = p0d;
			}
		}
	}

	/// <summary>
	/// Compute the collision manifold between two polygons.
	/// </summary>
	/// <param name="manifold">The manifold.</param>
	/// <param name="polyA">The poly A.</param>
	/// <param name="transformA">The transform A.</param>
	/// <param name="polyB">The poly B.</param>
	/// <param name="transformB">The transform B.</param>
	public static void CollidePolygons(ref Manifold manifold, PolygonShape polyA, ref Transform transformA, PolygonShape polyB, ref Transform transformB)
	{
		manifold.PointCount = 0;
		float totalRadius = polyA.Radius + polyB.Radius;
		int edgeA = 0;
		float separationA = FindMaxSeparation(out edgeA, polyA, ref transformA, polyB, ref transformB);
		if (separationA > totalRadius)
		{
			return;
		}
		int edgeB = 0;
		float separationB = FindMaxSeparation(out edgeB, polyB, ref transformB, polyA, ref transformA);
		if (separationB > totalRadius)
		{
			return;
		}
		PolygonShape poly1;
		PolygonShape poly2;
		Transform xf1;
		Transform xf2;
		int edge1;
		bool flip;
		if (separationB > 0.98f * separationA + 0.001f)
		{
			poly1 = polyB;
			poly2 = polyA;
			xf1 = transformB;
			xf2 = transformA;
			edge1 = edgeB;
			manifold.Type = ManifoldType.FaceB;
			flip = true;
		}
		else
		{
			poly1 = polyA;
			poly2 = polyB;
			xf1 = transformA;
			xf2 = transformB;
			edge1 = edgeA;
			manifold.Type = ManifoldType.FaceA;
			flip = false;
		}
		FindIncidentEdge(out var incidentEdge, poly1, ref xf1, edge1, poly2, ref xf2);
		int count1 = poly1.Vertices.Count;
		int iv1 = edge1;
		int iv2 = ((edge1 + 1 < count1) ? (edge1 + 1) : 0);
		Vector2 v11 = poly1.Vertices[iv1];
		Vector2 v12 = poly1.Vertices[iv2];
		Vector2 localTangent = v12 - v11;
		localTangent = Vector2.Normalize(localTangent);
		Vector2 localNormal = new Vector2(localTangent.Y, 0f - localTangent.X);
		Vector2 planePoint = 0.5f * (v11 + v12);
		Vector2 tangent = Complex.Multiply(ref localTangent, ref xf1.q);
		float normalx = tangent.Y;
		float normaly = 0f - tangent.X;
		v11 = Transform.Multiply(ref v11, ref xf1);
		v12 = Transform.Multiply(ref v12, ref xf1);
		float frontOffset = normalx * v11.X + normaly * v11.Y;
		float sideOffset1 = 0f - (tangent.X * v11.X + tangent.Y * v11.Y) + totalRadius;
		float sideOffset2 = tangent.X * v12.X + tangent.Y * v12.Y + totalRadius;
		int np = ClipSegmentToLine(out var clipPoints1, ref incidentEdge, -tangent, sideOffset1, iv1);
		if (np < 2)
		{
			return;
		}
		np = ClipSegmentToLine(out var clipPoints2, ref clipPoints1, tangent, sideOffset2, iv2);
		if (np < 2)
		{
			return;
		}
		manifold.LocalNormal = localNormal;
		manifold.LocalPoint = planePoint;
		int pointCount = 0;
		for (int i = 0; i < 2; i++)
		{
			Vector2 value = clipPoints2[i].V;
			float separation = normalx * value.X + normaly * value.Y - frontOffset;
			if (separation <= totalRadius)
			{
				ManifoldPoint cp = manifold.Points[pointCount];
				Transform.Divide(clipPoints2[i].V, ref xf2, out cp.LocalPoint);
				cp.Id = clipPoints2[i].ID;
				if (flip)
				{
					ContactFeature cf = cp.Id.Features;
					cp.Id.Features.IndexA = cf.IndexB;
					cp.Id.Features.IndexB = cf.IndexA;
					cp.Id.Features.TypeA = cf.TypeB;
					cp.Id.Features.TypeB = cf.TypeA;
				}
				manifold.Points[pointCount] = cp;
				pointCount++;
			}
		}
		manifold.PointCount = pointCount;
	}

	/// <summary>
	/// Compute contact points for edge versus circle.
	/// This accounts for edge connectivity.
	/// </summary>
	/// <param name="manifold">The manifold.</param>
	/// <param name="edgeA">The edge A.</param>
	/// <param name="transformA">The transform A.</param>
	/// <param name="circleB">The circle B.</param>
	/// <param name="transformB">The transform B.</param>
	public static void CollideEdgeAndCircle(ref Manifold manifold, EdgeShape edgeA, ref Transform transformA, CircleShape circleB, ref Transform transformB)
	{
		manifold.PointCount = 0;
		Vector2 Q = Transform.Divide(Transform.Multiply(ref circleB._position, ref transformB), ref transformA);
		Vector2 A = edgeA.Vertex1;
		Vector2 B = edgeA.Vertex2;
		Vector2 e = B - A;
		float u = Vector2.Dot(e, B - Q);
		float v = Vector2.Dot(e, Q - A);
		float radius = edgeA.Radius + circleB.Radius;
		ContactFeature cf = default;
		cf.IndexB = 0;
		cf.TypeB = 0;
		Vector2 P;
		Vector2 d;
		if (v <= 0f)
		{
			P = A;
			d = Q - P;
			float dd = Vector2.Dot(d, d);
			if (dd > radius * radius)
			{
				return;
			}
			if (edgeA.HasVertex0)
			{
				Vector2 A2 = edgeA.Vertex0;
				Vector2 B2 = A;
				Vector2 e2 = B2 - A2;
				float u2 = Vector2.Dot(e2, B2 - Q);
				if (u2 > 0f)
				{
					return;
				}
			}
			cf.IndexA = 0;
			cf.TypeA = 0;
			manifold.PointCount = 1;
			manifold.Type = ManifoldType.Circles;
			manifold.LocalNormal = Vector2.Zero;
			manifold.LocalPoint = P;
			ManifoldPoint mp = new ManifoldPoint
			{
				Id = 
				{
					Key = 0u,
					Features = cf
				},
				LocalPoint = circleB.Position
			};
			manifold.Points[0] = mp;
			return;
		}
		if (u <= 0f)
		{
			P = B;
			d = Q - P;
			float dd2 = Vector2.Dot(d, d);
			if (dd2 > radius * radius)
			{
				return;
			}
			if (edgeA.HasVertex3)
			{
				Vector2 B3 = edgeA.Vertex3;
				Vector2 A3 = B;
				Vector2 e3 = B3 - A3;
				float v2 = Vector2.Dot(e3, Q - A3);
				if (v2 > 0f)
				{
					return;
				}
			}
			cf.IndexA = 1;
			cf.TypeA = 0;
			manifold.PointCount = 1;
			manifold.Type = ManifoldType.Circles;
			manifold.LocalNormal = Vector2.Zero;
			manifold.LocalPoint = P;
			ManifoldPoint mp2 = new ManifoldPoint
			{
				Id = 
				{
					Key = 0u,
					Features = cf
				},
				LocalPoint = circleB.Position
			};
			manifold.Points[0] = mp2;
			return;
		}
		float den = Vector2.Dot(e, e);
		P = 1f / den * (u * A + v * B);
		d = Q - P;
		float dd3 = Vector2.Dot(d, d);
		if (!(dd3 > radius * radius))
		{
			Vector2 n = new Vector2(0f - e.Y, e.X);
			if (Vector2.Dot(n, Q - A) < 0f)
			{
				n = new Vector2(0f - n.X, 0f - n.Y);
			}
			n = Vector2.Normalize(n);
			cf.IndexA = 0;
			cf.TypeA = 1;
			manifold.PointCount = 1;
			manifold.Type = ManifoldType.FaceA;
			manifold.LocalNormal = n;
			manifold.LocalPoint = A;
			ManifoldPoint mp3 = new ManifoldPoint
			{
				Id = 
				{
					Key = 0u,
					Features = cf
				},
				LocalPoint = circleB.Position
			};
			manifold.Points[0] = mp3;
		}
	}

	/// <summary>
	/// Collides and edge and a polygon, taking into account edge adjacency.
	/// </summary>
	/// <param name="manifold">The manifold.</param>
	/// <param name="edgeA">The edge A.</param>
	/// <param name="xfA">The xf A.</param>
	/// <param name="polygonB">The polygon B.</param>
	/// <param name="xfB">The xf B.</param>
	public static void CollideEdgeAndPolygon(ref Manifold manifold, EdgeShape edgeA, ref Transform xfA, PolygonShape polygonB, ref Transform xfB)
	{
		EPCollider.Collide(ref manifold, edgeA, ref xfA, polygonB, ref xfB);
	}

	/// <summary>
	/// Clipping for contact manifolds.
	/// </summary>
	/// <param name="vOut">The v out.</param>
	/// <param name="vIn">The v in.</param>
	/// <param name="normal">The normal.</param>
	/// <param name="offset">The offset.</param>
	/// <param name="vertexIndexA">The vertex index A.</param>
	/// <returns></returns>
	private static int ClipSegmentToLine(out FixedArray2<ClipVertex> vOut, ref FixedArray2<ClipVertex> vIn, Vector2 normal, float offset, int vertexIndexA)
	{
		vOut = default;
		ClipVertex v0 = vIn[0];
		ClipVertex v1 = vIn[1];
		int numOut = 0;
		float distance0 = normal.X * v0.V.X + normal.Y * v0.V.Y - offset;
		float distance1 = normal.X * v1.V.X + normal.Y * v1.V.Y - offset;
		if (distance0 <= 0f)
		{
			vOut[numOut++] = v0;
		}
		if (distance1 <= 0f)
		{
			vOut[numOut++] = v1;
		}
		if (distance0 * distance1 < 0f)
		{
			float interp = distance0 / (distance0 - distance1);
			ClipVertex cv = vOut[numOut];
			cv.V.X = v0.V.X + interp * (v1.V.X - v0.V.X);
			cv.V.Y = v0.V.Y + interp * (v1.V.Y - v0.V.Y);
			cv.ID.Features.IndexA = (byte)vertexIndexA;
			cv.ID.Features.IndexB = v0.ID.Features.IndexB;
			cv.ID.Features.TypeA = 0;
			cv.ID.Features.TypeB = 1;
			vOut[numOut] = cv;
			numOut++;
		}
		return numOut;
	}

	/// <summary>
	/// Find the separation between poly1 and poly2 for a give edge normal on poly1.
	/// </summary>
	/// <param name="poly1">The poly1.</param>
	/// <param name="edge1">The edge1.</param>
	/// <param name="poly2">The poly2.</param>
	/// <returns></returns>
	private static float EdgeSeparation(PolygonShape poly1, ref Transform xf1To2, int edge1, PolygonShape poly2)
	{
		List<Vector2> vertices1 = poly1.Vertices;
		List<Vector2> normals1 = poly1.Normals;
		int count2 = poly2.Vertices.Count;
		List<Vector2> vertices2 = poly2.Vertices;
		Vector2 normal1 = Complex.Multiply(normals1[edge1], ref xf1To2.q);
		int index = 0;
		float minDot = float.MaxValue;
		for (int i = 0; i < count2; i++)
		{
			float dot = MathUtils.Dot(vertices2[i], ref normal1);
			if (dot < minDot)
			{
				minDot = dot;
				index = i;
			}
		}
		Vector2 v1 = Transform.Multiply(vertices1[edge1], ref xf1To2);
		Vector2 v2 = vertices2[index];
		return MathUtils.Dot(v2 - v1, ref normal1);
	}

	/// <summary>
	/// Find the max separation between poly1 and poly2 using edge normals from poly1.
	/// </summary>
	/// <param name="edgeIndex">Index of the edge.</param>
	/// <param name="poly1">The poly1.</param>
	/// <param name="xf1">The XF1.</param>
	/// <param name="poly2">The poly2.</param>
	/// <param name="xf2">The XF2.</param>
	/// <returns></returns>
	private static float FindMaxSeparation(out int edgeIndex, PolygonShape poly1, ref Transform xf1, PolygonShape poly2, ref Transform xf2)
	{
		int count1 = poly1.Vertices.Count;
		List<Vector2> normals1 = poly1.Normals;
		Transform xf1To2 = Transform.Divide(ref xf1, ref xf2);
		Vector2 c2local = Transform.Divide(poly2.MassData.Centroid, ref xf1To2);
		Vector2 dLocal1 = c2local - poly1.MassData.Centroid;
		int edge = 0;
		float maxDot = float.MinValue;
		for (int i = 0; i < count1; i++)
		{
			float dot = MathUtils.Dot(normals1[i], ref dLocal1);
			if (dot > maxDot)
			{
				maxDot = dot;
				edge = i;
			}
		}
		float s = EdgeSeparation(poly1, ref xf1To2, edge, poly2);
		int prevEdge = ((edge - 1 >= 0) ? (edge - 1) : (count1 - 1));
		float sPrev = EdgeSeparation(poly1, ref xf1To2, prevEdge, poly2);
		int nextEdge = ((edge + 1 < count1) ? (edge + 1) : 0);
		float sNext = EdgeSeparation(poly1, ref xf1To2, nextEdge, poly2);
		int increment;
		int bestEdge;
		float bestSeparation;
		if (sPrev > s && sPrev > sNext)
		{
			increment = -1;
			bestEdge = prevEdge;
			bestSeparation = sPrev;
		}
		else
		{
			if (!(sNext > s))
			{
				edgeIndex = edge;
				return s;
			}
			increment = 1;
			bestEdge = nextEdge;
			bestSeparation = sNext;
		}
		while (true)
		{
			if (increment != -1)
			{
				edge = ((bestEdge + 1 < count1) ? (bestEdge + 1) : 0);
			}
			else
			{
				edge = ((bestEdge - 1 >= 0) ? (bestEdge - 1) : (count1 - 1));
			}
			s = EdgeSeparation(poly1, ref xf1To2, edge, poly2);
			if (!(s > bestSeparation))
			{
				break;
			}
			bestEdge = edge;
			bestSeparation = s;
		}
		edgeIndex = bestEdge;
		return bestSeparation;
	}

	private static void FindIncidentEdge(out FixedArray2<ClipVertex> c, PolygonShape poly1, ref Transform xf1, int edge1, PolygonShape poly2, ref Transform xf2)
	{
		c = default;
		Vertices normals1 = poly1.Normals;
		int count2 = poly2.Vertices.Count;
		Vertices vertices2 = poly2.Vertices;
		Vertices normals2 = poly2.Normals;
		Vector2 normal1 = Complex.Divide(Complex.Multiply(normals1[edge1], ref xf1.q), ref xf2.q);
		int index = 0;
		float minDot = float.MaxValue;
		for (int i = 0; i < count2; i++)
		{
			float dot = Vector2.Dot(normal1, normals2[i]);
			if (dot < minDot)
			{
				minDot = dot;
				index = i;
			}
		}
		int i2 = index;
		int i3 = ((i2 + 1 < count2) ? (i2 + 1) : 0);
		ClipVertex cv0 = c[0];
		cv0.V = Transform.Multiply(vertices2[i2], ref xf2);
		cv0.ID.Features.IndexA = (byte)edge1;
		cv0.ID.Features.IndexB = (byte)i2;
		cv0.ID.Features.TypeA = 1;
		cv0.ID.Features.TypeB = 0;
		c[0] = cv0;
		ClipVertex cv1 = c[1];
		cv1.V = Transform.Multiply(vertices2[i3], ref xf2);
		cv1.ID.Features.IndexA = (byte)edge1;
		cv1.ID.Features.IndexB = (byte)i3;
		cv1.ID.Features.TypeA = 1;
		cv1.ID.Features.TypeB = 0;
		c[1] = cv1;
	}
}
