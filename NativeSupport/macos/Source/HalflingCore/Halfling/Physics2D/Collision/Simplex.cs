using System;
using System.Numerics;
using Halfling.Physics2D.Common;

namespace Halfling.Physics2D.Collision;

internal struct Simplex
{
	internal int Count;

	internal FixedArray3<SimplexVertex> V;

	internal void ReadCache(ref SimplexCache cache, ref DistanceProxy proxyA, ref Transform transformA, ref DistanceProxy proxyB, ref Transform transformB)
	{
		Count = cache.Count;
		for (int i = 0; i < Count; i++)
		{
			SimplexVertex v = V[i];
			v.IndexA = cache.IndexA[i];
			v.IndexB = cache.IndexB[i];
			Vector2 wALocal = proxyA.Vertices[v.IndexA];
			Vector2 wBLocal = proxyB.Vertices[v.IndexB];
			v.WA = Transform.Multiply(ref wALocal, ref transformA);
			v.WB = Transform.Multiply(ref wBLocal, ref transformB);
			v.W = v.WB - v.WA;
			v.A = 0f;
			V[i] = v;
		}
		if (Count > 1)
		{
			float metric1 = cache.Metric;
			float metric2 = GetMetric();
			if (metric2 < 0.5f * metric1 || 2f * metric1 < metric2 || metric2 < 1.1920929E-07f)
			{
				Count = 0;
			}
		}
		if (Count == 0)
		{
			SimplexVertex v2 = V[0];
			v2.IndexA = 0;
			v2.IndexB = 0;
			Vector2 wALocal2 = proxyA.Vertices[0];
			Vector2 wBLocal2 = proxyB.Vertices[0];
			v2.WA = Transform.Multiply(ref wALocal2, ref transformA);
			v2.WB = Transform.Multiply(ref wBLocal2, ref transformB);
			v2.W = v2.WB - v2.WA;
			v2.A = 1f;
			V[0] = v2;
			Count = 1;
		}
	}

	internal void WriteCache(ref SimplexCache cache)
	{
		cache.Metric = GetMetric();
		cache.Count = (ushort)Count;
		for (int i = 0; i < Count; i++)
		{
			cache.IndexA[i] = (byte)V[i].IndexA;
			cache.IndexB[i] = (byte)V[i].IndexB;
		}
	}

	internal Vector2 GetSearchDirection()
	{
		switch (Count)
		{
		case 1:
			return -V[0].W;
		case 2:
		{
			Vector2 e12 = V[1].W - V[0].W;
			float sgn = MathUtils.Cross(e12, -V[0].W);
			if (sgn > 0f)
			{
				return new Vector2(0f - e12.Y, e12.X);
			}
			return new Vector2(e12.Y, 0f - e12.X);
		}
		default:
			return Vector2.Zero;
		}
	}

	internal Vector2 GetClosestPoint()
	{
		return Count switch
		{
			0 => Vector2.Zero, 
			1 => V[0].W, 
			2 => V[0].A * V[0].W + V[1].A * V[1].W, 
			3 => Vector2.Zero, 
			_ => Vector2.Zero, 
		};
	}

	internal void GetWitnessPoints(out Vector2 pA, out Vector2 pB)
	{
		switch (Count)
		{
		case 0:
			pA = Vector2.Zero;
			pB = Vector2.Zero;
			break;
		case 1:
			pA = V[0].WA;
			pB = V[0].WB;
			break;
		case 2:
			pA = V[0].A * V[0].WA + V[1].A * V[1].WA;
			pB = V[0].A * V[0].WB + V[1].A * V[1].WB;
			break;
		case 3:
			pA = V[0].A * V[0].WA + V[1].A * V[1].WA + V[2].A * V[2].WA;
			pB = pA;
			break;
		default:
			throw new Exception();
		}
	}

	internal float GetMetric()
	{
		return Count switch
		{
			0 => 0f, 
			1 => 0f, 
			2 => (V[0].W - V[1].W).Length(), 
			3 => MathUtils.Cross(V[1].W - V[0].W, V[2].W - V[0].W), 
			_ => 0f, 
		};
	}

