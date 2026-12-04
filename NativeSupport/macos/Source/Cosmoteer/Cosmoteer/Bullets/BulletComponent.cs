using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Bullets;

/// <summary>
/// The base class for components that can be attached to bullets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class BulletComponent : SceneComponent, IBulletComponent
{
	/// <summary>
	/// Gets the Bullet to which this component is attached.
	/// </summary>
	public Bullet Bullet { get; }

	/// <summary>
	/// Returns the simulation that contains the bullet, or null if it is not contained by a simulation.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Returns the game that contains the bullet, or null if it is not contained by a game.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Initializes a new BulletComponent.
	/// </summary>
	protected BulletComponent(Bullet bullet)
	{
		if (bullet == null)
		{
			throw new ArgumentNullException("bullet");
		}
		Bullet = bullet;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Writes the state of this bullet component to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the state of this bullet component from the specified GenericSerialReader.
	/// </summary>
	public virtual void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Returns the collision point where a bullet projectile (ourFixture) impacted with another object (theirFixture).
	/// </summary>
	protected Vector2 GetWorldCollisionPoint(Fixture ourFixture, Fixture theirFixture)
	{
		RayCastInput input = default;
		input.Point1 = ourFixture.Body.Position + (theirFixture.Body.LinearVelocity - ourFixture.Body.LinearVelocity) * Mathx.Min(Sim.FixedUpdater.Interval, Bullet.Lifetime);
		input.Point2 = ourFixture.Body.Position;
		input.MaxFraction = 2f;
		input.Radius = 0f;
		if (theirFixture.RayCast(out var output, ref input, 0))
		{
			return (1f - output.Fraction) * input.Point1 + output.Fraction * input.Point2;
		}
		return ourFixture.Body.WorldCenter;
	}
}
