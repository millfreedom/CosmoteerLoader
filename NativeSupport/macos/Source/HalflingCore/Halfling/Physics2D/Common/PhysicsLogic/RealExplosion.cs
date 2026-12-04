using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Halfling.Collections;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Common.PhysicsLogic;

/// <summary>
/// Creates a realistic explosion based on raycasting. Objects in the open will be affected, but objects behind
/// static bodies will not. A body that is half in cover, half in the open will get half the force applied to the end in
/// the open.
/// </summary>
public sealed class RealExplosion : PhysicsLogic
{
	/// <summary>
	/// Two degrees: maximum angle from edges to first ray tested
	/// </summary>
	private const float MaxEdgeOffset = (float)Math.PI / 90f;

	/// <summary>
	/// Ratio of arc length to angle from edges to first ray tested.
	/// Defaults to 1/40.
	/// </summary>
	public float EdgeRatio = 0.025f;

	/// <summary>
	/// Ignore Explosion if it happens inside a shape.
	/// Default value is false.
	/// </summary>
	public bool IgnoreWhenInsideShape;

	/// <summary>
	/// Max angle between rays (used when segment is large).
	/// Defaults to 15 degrees
	/// </summary>
	public float MaxAngle = (float)Math.PI / 15f;

	/// <summary>
	/// Maximum number of shapes involved in the explosion.
	/// Defaults to 100
	/// </summary>
	public int MaxShapes = 100;

	/// <summary>
	/// How many rays per shape/body/segment.
	/// Defaults to 5
	/// </summary>
	public int MinRays = 5;

	private List<ShapeData> _data = new List<ShapeData>();

	private RayDataComparer _rdc;

	public RealExplosion(World world)
		: base(world)
	{
		_rdc = new RayDataComparer();
		_data = new List<ShapeData>();
	}

