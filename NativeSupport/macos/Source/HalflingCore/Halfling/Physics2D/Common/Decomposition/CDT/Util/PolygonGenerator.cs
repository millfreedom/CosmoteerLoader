using System;
using Halfling.Physics2D.Common.Decomposition.CDT.Polygon;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Util;

internal class PolygonGenerator
{
	private static readonly System.Random RNG = new System.Random();

	private static double PI_2 = Math.PI * 2.0;

	public static Halfling.Physics2D.Common.Decomposition.CDT.Polygon.Polygon RandomCircleSweep(double scale, int vertexCount)
	{
		double radius = scale / 4.0;
		PolygonPoint[] points = new PolygonPoint[vertexCount];
		for (int i = 0; i < vertexCount; i++)
		{
			do
			{
				if (i % 250 != 0)
				{
					radius = ((i % 50 != 0) ? (radius + 25.0 * scale / (double)vertexCount * (0.5 - RNG.NextDouble())) : (radius + scale / 5.0 * (0.5 - RNG.NextDouble())));
				}
				else
				{
					radius += scale / 2.0 * (0.5 - RNG.NextDouble());
				}
				radius = ((radius > scale / 2.0) ? (scale / 2.0) : radius);
				radius = ((radius < scale / 10.0) ? (scale / 10.0) : radius);
			}
			while (radius < scale / 10.0 || radius > scale / 2.0);
			Mathx.SinCos(PI_2 * (double)i / (double)vertexCount, out var s, out var c);
			PolygonPoint point = new PolygonPoint(radius * c, radius * s);
			points[i] = point;
		}
		return new Halfling.Physics2D.Common.Decomposition.CDT.Polygon.Polygon(points);
	}

	public static Halfling.Physics2D.Common.Decomposition.CDT.Polygon.Polygon RandomCircleSweep2(double scale, int vertexCount)
	{
		double radius = scale / 4.0;
		PolygonPoint[] points = new PolygonPoint[vertexCount];
		for (int i = 0; i < vertexCount; i++)
		{
			do
			{
				radius += scale / 5.0 * (0.5 - RNG.NextDouble());
				radius = ((radius > scale / 2.0) ? (scale / 2.0) : radius);
				radius = ((radius < scale / 10.0) ? (scale / 10.0) : radius);
			}
			while (radius < scale / 10.0 || radius > scale / 2.0);
			Mathx.SinCos(PI_2 * (double)i / (double)vertexCount, out var s, out var c);
			PolygonPoint point = new PolygonPoint(radius * c, radius * s);
			points[i] = point;
		}
		return new Halfling.Physics2D.Common.Decomposition.CDT.Polygon.Polygon(points);
	}
}
