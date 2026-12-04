using System;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Delaunay.Sweep;

internal class PointOnEdgeException : NotImplementedException
{
	public PointOnEdgeException(string message)
		: base(message)
	{
	}
}
