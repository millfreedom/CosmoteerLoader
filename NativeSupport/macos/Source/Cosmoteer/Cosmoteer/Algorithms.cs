using System;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;

namespace Cosmoteer;

/// <summary>
/// Contains various algorithmic methods.
/// </summary>
internal static class Algorithms
{
	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target in world space.</param>
	/// <param name="targetVel">The velocity of the target in world space.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(Vector2 targetPos, Vector2 targetVel, Vector2 shooterPos, Vector2 shooterVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		if (delay > 0f)
		{
			PredictTargetPosition(ref targetPos, targetVel, delay);
			PredictTargetPosition(ref shooterPos, shooterVel, delay);
		}
		Vector2 relativePos = targetPos - shooterPos;
		Vector2 relativeVel = targetVel - shooterVel;
		if (!TryComputeImpactTime(relativePos, relativeVel, projectileSpeed, out time))
		{
			aimloc = default;
			return false;
		}
		PredictTargetPosition(ref targetPos, relativeVel, time);
		aimloc = targetPos;
		time += delay;
		return true;
	}

	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target in world space.</param>
	/// <param name="targetCenter">The center of the target around which its position rotates according to its angular velocity</param>
	/// <param name="targetVel">The velocity of the target in world space.</param>
	/// <param name="targetAngVel">The angular velocity of the target.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(Vector2 targetPos, Vector2 targetCenter, Vector2 targetVel, float targetAngVel, Vector2 shooterPos, Vector2 shooterVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		if (delay > 0f)
		{
			PredictTargetPosition(ref targetPos, ref targetCenter, targetVel, targetAngVel, delay);
			PredictTargetPosition(ref shooterPos, shooterVel, delay);
		}
		Vector2 relativePos = targetPos - shooterPos;
		Vector2 relativeVel = targetVel - shooterVel;
		if (!TryComputeImpactTime(relativePos, relativeVel, projectileSpeed, out time))
		{
			aimloc = default;
			return false;
		}
		PredictTargetPosition(ref targetPos, ref targetCenter, relativeVel, targetAngVel, time);
		aimloc = targetPos;
		time += delay;
		return true;
	}

	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target in world space.</param>
	/// <param name="targetVel">The velocity of the target in world space.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterCenter">The center of the shooter around which its position rotates according to its angular velocity.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="shooterAngVel">The angular velocity of the shooter.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(Vector2 targetPos, Vector2 targetVel, Vector2 shooterPos, Vector2 shooterCenter, Vector2 shooterVel, float shooterAngVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		if (delay > 0f)
		{
			PredictTargetPosition(ref targetPos, targetVel, delay);
			PredictTargetPosition(ref shooterPos, ref shooterCenter, shooterVel, shooterAngVel, delay);
		}
		Vector2 shooterOffset = shooterPos - shooterCenter;
		shooterVel.X -= shooterAngVel * shooterOffset.Y;
		shooterVel.Y += shooterAngVel * shooterOffset.X;
		Vector2 relativePos = targetPos - shooterPos;
		Vector2 relativeVel = targetVel - shooterVel;
		if (!TryComputeImpactTime(relativePos, relativeVel, projectileSpeed, out time))
		{
			aimloc = default;
			return false;
		}
		PredictTargetPosition(ref targetPos, relativeVel, time);
		aimloc = targetPos;
		time += delay;
		return true;
	}

	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target in world space.</param>
	/// <param name="targetCenter">The center of the target around which its position rotates according to its angular velocity</param>
	/// <param name="targetVel">The velocity of the target in world space.</param>
	/// <param name="targetAngVel">The angular velocity of the target.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterCenter">The center of the shooter around which its position rotates according to its angular velocity.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="shooterAngVel">The angular velocity of the shooter.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(Vector2 targetPos, Vector2 targetCenter, Vector2 targetVel, float targetAngVel, Vector2 shooterPos, Vector2 shooterCenter, Vector2 shooterVel, float shooterAngVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		if (delay > 0f)
		{
			PredictTargetPosition(ref targetPos, ref targetCenter, targetVel, targetAngVel, delay);
			PredictTargetPosition(ref shooterPos, ref shooterCenter, shooterVel, shooterAngVel, delay);
		}
		Vector2 shooterOffset = shooterPos - shooterCenter;
		shooterVel.X -= shooterAngVel * shooterOffset.Y;
		shooterVel.Y += shooterAngVel * shooterOffset.X;
		Vector2 relativePos = targetPos - shooterPos;
		Vector2 relativeVel = targetVel - shooterVel;
		if (!TryComputeImpactTime(relativePos, relativeVel, projectileSpeed, out time))
		{
			aimloc = default;
			return false;
		}
		PredictTargetPosition(ref targetPos, ref targetCenter, relativeVel, targetAngVel, time);
		aimloc = targetPos;
		time += delay;
		return true;
	}

	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="target">The target being aimed at.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(ITarget target, Vector2 shooterPos, Vector2 shooterVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		return TryComputeAimLocation(target.DetWorldCenter, target.WorldCenterOfMass, target.WorldVelocity, target.AngularVelocity, shooterPos, shooterVel, projectileSpeed, out aimloc, out time, delay);
	}

	/// <summary>
	/// Attempts to compute the location at which a weapon should aim to hit a moving target.
	/// </summary>
	/// <param name="target">The target being aimed at.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterCenter">The center of the shooter around which its position rotates according to its angular velocity.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="shooterAngVel">The angular velocity of the shooter.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="aimloc">The location at which the shooter should aim.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target, including the delay</param>
	/// <param name="delay">The delay before the projectile starts moving.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeAimLocation(ITarget target, Vector2 shooterPos, Vector2 shooterCenter, Vector2 shooterVel, float shooterAngVel, float projectileSpeed, out Vector2 aimloc, out float time, float delay = 0f)
	{
		return TryComputeAimLocation(target.DetWorldCenter, target.WorldCenterOfMass, target.WorldVelocity, target.AngularVelocity, shooterPos, shooterCenter, shooterVel, shooterAngVel, projectileSpeed, out aimloc, out time, delay);
	}

	/// <summary>
	/// Attempts to compute the time it will take a projectile to reach a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target in world space.</param>
	/// <param name="targetVel">The velocity of the target in world space.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeImpactTime(Vector2 targetPos, Vector2 targetVel, Vector2 shooterPos, Vector2 shooterVel, float projectileSpeed, out float time)
	{
		return TryComputeImpactTime(targetPos - shooterPos, targetVel - shooterVel, projectileSpeed, out time);
	}

	/// <summary>
	/// Attempts to compute the time it will take a projectile to reach a moving target.
	/// </summary>
	/// <param name="target">The target being aimed at.</param>
	/// <param name="shooterPos">The position of the shooter in world space.</param>
	/// <param name="shooterVel">The velocity of the shooter in world space. The projectile is assumed to inherit this velocity.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly, not including the inherited shooter velocity.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeImpactTime(ITarget target, Vector2 shooterPos, Vector2 shooterVel, float projectileSpeed, out float time)
	{
		return TryComputeImpactTime(target.DetWorldCenter - shooterPos, target.WorldVelocity - shooterVel, projectileSpeed, out time);
	}

	/// <summary>
	/// Attempts to compute the time it will take a projectile to reach a moving target.
	/// </summary>
	/// <param name="targetPos">The position of the target relative to the shooter.</param>
	/// <param name="targetVel">The velocity of the target relative to the shooter.</param>
	/// <param name="projectileSpeed">The speed at which the projectile will fly.</param>
	/// <param name="time">The computed time (in seconds) that it will take for the projectile to reach the target.</param>
	/// <returns>True if the projectile can hit the target, otherwise false.</returns>
	public static bool TryComputeImpactTime(Vector2 targetPos, Vector2 targetVel, float projectileSpeed, out float time)
	{
		float a = projectileSpeed.Squared() - targetVel.LengthSquared;
		float b = targetPos.Dot(in targetVel);
		float c = targetPos.LengthSquared;
		float d = b.Squared() + a * c;
		if (d >= 0f)
		{
			time = (b + Mathx.Sqrt(d)) / a;
			if (time >= 0f)
			{
				return !float.IsPositiveInfinity(time);
			}
			return false;
		}
		time = 0f;
		return false;
	}

	/// <summary>
	/// Predicts a target's movement over the specified amount of time.
	/// </summary>
	/// <param name="targetPos">The position of the target.</param>
	/// <param name="targetVel">The velocity of the target.</param>
	/// <param name="time">The amount of time during which the target will be moving.</param>
	public static void PredictTargetPosition(ref Vector2 targetPos, Vector2 targetVel, float time)
	{
		targetPos += targetVel * time;
	}

	/// <summary>
	/// Predicts a target's movement over the specified amount of time.
	/// </summary>
	/// <param name="targetPos">The position of the target.</param>
	/// <param name="targetCenter">The center of the target around which the position rotates by its angular velocity.</param>
	/// <param name="targetVel">The velocity of the target.</param>
	/// <param name="targetAngVel">The angular velocity of the target around its center.</param>
	/// <param name="time">The amount of time during which the target will be moving.</param>
	public static void PredictTargetPosition(ref Vector2 targetPos, ref Vector2 targetCenter, Vector2 targetVel, float targetAngVel, float time)
	{
		Vector2 posOffset = targetPos - targetCenter;
		targetCenter += targetVel * time;
		targetPos = targetCenter + posOffset.RotateAroundOrigin(targetAngVel * time);
	}

	/// <summary>
	/// Separates a collection of circles until none are overlapping.
	/// </summary>
	/// <param name="count">The number of circles that should be moved to not overlap with any other circles.</param>
	/// <param name="getCircle">A function that returns the circle for the object at the specified index.</param>
	/// <param name="setCenter">A function that sets the center of a circle. Future calls to getCircle should reflect the updated center.</param>
	/// <param name="getNormal">A function that returns the normal vector from one object to another.</param>
	/// <param name="buffer">The amount of extra space to insert between circles.</param>
	public static void SeparateCircles(Rand rand, int count, Func<int, Circle> getCircle, Action<int, Vector2> setCenter, Func<int, int, Vector2> getNormal, float buffer = 0.01f)
	{
		SeparateCircles(rand, count, 0, getCircle, setCenter, getNormal, buffer);
	}

	/// <summary>
	/// Separates a collection of circles until none are overlapping.
	/// </summary>
	/// <param name="moveableCount">The number of circles that can be moved and shouldn't overlap with any other circles.</param>
	/// <param name="unmoveableCount">The number of additional circles that can't be moved but should still cause moveable circles to be moved.</param>
	/// <param name="getCircle">A function that returns the circle for the object at the specified index. Moveable circles should have lower indexes than unmoveable circles.</param>
	/// <param name="setCenter">A function that sets the center of a moveable circle. Future calls to getCircle should reflect the updated center.</param>
	/// <param name="getNormal">A function that returns the normal vector from one object to another.</param>
	/// <param name="buffer">The amount of extra space to insert between circles.</param>
	public static void SeparateCircles(Rand rand, int moveableCount, int unmoveableCount, Func<int, Circle> getCircle, Action<int, Vector2> setCenter, Func<int, int, Vector2> getNormal, float buffer = 0.01f)
	{
		if (getCircle == null)
		{
			throw new ArgumentNullException("getCircle");
		}
		if (setCenter == null)
		{
			throw new ArgumentNullException("setCenter");
		}
		if (getNormal == null)
		{
			throw new ArgumentNullException("getNormal");
		}
		if (moveableCount < 0)
		{
			throw new ArgumentOutOfRangeException("moveableCount");
		}
		if (unmoveableCount < 0)
		{
			throw new ArgumentOutOfRangeException("unmoveableCount");
		}
		int totalCount = moveableCount + unmoveableCount;
		using TempList<Vector2> velocities = TempList<Vector2>.Alloc();
		using TempList<float> randomAmounts = TempList<float>.Alloc();
		for (int i = 0; i < moveableCount; i++)
		{
			velocities.Add(Vector2.Zero);
			randomAmounts.Add(0f);
		}
		bool hasAnyOverlaps;
		do
		{
			hasAnyOverlaps = false;
			for (int j = 0; j < moveableCount; j++)
			{
				Vector2 velocity = Vector2.Zero;
				bool hasOverlap = false;
				Circle c1 = getCircle(j);
				for (int k = 0; k < totalCount; k++)
				{
					if (k == j)
					{
						continue;
					}
					Circle c2 = getCircle(k);
					float sqrDist = c1.Center.DistanceSquaredTo(in c2.Center);
					float totalRadius = c1.Radius + c2.Radius;
					if (!(sqrDist < totalRadius.Squared()))
					{
						continue;
					}
					hasAnyOverlaps = true;
					hasOverlap = true;
					float dist = Mathx.Sqrt(sqrDist);
					float t = 1f - dist / totalRadius;
					Vector2 normal;
					if (dist > 0f)
					{
						normal = (c1.Center - c2.Center).Normalize();
					}
					else
					{
						normal = getNormal(k, j);
						if (normal == Vector2.Zero)
						{
							normal = Vector2.FromAngle(rand.Angle());
						}
					}
					velocity += Mathx.Max(t * 0.25f, 0.1f) * totalRadius * normal;
				}
				if (hasOverlap)
				{
					float randomAmount = randomAmounts[j];
					velocity += Vector2.FromAngle(rand.Angle()) * randomAmount;
					randomAmounts[j] = randomAmount + 1f;
				}
				else
				{
					randomAmounts[j] = 0f;
				}
				velocities[j] = velocity;
			}
			if (hasAnyOverlaps)
			{
				for (int l = 0; l < moveableCount; l++)
				{
					Vector2 velocity2 = velocities[l];
					Vector2 center = getCircle(l).Center;
					center += velocity2;
					setCenter(l, center);
				}
			}
		}
		while (hasAnyOverlaps);
	}
}
