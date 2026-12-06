using System;
using System.Numerics;
using Complex = Halfling.Physics2D.Common.Maths.Complex;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Common.Maths;

namespace Halfling.Physics2D.Collision;

public static class SeparationFunction
{
	[ThreadStatic]
	private static Vector2 _axis;

	[ThreadStatic]
	private static Vector2 _localPoint;

	[ThreadStatic]
	private static DistanceProxy _proxyA;

	[ThreadStatic]
	private static DistanceProxy _proxyB;

	[ThreadStatic]
	private static Sweep _sweepA;

	[ThreadStatic]
	private static Sweep _sweepB;

	[ThreadStatic]
	private static SeparationFunctionType _type;

	public static void Set(ref SimplexCache cache, ref DistanceProxy proxyA, ref Sweep sweepA, ref DistanceProxy proxyB, ref Sweep sweepB, float t1)
	{
		_localPoint = Vector2.Zero;
		_proxyA = proxyA;
		_proxyB = proxyB;
		int count = cache.Count;
		_sweepA = sweepA;
		_sweepB = sweepB;
		_sweepA.GetTransform(out var xfA, t1);
		_sweepB.GetTransform(out var xfB, t1);
		if (count == 1)
		{
			_type = SeparationFunctionType.Points;
			Vector2 localPointA = _proxyA.Vertices[cache.IndexA[0]];
			Vector2 localPointB = _proxyB.Vertices[cache.IndexB[0]];
			Vector2 pointA = Transform.Multiply(ref localPointA, ref xfA);
			Vector2 pointB = Transform.Multiply(ref localPointB, ref xfB);
			_axis = pointB - pointA;
			_axis = Vector2.Normalize(_axis);
		}
		else if (cache.IndexA[0] == cache.IndexA[1])
		{
			_type = SeparationFunctionType.FaceB;
			Vector2 localPointB2 = proxyB.Vertices[cache.IndexB[0]];
			Vector2 localPointB3 = proxyB.Vertices[cache.IndexB[1]];
			Vector2 a = localPointB3 - localPointB2;
			_axis = new Vector2(a.Y, 0f - a.X);
			_axis = Vector2.Normalize(_axis);
			Vector2 normal = Complex.Multiply(ref _axis, ref xfB.q);
			_localPoint = 0.5f * (localPointB2 + localPointB3);
			Vector2 pointB2 = Transform.Multiply(ref _localPoint, ref xfB);
			Vector2 localPointA2 = proxyA.Vertices[cache.IndexA[0]];
			Vector2 pointA2 = Transform.Multiply(ref localPointA2, ref xfA);
			float s = Vector2.Dot(pointA2 - pointB2, normal);
			if (s < 0f)
			{
				_axis = -_axis;
			}
		}
		else
		{
			_type = SeparationFunctionType.FaceA;
			Vector2 localPointA3 = _proxyA.Vertices[cache.IndexA[0]];
			Vector2 localPointA4 = _proxyA.Vertices[cache.IndexA[1]];
			Vector2 a2 = localPointA4 - localPointA3;
			_axis = new Vector2(a2.Y, 0f - a2.X);
			_axis = Vector2.Normalize(_axis);
			Vector2 normal2 = Complex.Multiply(ref _axis, ref xfA.q);
			_localPoint = 0.5f * (localPointA3 + localPointA4);
			Vector2 pointA3 = Transform.Multiply(ref _localPoint, ref xfA);
			Vector2 localPointB4 = _proxyB.Vertices[cache.IndexB[0]];
			Vector2 pointB3 = Transform.Multiply(ref localPointB4, ref xfB);
			float s2 = Vector2.Dot(pointB3 - pointA3, normal2);
			if (s2 < 0f)
			{
				_axis = -_axis;
			}
		}
	}

	public static float FindMinSeparation(out int indexA, out int indexB, float t)
	{
		_sweepA.GetTransform(out var xfA, t);
		_sweepB.GetTransform(out var xfB, t);
		switch (_type)
		{
		case SeparationFunctionType.Points:
		{
			Vector2 axisA2 = Complex.Divide(ref _axis, ref xfA.q);
			Vector2 axisB2 = -Complex.Divide(ref _axis, ref xfB.q);
			indexA = _proxyA.GetSupport(axisA2);
			indexB = _proxyB.GetSupport(axisB2);
			Vector2 localPointA2 = _proxyA.Vertices[indexA];
			Vector2 localPointB2 = _proxyB.Vertices[indexB];
			Vector2 pointA3 = Transform.Multiply(ref localPointA2, ref xfA);
			Vector2 pointB3 = Transform.Multiply(ref localPointB2, ref xfB);
			return Vector2.Dot(pointB3 - pointA3, _axis);
		}
		case SeparationFunctionType.FaceA:
		{
			Vector2 normal2 = Complex.Multiply(ref _axis, ref xfA.q);
			Vector2 pointA2 = Transform.Multiply(ref _localPoint, ref xfA);
			Vector2 axisB = -Complex.Divide(ref normal2, ref xfB.q);
			indexA = -1;
			indexB = _proxyB.GetSupport(axisB);
			Vector2 localPointB = _proxyB.Vertices[indexB];
			Vector2 pointB2 = Transform.Multiply(ref localPointB, ref xfB);
			return Vector2.Dot(pointB2 - pointA2, normal2);
		}
		case SeparationFunctionType.FaceB:
		{
			Vector2 normal = Complex.Multiply(ref _axis, ref xfB.q);
			Vector2 pointB = Transform.Multiply(ref _localPoint, ref xfB);
			Vector2 axisA = -Complex.Divide(ref normal, ref xfA.q);
			indexB = -1;
			indexA = _proxyA.GetSupport(axisA);
			Vector2 localPointA = _proxyA.Vertices[indexA];
			Vector2 pointA = Transform.Multiply(ref localPointA, ref xfA);
			return Vector2.Dot(pointA - pointB, normal);
		}
		default:
			indexA = -1;
			indexB = -1;
			return 0f;
		}
	}

	public static float Evaluate(int indexA, int indexB, float t)
	{
		_sweepA.GetTransform(out var xfA, t);
		_sweepB.GetTransform(out var xfB, t);
		switch (_type)
		{
		case SeparationFunctionType.Points:
		{
			Vector2 localPointA2 = _proxyA.Vertices[indexA];
			Vector2 localPointB2 = _proxyB.Vertices[indexB];
			Vector2 pointA3 = Transform.Multiply(ref localPointA2, ref xfA);
			Vector2 pointB3 = Transform.Multiply(ref localPointB2, ref xfB);
			return Vector2.Dot(pointB3 - pointA3, _axis);
		}
		case SeparationFunctionType.FaceA:
		{
			Vector2 normal2 = Complex.Multiply(ref _axis, ref xfA.q);
			Vector2 pointA2 = Transform.Multiply(ref _localPoint, ref xfA);
			Vector2 localPointB = _proxyB.Vertices[indexB];
			Vector2 pointB2 = Transform.Multiply(ref localPointB, ref xfB);
			return Vector2.Dot(pointB2 - pointA2, normal2);
		}
		case SeparationFunctionType.FaceB:
		{
			Vector2 normal = Complex.Multiply(ref _axis, ref xfB.q);
			Vector2 pointB = Transform.Multiply(ref _localPoint, ref xfB);
			Vector2 localPointA = _proxyA.Vertices[indexA];
			Vector2 pointA = Transform.Multiply(ref localPointA, ref xfA);
			return Vector2.Dot(pointA - pointB, normal);
		}
		default:
			return 0f;
		}
	}
}
