using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Causes a bullet to switch targets to another target on the same ship when its current target is destroyed.
/// </summary>
internal class BulletSameShipRetarget : BulletComponent
{
	/// <summary>
	/// Creates a new BulletSameShipRetarget component.
	/// </summary>
	public BulletSameShipRetarget(Bullet bullet)
		: base(bullet)
	{
		FixedUpdateBucket = -3;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (Bullet.Target != null && !Bullet.Target.ExistsInSim(Sim) && Bullet.TargetShip != null && Bullet.TargetShip.ExistsInSim(Sim))
		{
			Bullet.Target = Bullet.TargetShip.Parts[Sim.Rand.Int32(0, Bullet.TargetShip.Parts.Count - 1)];
		}
	}
}
