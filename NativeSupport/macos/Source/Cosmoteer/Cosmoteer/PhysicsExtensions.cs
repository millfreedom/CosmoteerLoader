using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer;

/// <summary>
/// Contains extension methods related to the physics engine.
/// </summary>
internal static class PhysicsExtensions
{
	[ThreadStatic]
	private static Func<Fixture, Halfling.Geometry.Vector2, bool>? s_condition;

	[ThreadStatic]
	private static Func<Fixture, Halfling.Geometry.Vector2, (bool, object?)>? s_dataCondition;

	[ThreadStatic]
	private static Fixture? s_hitFixture;

	[ThreadStatic]
	private static object? s_hitData;

	[ThreadStatic]
	private static Halfling.Geometry.Vector2 s_hitPoint;

	[ThreadStatic]
	private static Halfling.Geometry.Vector2 s_hitNormal;

	[ThreadStatic]
	private static IDictionary<Fixture, (Halfling.Geometry.Vector2 Point, Halfling.Geometry.Vector2 Normal)>? s_hits;

	/// <summary>
	/// Performs a point overlap test at the specified <paramref name="position" /> and returns the first valid overlapping fixture, if any.
	/// </summary>
	public static Fixture? TestPointFirst(this World world, Halfling.Geometry.Vector2 position, Category collisionCategories = Category.All, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		AABB aabb = new AABB(position, 2.3841858E-07f, 2.3841858E-07f);
		s_hitPoint = position;
		world.QueryAABB((Fixture arg) =>
		{
			if (s_condition == null || s_condition(arg, s_hitPoint))
			{
				s_hitFixture = arg;
				return false;
			}
			return true;
		}, ref aabb, collisionCategories);
		Fixture fixture = s_hitFixture;
		s_hitFixture = null;
		return fixture;
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning whether there were any fixtures hit by the raycast.
	/// </summary>
	public static bool RayCast(this World world, Halfling.Geometry.Vector2 start, Halfling.Geometry.Vector2 end, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		world.RayCast((Fixture fixture, System.Numerics.Vector2 point, System.Numerics.Vector2 normal, float fraction) =>
		{
			if (s_condition == null || s_condition(fixture, point))
			{
				s_hitFixture = fixture;
				return 0f;
			}
			return -1f;
		}, start, end, collisionCategories, radius);
		bool ret = s_hitFixture != null;
		s_condition = null;
		s_hitFixture = null;
		return ret;
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning the fixture hit
	/// that is closest to the start point. If no fixture is hit, null will be returned.
	/// </summary>
	public static Fixture? RayCastFirst(this World world, Halfling.Geometry.Vector2 start, Halfling.Geometry.Vector2 end, out Halfling.Geometry.Vector2 hitPoint, out Halfling.Geometry.Vector2 hitNormal, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		world.RayCast((Fixture fixture, System.Numerics.Vector2 point, System.Numerics.Vector2 normal, float fraction) =>
		{
			if (s_condition == null || s_condition(fixture, point))
			{
				s_hitFixture = fixture;
				s_hitNormal = normal;
				s_hitPoint = point;
				return fraction;
			}
			return -1f;
		}, start, end, collisionCategories, radius);
		Fixture ret = s_hitFixture;
		hitPoint = s_hitPoint;
		hitNormal = s_hitNormal;
		s_condition = null;
		s_hitFixture = null;
		s_hitPoint = Halfling.Geometry.Vector2.Zero;
		s_hitNormal = Halfling.Geometry.Vector2.Zero;
		return ret;
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning the fixture and optional additional data.
	/// </summary>
	public static (Fixture?, object?) RayCastFirst(this World world, Halfling.Geometry.Vector2 start, Halfling.Geometry.Vector2 end, out Halfling.Geometry.Vector2 hitPoint, out Halfling.Geometry.Vector2 hitNormal, Func<Fixture, Halfling.Geometry.Vector2, (bool, object?)>? condition, Category collisionCategories = Category.All, float radius = 0f)
	{
		s_dataCondition = condition;
		world.RayCast((Fixture fixture, System.Numerics.Vector2 point, System.Numerics.Vector2 normal, float fraction) =>
		{
			var (flag, obj) = s_dataCondition?.Invoke(fixture, point) ?? (true, null);
			if (flag)
			{
				s_hitFixture = fixture;
				s_hitNormal = normal;
				s_hitPoint = point;
				s_hitData = obj;
				return fraction;
			}
			return -1f;
		}, start, end, collisionCategories, radius);
		Fixture ret = s_hitFixture;
		object retData = s_hitData;
		hitPoint = s_hitPoint;
		hitNormal = s_hitNormal;
		s_condition = null;
		s_hitFixture = null;
		s_hitPoint = Halfling.Geometry.Vector2.Zero;
		s_hitNormal = Halfling.Geometry.Vector2.Zero;
		return (ret, retData);
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning the fixture hit
	/// that is closest to the start point. If no fixture is hit, null will be returned.
	/// </summary>
	public static void RayCastAll(this World world, Halfling.Geometry.Vector2 start, Halfling.Geometry.Vector2 end, IDictionary<Fixture, (Halfling.Geometry.Vector2 Point, Halfling.Geometry.Vector2 Normal)> hits, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		if (hits == null)
		{
			throw new ArgumentNullException("hits");
		}
		s_hits = hits;
		s_condition = condition;
		world.RayCast((Fixture fixture, System.Numerics.Vector2 point, System.Numerics.Vector2 normal, float fraction) =>
		{
			if (s_condition == null || s_condition(fixture, point))
			{
				s_hits[fixture] = (point, normal);
				return 1f;
			}
			return -1f;
		}, start, end, collisionCategories, radius);
		s_condition = null;
		s_hits = null;
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning any one of the
	/// fixtures hit. If no fixtures were hit, null will be returned.
	/// </summary>
	public static Fixture? RayCastAny(this World world, Halfling.Geometry.Vector2 start, Halfling.Geometry.Vector2 end, out Halfling.Geometry.Vector2 hitPoint, out Halfling.Geometry.Vector2 hitNormal, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		world.RayCast((Fixture fixture, System.Numerics.Vector2 point, System.Numerics.Vector2 normal, float fraction) =>
		{
			if (s_condition == null || s_condition(fixture, point))
			{
				s_hitFixture = fixture;
				s_hitPoint = point;
				s_hitNormal = normal;
				return 0f;
			}
			return -1f;
		}, start, end, collisionCategories, radius);
		Fixture ret = s_hitFixture;
		hitPoint = s_hitPoint;
		hitNormal = s_hitNormal;
		s_condition = null;
		s_hitFixture = null;
		s_hitPoint = Halfling.Geometry.Vector2.Zero;
		s_hitNormal = Halfling.Geometry.Vector2.Zero;
		return ret;
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning true if there were any fixtures hit by the raycast.
	/// </summary>
	public static bool RayCast(this Body body, Halfling.Geometry.Vector2 localStart, Halfling.Geometry.Vector2 localEnd, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		RayCastInput rci = default;
		rci.Point1 = localStart;
		rci.Point2 = localEnd;
		rci.MaxFraction = 1f;
		rci.Radius = radius;
		body.FixtureTree.RayCast(_Callback, ref rci, collisionCategories, out var _, body);
		bool ret = s_hitFixture != null;
		s_condition = null;
		s_hitFixture = null;
		return ret;
		static float _Callback(RayCastInput input, Category categories, int proxyId, object userData)
		{
			Body body2 = (Body)userData;
			BodyFixtureProxy proxy = body2.FixtureTree.GetUserData(proxyId);
			Fixture fixture = proxy.Fixture;
			Transform identity = Transform.Identity;
			if (proxy.Fixture.Shape.RayCast(out var rco, ref input, ref identity, proxy.ChildIndex))
			{
				Halfling.Geometry.Vector2 point = input.Point1 + (input.Point2 - input.Point1) * rco.Fraction;
				if (s_condition == null || s_condition(fixture, point))
				{
					s_hitFixture = fixture;
					return 0f;
				}
			}
			return -1f;
		}
	}

	/// <summary>
	/// Performs a raycast from the specified start point to the specified end point, returning the fixture hit
	/// that is closest to the start point. If no fixture is hit, null will be returned.
	/// </summary>
	public static Fixture? RayCastFirst(this Body body, Halfling.Geometry.Vector2 localStart, Halfling.Geometry.Vector2 localEnd, out Halfling.Geometry.Vector2 hitPoint, out Halfling.Geometry.Vector2 hitNormal, Category collisionCategories = Category.All, float radius = 0f, Func<Fixture, Halfling.Geometry.Vector2, bool>? condition = null)
	{
		s_condition = condition;
		RayCastInput rci = default;
		rci.Point1 = localStart;
		rci.Point2 = localEnd;
		rci.MaxFraction = 1f;
		rci.Radius = radius;
		body.FixtureTree.RayCast(_Callback, ref rci, collisionCategories, out var _, body);
		Fixture ret = s_hitFixture;
		hitPoint = s_hitPoint;
		hitNormal = s_hitNormal;
		s_condition = null;
		s_hitFixture = null;
		s_hitPoint = Halfling.Geometry.Vector2.Zero;
		s_hitNormal = Halfling.Geometry.Vector2.Zero;
		return ret;
		static float _Callback(RayCastInput input, Category categories, int proxyId, object userData)
		{
			Body body2 = (Body)userData;
			BodyFixtureProxy proxy = body2.FixtureTree.GetUserData(proxyId);
			Fixture fixture = proxy.Fixture;
			Transform identity = Transform.Identity;
			if (proxy.Fixture.Shape.RayCast(out var rco, ref input, ref identity, proxy.ChildIndex))
			{
				Halfling.Geometry.Vector2 point = input.Point1 + (input.Point2 - input.Point1) * rco.Fraction;
				if (s_condition == null || s_condition(fixture, point))
				{
					s_hitFixture = fixture;
					s_hitPoint = point;
					s_hitNormal = rco.Normal;
					return rco.Fraction;
				}
			}
			return -1f;
		}
	}
}
