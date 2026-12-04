using System;
using System.Collections.Generic;
using Halfling.Physics2D.Common.ConvexHull;

namespace Halfling.Physics2D.Common.Decomposition;

public static class Triangulate
{
	/// <param name="skipSanityChecks">
	/// Set this to true to skip sanity checks in the engine. This will speed up the
	/// tools by removing the overhead of the checks, but you will need to handle checks
	/// yourself where it is needed.
	/// </param>
	public static List<Vertices> ConvexPartition(Vertices vertices, TriangulationAlgorithm algorithm, bool discardAndFixInvalid = true, float tolerance = 0.001f, bool skipSanityChecks = false)
	{
		if (vertices.Count <= 3)
		{
			return new List<Vertices> { vertices };
		}
		List<Vertices> results;
		switch (algorithm)
		{
		case TriangulationAlgorithm.Earclip:
			if (!skipSanityChecks && vertices.IsCounterClockWise())
			{
				Vertices temp3 = new Vertices(vertices);
				temp3.Reverse();
				vertices = temp3;
			}
			results = EarclipDecomposer.ConvexPartition(vertices, tolerance);
			break;
		case TriangulationAlgorithm.Bayazit:
			if (!skipSanityChecks && !vertices.IsCounterClockWise())
			{
				Vertices temp2 = new Vertices(vertices);
				temp2.Reverse();
				vertices = temp2;
			}
			results = BayazitDecomposer.ConvexPartition(vertices);
			break;
		case TriangulationAlgorithm.Flipcode:
			if (!skipSanityChecks && !vertices.IsCounterClockWise())
			{
				Vertices temp = new Vertices(vertices);
				temp.Reverse();
				vertices = temp;
			}
			results = FlipcodeDecomposer.ConvexPartition(vertices);
			break;
		case TriangulationAlgorithm.Seidel:
			results = SeidelDecomposer.ConvexPartition(vertices, tolerance);
			break;
		case TriangulationAlgorithm.SeidelTrapezoids:
			results = SeidelDecomposer.ConvexPartitionTrapezoid(vertices, tolerance);
			break;
		case TriangulationAlgorithm.Delauny:
			results = CDTDecomposer.ConvexPartition(vertices);
			break;
		default:
			throw new ArgumentOutOfRangeException("algorithm");
		}
		if (discardAndFixInvalid)
		{
			for (int i = results.Count - 1; i >= 0; i--)
			{
				Vertices polygon = results[i];
				if (!ValidatePolygon(polygon))
				{
					results.RemoveAt(i);
				}
			}
		}
		return results;
	}

	private static bool ValidatePolygon(Vertices polygon)
	{
		PolygonError errorCode = polygon.CheckPolygon();
		switch (errorCode)
		{
		case PolygonError.InvalidAmountOfVertices:
		case PolygonError.NotSimple:
		case PolygonError.AreaTooSmall:
		case PolygonError.SideTooSmall:
			return false;
		case PolygonError.NotCounterClockWise:
			polygon.Reverse();
			break;
		}
		if (errorCode == PolygonError.NotConvex)
		{
			polygon = GiftWrap.GetConvexHull(polygon);
			return ValidatePolygon(polygon);
		}
		return true;
	}
}
