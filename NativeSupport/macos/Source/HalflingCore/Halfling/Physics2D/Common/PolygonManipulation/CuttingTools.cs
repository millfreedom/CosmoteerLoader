using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Common.PolygonManipulation;

public static class CuttingTools
{
	/// <summary>
	/// Split a fixture into 2 vertice collections using the given entry and exit-point.
	/// </summary>
	/// <param name="fixture">The Fixture to split</param>
	/// <param name="entryPoint">The entry point - The start point</param>
	/// <param name="exitPoint">The exit point - The end point</param>
	/// <param name="first">The first collection of vertexes</param>
	/// <param name="second">The second collection of vertexes</param>
	public static void SplitShape(Fixture fixture, Vector2 entryPoint, Vector2 exitPoint, out Vertices first, out Vertices second)
	{
		Vector2 localEntryPoint = fixture.Body.GetLocalPoint(ref entryPoint);
		Vector2 localExitPoint = fixture.Body.GetLocalPoint(ref exitPoint);
		if (!(fixture.Shape is PolygonShape shape))
		{
			first = new Vertices();
			second = new Vertices();
			return;
		}
		foreach (Vector2 vertex in shape.Vertices)
		{
			if (vertex.Equals(localEntryPoint))
			{
				localEntryPoint -= new Vector2(0f, 1.1920929E-07f);
			}
			if (vertex.Equals(localExitPoint))
			{
				localExitPoint += new Vector2(0f, 1.1920929E-07f);
			}
		}
		Vertices vertices = new Vertices(shape.Vertices);
		Vertices[] newPolygon = new Vertices[2];
		for (int i = 0; i < newPolygon.Length; i++)
		{
			newPolygon[i] = new Vertices(vertices.Count);
		}
		int[] cutAdded = new int[2] { -1, -1 };
		int last = -1;
		for (int j = 0; j < vertices.Count; j++)
		{
			int n = ((!(Vector2.Dot(MathUtils.Cross(localExitPoint - localEntryPoint, 1f), vertices[j] - localEntryPoint) > 1.1920929E-07f)) ? 1 : 0);
			if (last != n)
			{
				if (last == 0)
				{
					cutAdded[0] = newPolygon[last].Count;
					newPolygon[last].Add(localExitPoint);
					newPolygon[last].Add(localEntryPoint);
				}
				if (last == 1)
				{
					cutAdded[last] = newPolygon[last].Count;
					newPolygon[last].Add(localEntryPoint);
					newPolygon[last].Add(localExitPoint);
				}
			}
			newPolygon[n].Add(vertices[j]);
			last = n;
		}
		if (cutAdded[0] == -1)
		{
			cutAdded[0] = newPolygon[0].Count;
			newPolygon[0].Add(localExitPoint);
			newPolygon[0].Add(localEntryPoint);
		}
		if (cutAdded[1] == -1)
		{
			cutAdded[1] = newPolygon[1].Count;
			newPolygon[1].Add(localEntryPoint);
			newPolygon[1].Add(localExitPoint);
		}
		for (int k = 0; k < 2; k++)
		{
			Vector2 offset = ((cutAdded[k] <= 0) ? (newPolygon[k][newPolygon[k].Count - 1] - newPolygon[k][0]) : (newPolygon[k][cutAdded[k] - 1] - newPolygon[k][cutAdded[k]]));
			offset = Vector2.Normalize(offset);
			if (!offset.IsValid())
			{
				offset = Vector2.One;
			}
			newPolygon[k][cutAdded[k]] += 1.1920929E-07f * offset;
			offset = ((cutAdded[k] >= newPolygon[k].Count - 2) ? (newPolygon[k][0] - newPolygon[k][newPolygon[k].Count - 1]) : (newPolygon[k][cutAdded[k] + 2] - newPolygon[k][cutAdded[k] + 1]));
			offset = Vector2.Normalize(offset);
			if (!offset.IsValid())
			{
				offset = Vector2.One;
			}
			newPolygon[k][cutAdded[k] + 1] += 1.1920929E-07f * offset;
		}
		first = newPolygon[0];
		second = newPolygon[1];
	}

	/// <summary>
	/// This is a high-level function to cuts fixtures inside the given world, using the start and end points.
	/// Note: We don't support cutting when the start or end is inside a shape.
	/// </summary>
	/// <param name="world">The world.</param>
	/// <param name="start">The startpoint.</param>
	/// <param name="end">The endpoint.</param>
	/// <returns>True if the cut was performed.</returns>
	public static bool Cut(World world, Vector2 start, Vector2 end)
	{
		List<Fixture> fixtures = new List<Fixture>();
		List<Vector2> entryPoints = new List<Vector2>();
		List<Vector2> exitPoints = new List<Vector2>();
		if (world.TestPoint(start) != null || world.TestPoint(end) != null)
		{
			return false;
		}
		world.RayCast((Fixture f, Vector2 p, Vector2 n, float fr) =>
		{
			fixtures.Add(f);
			entryPoints.Add(p);
			return 1f;
		}, start, end);
		world.RayCast((Fixture f, Vector2 p, Vector2 n, float fr) =>
		{
			exitPoints.Add(p);
			return 1f;
		}, end, start);
		if (entryPoints.Count + exitPoints.Count < 2)
		{
			return false;
		}
		for (int i = 0; i < fixtures.Count; i++)
		{
			if (fixtures[i].Shape.ShapeType == ShapeType.Polygon && fixtures[i].Body.BodyType != BodyType.Static)
			{
				SplitShape(fixtures[i], entryPoints[i], exitPoints[i], out Vertices first, out Vertices second);
				if (first.CheckPolygon() == PolygonError.NoError)
				{
					Body firstFixture = world.CreatePolygon(first, fixtures[i].Shape.Density, fixtures[i].Body.Position);
					firstFixture.Rotation = fixtures[i].Body.Rotation;
					firstFixture.LinearVelocity = fixtures[i].Body.LinearVelocity;
					firstFixture.AngularVelocity = fixtures[i].Body.AngularVelocity;
					firstFixture.BodyType = BodyType.Dynamic;
				}
				if (second.CheckPolygon() == PolygonError.NoError)
				{
					Body secondFixture = world.CreatePolygon(second, fixtures[i].Shape.Density, fixtures[i].Body.Position);
					secondFixture.Rotation = fixtures[i].Body.Rotation;
					secondFixture.LinearVelocity = fixtures[i].Body.LinearVelocity;
					secondFixture.AngularVelocity = fixtures[i].Body.AngularVelocity;
					secondFixture.BodyType = BodyType.Dynamic;
				}
				world.Remove(fixtures[i].Body);
			}
		}
		return true;
	}
}
