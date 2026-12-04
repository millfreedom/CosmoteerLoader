using System;

namespace Halfling.Physics2D.Common;

public class Curve
{
	private CurveKeyCollection keys;

	private CurveLoopType postLoop;

	private CurveLoopType preLoop;

	public bool IsConstant => keys.Count <= 1;

	public CurveKeyCollection Keys => keys;

	public CurveLoopType PostLoop
	{
		get
		{
			return postLoop;
		}
		set
		{
			postLoop = value;
		}
	}

	public CurveLoopType PreLoop
	{
		get
		{
			return preLoop;
		}
		set
		{
			preLoop = value;
		}
	}

	public Curve()
	{
		keys = new CurveKeyCollection();
	}

	public void ComputeTangent(int keyIndex, CurveTangent tangentInType, CurveTangent tangentOutType)
	{
		throw new NotImplementedException();
	}

	public void ComputeTangent(int keyIndex, CurveTangent tangentType)
	{
		ComputeTangent(keyIndex, tangentType, tangentType);
	}

	public void ComputeTangents(CurveTangent tangentInType, CurveTangent tangentOutType)
	{
		throw new NotImplementedException();
	}

	public void ComputeTangents(CurveTangent tangentType)
	{
		ComputeTangents(tangentType, tangentType);
	}

	public Curve Clone()
	{
		Curve curve = new Curve();
		curve.keys = keys.Clone();
		curve.preLoop = preLoop;
		curve.postLoop = postLoop;
		return curve;
	}

	public float Evaluate(float position)
	{
		CurveKey first = keys[0];
		CurveKey last = keys[keys.Count - 1];
		if (position < first.Position)
		{
			switch (PreLoop)
			{
			case CurveLoopType.Constant:
				return first.Value;
			case CurveLoopType.Linear:
				return first.Value - first.TangentIn * (first.Position - position);
			case CurveLoopType.Cycle:
			{
				int cycle = GetNumberOfCycle(position);
				float virtualPos = position - (float)cycle * (last.Position - first.Position);
				return GetCurvePosition(virtualPos);
			}
			case CurveLoopType.CycleOffset:
			{
				int cycle = GetNumberOfCycle(position);
				float virtualPos = position - (float)cycle * (last.Position - first.Position);
				return GetCurvePosition(virtualPos) + (float)cycle * (last.Value - first.Value);
			}
			case CurveLoopType.Oscillate:
			{
				int cycle = GetNumberOfCycle(position);
				float virtualPos = ((0f != (float)cycle % 2f) ? (last.Position - position + first.Position + (float)cycle * (last.Position - first.Position)) : (position - (float)cycle * (last.Position - first.Position)));
				return GetCurvePosition(virtualPos);
			}
			}
		}
		else if (position > last.Position)
		{
			switch (PostLoop)
			{
			case CurveLoopType.Constant:
				return last.Value;
			case CurveLoopType.Linear:
				return last.Value + first.TangentOut * (position - last.Position);
			case CurveLoopType.Cycle:
			{
				int cycle2 = GetNumberOfCycle(position);
				float virtualPos2 = position - (float)cycle2 * (last.Position - first.Position);
				return GetCurvePosition(virtualPos2);
			}
			case CurveLoopType.CycleOffset:
			{
				int cycle2 = GetNumberOfCycle(position);
				float virtualPos2 = position - (float)cycle2 * (last.Position - first.Position);
				return GetCurvePosition(virtualPos2) + (float)cycle2 * (last.Value - first.Value);
			}
			case CurveLoopType.Oscillate:
			{
				int cycle2 = GetNumberOfCycle(position);
				float virtualPos2 = position - (float)cycle2 * (last.Position - first.Position);
				virtualPos2 = ((0f != (float)cycle2 % 2f) ? (last.Position - position + first.Position + (float)cycle2 * (last.Position - first.Position)) : (position - (float)cycle2 * (last.Position - first.Position)));
				return GetCurvePosition(virtualPos2);
			}
			}
		}
		return GetCurvePosition(position);
	}

	private int GetNumberOfCycle(float position)
	{
		float cycle = (position - keys[0].Position) / (keys[keys.Count - 1].Position - keys[0].Position);
		if (cycle < 0f)
		{
			cycle--;
		}
		return (int)cycle;
	}

	private float GetCurvePosition(float position)
	{
		CurveKey prev = keys[0];
		for (int i = 1; i < keys.Count; i++)
		{
			CurveKey next = Keys[i];
			if (next.Position >= position)
			{
				if (prev.Continuity == CurveContinuity.Step)
				{
					if (position >= 1f)
					{
						return next.Value;
					}
					return prev.Value;
				}
				float t = (position - prev.Position) / (next.Position - prev.Position);
				float ts = t * t;
				float tss = ts * t;
				return (2f * tss - 3f * ts + 1f) * prev.Value + (tss - 2f * ts + t) * prev.TangentOut + (3f * ts - 2f * tss) * next.Value + (tss - ts) * next.TangentIn;
			}
			prev = next;
		}
		return 0f;
	}
}
