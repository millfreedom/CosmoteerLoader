using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Implements BulletPhysics using a circular collider.
/// </summary>
internal class BulletCirclePhysics : BulletPhysics
{
	private readonly BulletCirclePhysicsRules _rules;

	/// <summary>
	/// Creates a new BulletCirclePhysics component.
	/// </summary>
	public BulletCirclePhysics(SimRoot sim, Bullet bullet, BulletCirclePhysicsRules rules, Vector2 inheritedVelocity, Vector2 frameOfReference)
		: base(sim, bullet, rules, inheritedVelocity, frameOfReference)
	{
		_rules = rules;
	}

	/// <summary>
	/// Creates the actual physics body.
	/// </summary>
	protected override Body CreateBody(Vector2 pos, Direction rot)
	{
		return Sim.PhysicsWorld.CreateCircle(_rules.Radius, _rules.Density, pos, rot);
	}
}
