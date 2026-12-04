using System.Collections.Generic;

namespace Halfling.Physics2D.Common.PhysicsLogic;

/// <summary>
/// This is a comprarer used for
/// detecting angle difference between rays
/// </summary>
internal class RayDataComparer : IComparer<float>
{
	int IComparer<float>.Compare(float a, float b)
	{
		float diff = a - b;
		if (diff > 0f)
		{
			return 1;
		}
		if (diff < 0f)
		{
			return -1;
		}
		return 0;
	}
}
