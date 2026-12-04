using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Bullets;

/// <summary>
/// Stores parameters needed to create new bullets.
/// </summary>
internal class BulletParams
{
	public readonly SimRoot Sim;

	public readonly Ship? SourceShip;

	public readonly Part? SourcePart;

	public readonly Vector2 SourceShipRelativePoint;

	public readonly ITarget? Target;

	public readonly Ship? TargetShip;

	public readonly Vector2 WorldLoc;

	public readonly Direction WorldRot;

	public readonly Vector2 InheritedVelocity;

	public readonly Vector2 FrameOfReference;

	public readonly Time SpawnedAt;

	public readonly float HealthFraction;

	public readonly float EffectScale;

	/// <summary>
	/// Creates a new BulletParams.
	/// </summary>
	public BulletParams(SimRoot sim, Ship? sourceShip, Part? sourcePart, Vector2 sourceShipRelativePoint, ITarget? target, Ship? targetShip, Vector2 worldLoc, Direction worldRot, Vector2 inheritedVelocity, Vector2 frameOfReference, Time spawnedAt, float healthFraction = 1f, float effectScale = 1f)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		Sim = sim;
		SourceShip = sourceShip;
		SourcePart = sourcePart;
		SourceShipRelativePoint = sourceShipRelativePoint;
		Target = target;
		TargetShip = targetShip;
		WorldLoc = worldLoc;
		WorldRot = worldRot;
		InheritedVelocity = inheritedVelocity;
		FrameOfReference = frameOfReference;
		SpawnedAt = spawnedAt;
		HealthFraction = healthFraction;
		EffectScale = effectScale;
	}
}
