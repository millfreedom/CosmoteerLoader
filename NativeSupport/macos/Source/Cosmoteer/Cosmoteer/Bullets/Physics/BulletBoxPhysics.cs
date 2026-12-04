using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Implements BulletPhysics using a box collider.
/// </summary>
internal class BulletBoxPhysics : BulletPhysics
{
	private readonly BulletBoxPhysicsRules _rules;

	/// <summary>
	/// Creates a new BulletBoxPhysics component.
	/// </summary>
	public BulletBoxPhysics(SimRoot sim, Bullet bullet, BulletBoxPhysicsRules rules, Vector2 inheritedVelocity, Vector2 frameOfReference)
		: base(sim, bullet, rules, inheritedVelocity, frameOfReference)
	{
		_rules = rules;
	}

	/// <summary>
	/// Creates the actual physics body.
	/// </summary>
	protected override Body CreateBody(Vector2 pos, Direction rot)
	{
		return Sim.PhysicsWorld.CreateRectangle(_rules.Size.X, _rules.Size.Y, _rules.Density, pos, rot);
	}
}
