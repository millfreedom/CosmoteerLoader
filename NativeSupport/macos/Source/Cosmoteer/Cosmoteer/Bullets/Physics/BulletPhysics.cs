using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Scene2D;
using Halfling.Scene2D.Physics;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Manages the physics of a bullet.
/// </summary>
internal abstract class BulletPhysics : ScenePhysicsWrapper, IBulletComponent
{
	/// <summary>
	/// Contains members of Bullet that should only be called by BulletPhysics.
	/// </summary>
	public interface IBulletMembers
	{
		/// <summary>
		/// Sets the physics component of the bullet.
		/// </summary>
		BulletPhysics Physics { set; }
	}

	private readonly BulletPhysicsRules _rules;

	private Vector2 _initialFrameOfReference;

	private Time _frameOfReferenceTimeRemaining;

	/// <summary>
	/// Gets the bullet that owns this component.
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
	/// Gets the velocity of the bullet's frame of reference velocity.
	/// </summary>
	public Vector2 FrameOfReference
	{
		get
		{
			if (_frameOfReferenceTimeRemaining == Time.PositiveInfinity)
			{
				return _initialFrameOfReference;
			}
			if (_frameOfReferenceTimeRemaining <= 0f)
			{
				return Vector2.Zero;
			}
			float t = Mathx.InverseLerp(0f, _rules.FrameOfReferenceDuration.GetValue(Bullet, Bullet.EffectScale), _frameOfReferenceTimeRemaining);
			return _initialFrameOfReference * t;
		}
	}

	/// <summary>
	/// Creates a new BulletPhysics component.
	/// </summary>
	protected BulletPhysics(SimRoot sim, Bullet bullet, BulletPhysicsRules rules, Vector2 inheritedVelocity, Vector2 frameOfReference)
		: base(OnCreateBody)
	{
		if (bullet == null)
		{
			throw new ArgumentNullException("bullet");
		}
		_rules = rules;
		_initialFrameOfReference = frameOfReference;
		_frameOfReferenceTimeRemaining = rules.FrameOfReferenceDuration.GetValue(bullet, bullet.EffectScale);
		Bullet = bullet;
		((IBulletMembers)Bullet).Physics = this;
		FixedUpdateBucket = 4;
		Interpolate = true;
		float speed = bullet.Speed;
		speed += sim.Rand.Single(rules.RandomExtraSpeed.Min.GetValue(Bullet, Bullet.EffectScale), rules.RandomExtraSpeed.Max.GetValue(Bullet, Bullet.EffectScale));
		LinearVelocity = Vector2.FromAngle(bullet.Rotation) * speed + inheritedVelocity;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		LinearVelocity.GetIntegrityHash(iHash);
		AngularVelocity.GetIntegrityHash(iHash);
		Location.GetIntegrityHash(iHash);
		Rotation.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the state of this bullet component to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		writer.WriteToPath("Velocity", LinearVelocity);
		writer.WriteToPath("FrameOfReference", _initialFrameOfReference);
		writer.WriteToPath("FrameOfReferenceTimeRemaining", _frameOfReferenceTimeRemaining);
	}

	/// <summary>
	/// Reads the state of this bullet component from the specified GenericSerialReader.
	/// </summary>
	public virtual void ReadFrom(GenericSerialReader reader)
	{
		LinearVelocity = reader.ReadFromPath<Vector2>("Velocity");
		_initialFrameOfReference = reader.ReadOptionalFromPath("FrameOfReference", Vector2.Zero);
		_frameOfReferenceTimeRemaining = reader.ReadOptionalFromPath("FrameOfReferenceTimeRemaining", Time.PositiveInfinity);
	}

	/// <summary>
	/// Called to create the physics body.
	/// </summary>
	private static Body OnCreateBody(ScenePhysicsWrapper spw, Vector2 pos, Direction rot)
	{
		BulletPhysics bp = (BulletPhysics)spw;
		Body body = bp.CreateBody(pos, rot);
		body.BodyType = BodyType.Dynamic;
		body.LinearDragSolver = new ViscousLinearDragSolver(bp._rules.LinearDamping.GetValue(bp.Bullet, 1f))
		{
			BasisVelocity = bp.FrameOfReference
		};
		float angularDampingCoefficient = bp._rules.AngularDamping.GetValue(bp.Bullet, 1f);
		if (!angularDampingCoefficient.Equals(0f))
		{
			body.AngularDragSolver = new ViscousAngularDragSolver(angularDampingCoefficient);
		}
		body.SetRestitution(1f);
		body.SetCollisionCategories(Category.Cat6);
		Category collidesWith = Category.None;
		if (bp._rules.CollidesWithBullets)
		{
			collidesWith |= Category.Cat6;
		}
		body.SetCollidesWith(collidesWith);
		return body;
	}

	/// <summary>
	/// Creates the actual physics body.
	/// </summary>
	protected abstract Body CreateBody(Vector2 pos, Direction rot);

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		base.FixedUpdate(fixedUpdater, root);
		_frameOfReferenceTimeRemaining -= fixedUpdater.Interval;
		Body.LinearDragSolver.BasisVelocity = FrameOfReference;
	}
}