	/// <summary>
	/// Activate the explosion at the specified position.
	/// </summary>
	/// <param name="pos">The position where the explosion happens </param>
	/// <param name="radius">The explosion radius </param>
	/// <param name="maxForce">The explosion force at the explosion point (then is inversely proportional to the square of the distance)</param>
	/// <returns>A list of bodies and the amount of force that was applied to them.</returns>
	public Dictionary<Fixture, Vector2> Activate(Vector2 pos, float radius, float maxForce)
	{
		AABB aabb = default;
		aabb.LowerBound = pos + new Vector2(0f - radius, 0f - radius);
		aabb.UpperBound = pos + new Vector2(radius, radius);
		Fixture[] shapes = new Fixture[MaxShapes];
		Fixture[] containedShapes = new Fixture[5];
		bool exit = false;
		int shapeCount = 0;
		int containedShapeCount = 0;
		World.QueryAABB((Fixture fixture2) =>
		{
			if (fixture2.TestPoint(ref pos))
			{
				if (IgnoreWhenInsideShape)
				{
					exit = true;
					return false;
				}
				containedShapes[containedShapeCount++] = fixture2;
			}
			else
			{
				shapes[shapeCount++] = fixture2;
			}
			return true;
		}, ref aabb);
		if (exit)
		{
			return new Dictionary<Fixture, Vector2>();
		}
		Dictionary<Fixture, Vector2> exploded = new Dictionary<Fixture, Vector2>(shapeCount + containedShapeCount);
		float[] vals = new float[shapeCount * 2];
		int valIndex = 0;
		for (int i = 0; i < shapeCount; i++)
		{
			PolygonShape ps;
			if (shapes[i].Shape is CircleShape cs)
			{
				Vertices v = new Vertices();
				Vector2 vec = Vector2.Zero + new Vector2(cs.Radius, 0f);
				v.Add(vec);
				vec = Vector2.Zero + new Vector2(0f, cs.Radius);
				v.Add(vec);
				vec = Vector2.Zero + new Vector2(0f - cs.Radius, cs.Radius);
				v.Add(vec);
				vec = Vector2.Zero + new Vector2(0f, 0f - cs.Radius);
				v.Add(vec);
				ps = new PolygonShape(v, 0f);
			}
			else
			{
				ps = shapes[i].Shape as PolygonShape;
			}
			if (shapes[i].Body.BodyType != BodyType.Dynamic || ps == null)
			{
				continue;
			}
			Vector2 toCentroid = shapes[i].Body.GetWorldPoint(ps.MassData.Centroid) - pos;
			float angleToCentroid = Mathx.Atan2(toCentroid.Y, toCentroid.X);
			float min = float.MaxValue;
			float max = float.MinValue;
			float minAbsolute = 0f;
			float maxAbsolute = 0f;
			for (int j = 0; j < ps.Vertices.Count; j++)
			{
				Vector2 toVertex = shapes[i].Body.GetWorldPoint(ps.Vertices[j]) - pos;
				float newAngle = Mathx.Atan2(toVertex.Y, toVertex.X);
				float diff = newAngle - angleToCentroid;
				diff = (diff - (float)Math.PI) % ((float)Math.PI * 2f);
				if (diff < 0f)
				{
					diff += (float)Math.PI * 2f;
				}
				diff -= (float)Math.PI;
				if (!(Mathx.Abs(diff) > (float)Math.PI))
				{
					if (diff > max)
					{
						max = diff;
						maxAbsolute = newAngle;
					}
					if (diff < min)
					{
						min = diff;
						minAbsolute = newAngle;
					}
				}
			}
			vals[valIndex] = minAbsolute;
			valIndex++;
			vals[valIndex] = maxAbsolute;
			valIndex++;
		}
		Array.Sort(vals, 0, valIndex, _rdc);
		_data.Clear();
		bool rayMissed = true;
		ShapeData d = default;
		for (int i2 = 0; i2 < valIndex; i2++)
		{
			Fixture fixture = null;
			int iplus = ((i2 != valIndex - 1) ? (i2 + 1) : 0);
			if (vals[i2] == vals[iplus])
			{
				continue;
			}
			float midpt = ((i2 != valIndex - 1) ? (vals[i2 + 1] + vals[i2]) : (vals[0] + (float)Math.PI * 2f + vals[i2]));
			midpt /= 2f;
			Vector2 p1 = pos;
			Mathx.SinCos(midpt, out var s, out var c);
			Vector2 p2 = radius * new Vector2(c, s) + pos;
			bool hitClosest = false;
			World.RayCast((Fixture fixture2, Vector2 vector, Vector2 n, float fr) =>
			{
				Body body = fixture2.Body;
				if (!IsActiveOn(body))
				{
					return 0f;
				}
				hitClosest = true;
				fixture = fixture2;
				return fr;
			}, p1, p2);
			if (hitClosest && fixture.Body.BodyType == BodyType.Dynamic)
			{
				if (_data.Any() && _data.Last().Body == fixture.Body && !rayMissed)
				{
					int laPos = _data.Count - 1;
					ShapeData la = _data[laPos];
					la.Max = vals[iplus];
					_data[laPos] = la;
				}
				else
				{
					d.Body = fixture.Body;
					d.Min = vals[i2];
					d.Max = vals[iplus];
					_data.Add(d);
				}
				if (_data.Count > 1 && i2 == valIndex - 1 && _data.Last().Body == _data.First().Body && _data.Last().Max == _data.First().Min)
				{
					ShapeData fi = _data[0];
					fi.Min = _data.Last().Min;
					_data.RemoveAt(_data.Count - 1);
					_data[0] = fi;
					while (_data.First().Min >= _data.First().Max)
					{
						fi.Min -= (float)Math.PI * 2f;
						_data[0] = fi;
					}
				}
				int lastPos = _data.Count - 1;
				ShapeData last = _data[lastPos];
				while (_data.Count > 0 && _data.Last().Min >= _data.Last().Max)
				{
					last.Min = _data.Last().Min - (float)Math.PI * 2f;
					_data[lastPos] = last;
				}
				rayMissed = false;
			}
			else
			{
				rayMissed = true;
			}
		}
		RayCastInput ri = default;
		for (int i3 = 0; i3 < _data.Count; i3++)
		{
			if (!IsActiveOn(_data[i3].Body))
			{
				continue;
			}
			float arclen = _data[i3].Max - _data[i3].Min;
			float first = Mathx.Min((float)Math.PI / 90f, EdgeRatio * arclen);
			int insertedRays = (int)Mathx.Ceiling((arclen - 2f * first - (float)(MinRays - 1) * MaxAngle) / MaxAngle);
			if (insertedRays < 0)
			{
				insertedRays = 0;
			}
			float offset = (arclen - first * 2f) / ((float)MinRays + (float)insertedRays - 1f);
			for (float j2 = _data[i3].Min + first; j2 < _data[i3].Max || MathUtils.FloatEquals(j2, _data[i3].Max, 0.0001f); j2 += offset)
			{
				Vector2 p3 = pos;
				Mathx.SinCos(j2, out var s2, out var c2);
				Vector2 p4 = pos + radius * new Vector2(c2, s2);
				Vector2 hitpoint = Vector2.Zero;
				float minlambda = float.MaxValue;
				List<Fixture> fl = _data[i3].Body.FixtureList;
				for (int x = 0; x < fl.Count; x++)
				{
					Fixture f = fl[x];
					ri.Point1 = p3;
					ri.Point2 = p4;
					ri.MaxFraction = 50f;
					ri.Radius = 0f;
					if (f.RayCast(out var ro, ref ri, 0) && minlambda > ro.Fraction)
					{
						minlambda = ro.Fraction;
						hitpoint = ro.Fraction * p4 + (1f - ro.Fraction) * p3;
					}
					float impulse = arclen / (float)(MinRays + insertedRays) * maxForce * 180f / (float)Math.PI * (1f - Mathx.Min(1f, minlambda));
					Mathx.SinCos(j2, out s2, out c2);
					Vector2 v2 = new Vector2(c2, s2);
					Vector2 vectImp = Vector2.Dot(impulse * v2, -ro.Normal) * v2;
					_data[i3].Body.ApplyLinearImpulse(ref vectImp, ref hitpoint);
					if (exploded.ContainsKey(f))
					{
						exploded[f] += vectImp;
					}
					else
					{
						exploded.Add(f, vectImp);
					}
					if (minlambda > 1f)
					{
						hitpoint = p4;
					}
				}
			}
		}
		for (int i4 = 0; i4 < containedShapeCount; i4++)
		{
			Fixture fix = containedShapes[i4];
			if (IsActiveOn(fix.Body))
			{
				float impulse2 = (float)MinRays * maxForce * 180f / (float)Math.PI;
				Vector2 hitPoint;
				if (fix.Shape is CircleShape circShape)
				{
					hitPoint = fix.Body.GetWorldPoint(circShape.Position);
				}
				else
				{
					PolygonShape shape = fix.Shape as PolygonShape;
					hitPoint = fix.Body.GetWorldPoint(shape.MassData.Centroid);
				}
				Vector2 vectImp2 = impulse2 * (hitPoint - pos);
				fix.Body.ApplyLinearImpulse(ref vectImp2, ref hitPoint);
				if (!exploded.ContainsKey(fix))
				{
					exploded.Add(fix, vectImp2);
				}
			}
		}
		return exploded;
	}
}