	internal void Solve2()
	{
		Vector2 w1 = V[0].W;
		Vector2 w2 = V[1].W;
		Vector2 e12 = w2 - w1;
		float d12_2 = 0f - Vector2.Dot(w1, e12);
		if (d12_2 <= 0f)
		{
			SimplexVertex v0 = V[0];
			v0.A = 1f;
			V[0] = v0;
			Count = 1;
			return;
		}
		float d12_3 = Vector2.Dot(w2, e12);
		if (d12_3 <= 0f)
		{
			SimplexVertex v1 = V[1];
			v1.A = 1f;
			V[1] = v1;
			Count = 1;
			V[0] = V[1];
		}
		else
		{
			float inv_d12 = 1f / (d12_3 + d12_2);
			SimplexVertex v0_2 = V[0];
			SimplexVertex v1_2 = V[1];
			v0_2.A = d12_3 * inv_d12;
			v1_2.A = d12_2 * inv_d12;
			V[0] = v0_2;
			V[1] = v1_2;
			Count = 2;
		}
	}

	internal void Solve3()
	{
		Vector2 w1 = V[0].W;
		Vector2 w2 = V[1].W;
		Vector2 w3 = V[2].W;
		Vector2 e12 = w2 - w1;
		float w1e12 = Vector2.Dot(w1, e12);
		float w2e12 = Vector2.Dot(w2, e12);
		float d12_1 = w2e12;
		float d12_2 = 0f - w1e12;
		Vector2 e13 = w3 - w1;
		float w1e13 = Vector2.Dot(w1, e13);
		float w3e13 = Vector2.Dot(w3, e13);
		float d13_1 = w3e13;
		float d13_2 = 0f - w1e13;
		Vector2 e23 = w3 - w2;
		float w2e23 = Vector2.Dot(w2, e23);
		float w3e23 = Vector2.Dot(w3, e23);
		float d23_1 = w3e23;
		float d23_2 = 0f - w2e23;
		float n123 = MathUtils.Cross(ref e12, ref e13);
		float d123_1 = n123 * MathUtils.Cross(ref w2, ref w3);
		float d123_2 = n123 * MathUtils.Cross(ref w3, ref w1);
		float d123_3 = n123 * MathUtils.Cross(ref w1, ref w2);
		if (d12_2 <= 0f && d13_2 <= 0f)
		{
			SimplexVertex v0_1 = V[0];
			v0_1.A = 1f;
			V[0] = v0_1;
			Count = 1;
		}
		else if (d12_1 > 0f && d12_2 > 0f && d123_3 <= 0f)
		{
			float inv_d12 = 1f / (d12_1 + d12_2);
			SimplexVertex v0_2 = V[0];
			SimplexVertex v1_2 = V[1];
			v0_2.A = d12_1 * inv_d12;
			v1_2.A = d12_2 * inv_d12;
			V[0] = v0_2;
			V[1] = v1_2;
			Count = 2;
		}
		else if (d13_1 > 0f && d13_2 > 0f && d123_2 <= 0f)
		{
			float inv_d13 = 1f / (d13_1 + d13_2);
			SimplexVertex v0_3 = V[0];
			SimplexVertex v2_3 = V[2];
			v0_3.A = d13_1 * inv_d13;
			v2_3.A = d13_2 * inv_d13;
			V[0] = v0_3;
			V[2] = v2_3;
			Count = 2;
			V[1] = V[2];
		}
		else if (d12_1 <= 0f && d23_2 <= 0f)
		{
			SimplexVertex v1_4 = V[1];
			v1_4.A = 1f;
			V[1] = v1_4;
			Count = 1;
			V[0] = V[1];
		}
		else if (d13_1 <= 0f && d23_1 <= 0f)
		{
			SimplexVertex v2_5 = V[2];
			v2_5.A = 1f;
			V[2] = v2_5;
			Count = 1;
			V[0] = V[2];
		}
		else if (d23_1 > 0f && d23_2 > 0f && d123_1 <= 0f)
		{
			float inv_d23 = 1f / (d23_1 + d23_2);
			SimplexVertex v1_6 = V[1];
			SimplexVertex v2_6 = V[2];
			v1_6.A = d23_1 * inv_d23;
			v2_6.A = d23_2 * inv_d23;
			V[1] = v1_6;
			V[2] = v2_6;
			Count = 2;
			V[0] = V[2];
		}
		else
		{
			float inv_d123 = 1f / (d123_1 + d123_2 + d123_3);
			SimplexVertex v0_7 = V[0];
			SimplexVertex v1_7 = V[1];
			SimplexVertex v2_7 = V[2];
			v0_7.A = d123_1 * inv_d123;
			v1_7.A = d123_2 * inv_d123;
			v2_7.A = d123_3 * inv_d123;
			V[0] = v0_7;
			V[1] = v1_7;
			V[2] = v2_7;
			Count = 3;
		}
	}
}
