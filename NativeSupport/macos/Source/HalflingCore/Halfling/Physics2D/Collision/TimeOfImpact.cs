using System;
using System.Numerics;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

public static class TimeOfImpact
{
	[ThreadStatic]
	public static int TOICalls;

	[ThreadStatic]
	public static int TOIIters;

	[ThreadStatic]
	public static int TOIMaxIters;

	[ThreadStatic]
	public static int TOIRootIters;

	[ThreadStatic]
	public static int TOIMaxRootIters;

	/// <summary>
	/// Compute the upper bound on time before two shapes penetrate. Time is represented as
	/// a fraction between [0,tMax]. This uses a swept separating axis and may miss some intermediate,
	/// non-tunneling collision. If you change the time interval, you should call this function
	/// again.
	/// Note: use Distance() to compute the contact point and normal at the time of impact.
	/// </summary>
	/// <param name="output">The output.</param>
	/// <param name="input">The input.</param>
	public static void CalculateTimeOfImpact(out TOIOutput output, ref TOIInput input)
	{
		TOICalls++;
		output = default;
		output.State = TOIOutputState.Unknown;
		output.T = input.TMax;
		Sweep sweepA = input.SweepA;
		Sweep sweepB = input.SweepB;
		Vector2 avgPos = (sweepA.C + sweepB.C) / 2f;
		sweepA.C -= avgPos;
		sweepA.C0 -= avgPos;
		sweepB.C -= avgPos;
		sweepB.C0 -= avgPos;
		sweepA.Normalize();
		sweepB.Normalize();
		float tMax = input.TMax;
		float totalRadius = input.ProxyA.Radius + input.ProxyB.Radius;
		float target = Mathx.Max(Settings.LinearSlop, totalRadius - 3f * Settings.LinearSlop);
		float tolerance = 0.25f * Settings.LinearSlop;
		float t1 = 0f;
		int iter = 0;
		DistanceInput distanceInput = new DistanceInput
		{
			ProxyA = input.ProxyA,
			ProxyB = input.ProxyB,
			UseRadii = false
		};
		while (true)
		{
			sweepA.GetTransform(out var xfA, t1);
			sweepB.GetTransform(out var xfB, t1);
			distanceInput.TransformA = xfA;
			distanceInput.TransformB = xfB;
			Distance.ComputeDistance(out var distanceOutput, out var cache, distanceInput);
			if (distanceOutput.Distance <= 0f)
			{
				output.State = TOIOutputState.Overlapped;
				output.T = 0f;
				break;
			}
			if (distanceOutput.Distance < target + tolerance)
			{
				output.State = TOIOutputState.Touching;
				output.T = t1;
				break;
			}
			SeparationFunction.Set(ref cache, ref input.ProxyA, ref sweepA, ref input.ProxyB, ref sweepB, t1);
			bool done = false;
			float t2 = tMax;
			int pushBackIter = 0;
			do
			{
				float s2 = SeparationFunction.FindMinSeparation(out var indexA, out var indexB, t2);
				if (s2 > target + tolerance)
				{
					output.State = TOIOutputState.Seperated;
					output.T = tMax;
					done = true;
					break;
				}
				if (s2 > target - tolerance)
				{
					t1 = t2;
					break;
				}
				float s3 = SeparationFunction.Evaluate(indexA, indexB, t1);
				if (s3 < target - tolerance)
				{
					output.State = TOIOutputState.Failed;
					output.T = t1;
					done = true;
					break;
				}
				if (s3 <= target + tolerance)
				{
					output.State = TOIOutputState.Touching;
					output.T = t1;
					done = true;
					break;
				}
				int rootIterCount = 0;
				float a1 = t1;
				float a2 = t2;
				do
				{
					float t3 = (((rootIterCount & 1) == 0) ? (0.5f * (a1 + a2)) : (a1 + (target - s3) * (a2 - a1) / (s2 - s3)));
					rootIterCount++;
					TOIRootIters++;
					float s4 = SeparationFunction.Evaluate(indexA, indexB, t3);
					if (Mathx.Abs(s4 - target) < tolerance)
					{
						t2 = t3;
						break;
					}
					if (s4 > target)
					{
						a1 = t3;
						s3 = s4;
					}
					else
					{
						a2 = t3;
						s2 = s4;
					}
				}
				while (rootIterCount != 50);
				TOIMaxRootIters = Mathx.Max(TOIMaxRootIters, rootIterCount);
				pushBackIter++;
			}
			while (pushBackIter != 8);
			iter++;
			TOIIters++;
			if (done)
			{
				break;
			}
			if (iter == 20)
			{
				output.State = TOIOutputState.Failed;
				output.T = t1;
				break;
			}
		}
		TOIMaxIters = Mathx.Max(TOIMaxIters, iter);
	}
}
