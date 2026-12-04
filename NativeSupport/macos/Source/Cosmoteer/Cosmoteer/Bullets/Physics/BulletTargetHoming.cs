using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Causes the attached bullet to rotate towards its target.
/// </summary>
internal class BulletTargetHoming : BulletComponent
{
	private static readonly Angle[][] RAYCAST_ANGLES = new Angle[5][]
	{
		new Angle[1] { Angle.FromDegrees(0f) },
		new Angle[2]
		{
			Angle.FromDegrees(45f),
			Angle.FromDegrees(-45f)
		},
		new Angle[2]
		{
			Angle.FromDegrees(90f),
			Angle.FromDegrees(-90f)
		},
		new Angle[2]
		{
			Angle.FromDegrees(135f),
			Angle.FromDegrees(-135f)
		},
		new Angle[1] { Angle.FromDegrees(180f) }
	};

	[Serialize]
	private Time _delayRemaining;

	/// <summary>
	/// Gets the rules for this BulletTargetHoming component.
	/// </summary>
	public BulletTargetHomingRules Rules { get; }

	/// <summary>
	/// Creates a new BulletTargetHoming component.
	/// </summary>
	public BulletTargetHoming(Bullet bullet, BulletTargetHomingRules rules)
		: base(bullet)
	{
		Rules = rules;
		_delayRemaining = rules.Delay.GetValue(bullet, bullet.EffectScale);
		FixedUpdateBucket = -1;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_delayRemaining.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Vector2 bulletVel = Bullet.Physics.SolveLinearVelocity();
		if (Bullet.Target != null && Bullet.Target.ExistsInSim(Sim))
		{
			if (!Rules.TargetLeadPrediction || !Algorithms.TryComputeAimLocation(Bullet.Target, Bullet.Physics.Location, Vector2.Zero, bulletVel.Length, out var targetLoc, out var _))
			{
				targetLoc = Bullet.Target.DetWorldCenter;
			}
			if (_delayRemaining > 0f)
			{
				_delayRemaining -= fixedUpdater.Interval;
				Bullet.Physics.AngularVelocity = 0f;
				return;
			}
			Vector2 bulletLoc = Bullet.Physics.Location + bulletVel * (float)fixedUpdater.Interval;
			Direction bulletRot = Bullet.Physics.Rotation;
			Direction dirToTarget = bulletLoc.DirectionTo(in targetLoc);
			if (ModifyDirectionForAvoidance(bulletLoc, bulletRot, ref dirToTarget))
			{
				if (Rules.VelocityCompensation > 0f)
				{
					dirToTarget = (bulletVel - Bullet.Target.WorldVelocity).Normalize().DirectionTo(Vector2.FromAngle(dirToTarget) / Rules.VelocityCompensation);
				}
				Angle deltaAngle = bulletRot.AngleTo(dirToTarget);
				float absDeltaAngle = Mathx.Abs(deltaAngle);
				float vel = Rules.TurnVelocity.GetValue(Bullet, Bullet.EffectScale);
				Bullet.Physics.AngularVelocity = Mathx.Min(vel, absDeltaAngle / Sim.FixedUpdater.Interval) * (float)Mathx.Sign(deltaAngle);
			}
			if (Rules.ModifiesLinearVelocity)
			{
				float speed = (Bullet.Physics.LinearVelocity - Bullet.Physics.FrameOfReference).Length;
				Bullet.Physics.LinearVelocity = Bullet.Physics.FrameOfReference + Vector2.FromAngle(bulletRot) * speed;
			}
		}
		else
		{
			Bullet.Physics.AngularVelocity = 0f;
		}
	}

	/// <summary>
	/// Modifies the direction that the bullet should fly in order to avoid hitting friendly targets.
	/// </summary>
	private bool ModifyDirectionForAvoidance(Vector2 bulletLoc, Direction bulletRot, ref Direction flightDir)
	{
		if (Rules.AvoidanceRaycastDistance <= 0f)
		{
			return true;
		}
		Category categories = Category.None;
		if (Rules.AvoidsOperational)
		{
			categories |= Category.Cat2;
		}
		if (Rules.AvoidsStructural)
		{
			categories |= Category.Cat3;
		}
		Angle[][] rAYCAST_ANGLES = RAYCAST_ANGLES;
		foreach (Angle[] array in rAYCAST_ANGLES)
		{
			Direction? bestDir = null;
			Angle bestDeltaAngle = float.MaxValue;
			Angle[] array2 = array;
			foreach (Angle a in array2)
			{
				Direction d = flightDir + a;
				Angle deltaAngle = d.AngularDistanceTo(bulletRot);
				if ((float)deltaAngle < (float)bestDeltaAngle && !_Raycast(d))
				{
					bestDir = d;
					bestDeltaAngle = deltaAngle;
				}
			}
			if (bestDir.HasValue)
			{
				Direction dir = bestDir.GetValueOrDefault();
				flightDir = dir;
				return true;
			}
		}
		return false;
		bool _Raycast(Direction direction)
		{
			ref Vector2 reference = ref bulletLoc;
			Vector2 v = Vector2.FromAngle(direction);
			Vector2 v2 = v * Rules.AvoidanceRaycastDistance;
			Vector2 raycastEnd = reference + v2;
			Fixture f = Sim.PhysicsWorld.RayCastFirst(bulletLoc, raycastEnd, out v, out v2, categories);
			if (f != null)
			{
				Ship s = (Ship)f.Body.UserData;
				if (s.ExistsInSim(Sim) && s != Bullet.TargetShip)
				{
					if (s.IsJunk && !s.Rules.JunkBlocksWeaponLOS)
					{
						return Rules.AvoidsJunk;
					}
					if (Bullet.SourceShip != null && s.IsEnemiesWith(Bullet.SourceShip))
					{
						return Rules.AvoidsEnemies;
					}
					return Rules.AvoidsFriendlies;
				}
				return false;
			}
			return false;
		}
	}
}
