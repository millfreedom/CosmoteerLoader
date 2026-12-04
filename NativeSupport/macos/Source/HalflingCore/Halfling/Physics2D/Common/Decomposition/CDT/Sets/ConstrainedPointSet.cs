using System.Collections.Generic;

namespace Halfling.Physics2D.Common.Decomposition.CDT.Sets;

internal class ConstrainedPointSet : PointSet
{
	private List<TriangulationPoint> _constrainedPointList;

	public int[] EdgeIndex { get; private set; }

	public override TriangulationMode TriangulationMode => TriangulationMode.Constrained;

	public ConstrainedPointSet(List<TriangulationPoint> points, int[] index)
		: base(points)
	{
		EdgeIndex = index;
	}

	/// @param points - A list of all points in PointSet
	/// @param constraints - Pairs of two points defining a constraint, all points <b>must</b> be part of given PointSet!
	public ConstrainedPointSet(List<TriangulationPoint> points, IEnumerable<TriangulationPoint> constraints)
		: base(points)
	{
		_constrainedPointList = new List<TriangulationPoint>();
		_constrainedPointList.AddRange(constraints);
	}

	public override void PrepareTriangulation(TriangulationContext tcx)
	{
		base.PrepareTriangulation(tcx);
		if (_constrainedPointList != null)
		{
			List<TriangulationPoint>.Enumerator iterator = _constrainedPointList.GetEnumerator();
			while (iterator.MoveNext())
			{
				TriangulationPoint p1 = iterator.Current;
				iterator.MoveNext();
				TriangulationPoint p2 = iterator.Current;
				tcx.NewConstraint(p1, p2);
			}
		}
		else
		{
			for (int i = 0; i < EdgeIndex.Length; i += 2)
			{
				tcx.NewConstraint(Points[EdgeIndex[i]], Points[EdgeIndex[i + 1]]);
			}
		}
	}

	/// TODO: TO BE IMPLEMENTED!
	/// Peforms a validation on given input<br />
	/// 1. Check's if there any constraint edges are crossing or collinear<br />
	/// 2.
	/// @return
	public bool isValid()
	{
		return true;
	}
}
