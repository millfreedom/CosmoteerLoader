using System.ComponentModel;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer;

public static class OrthogonalRotationUtilities
{
	public static IntVector2 ToVector(this OrthogonalRotation rot)
	{
		return rot switch
		{
			OrthogonalRotation.Right => new IntVector2(1, 0), 
			OrthogonalRotation.Down => new IntVector2(0, 1), 
			OrthogonalRotation.Left => new IntVector2(-1, 0), 
			OrthogonalRotation.Up => new IntVector2(0, -1), 
			_ => throw new InvalidEnumArgumentException("rot", (int)rot, typeof(OrthogonalRotation)), 
		};
	}

	public static OrthogonalRotation GetShipRelative(this OrthogonalRotation rot, int partRotation, bool partFlipX)
	{
		OrthogonalRotation result = rot;
		if (partFlipX)
		{
			switch (rot)
			{
			case OrthogonalRotation.Left:
				result = OrthogonalRotation.Right;
				break;
			case OrthogonalRotation.Right:
				result = OrthogonalRotation.Left;
				break;
			}
		}
		return (OrthogonalRotation)Mathx.Wrap((int)result + partRotation, 0, 3);
	}
}
