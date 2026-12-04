using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Physics;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A weapon emitter that emits bullets.
/// </summary>
internal class BulletEmitter : Emitter
{
	private struct BulletOffsetData(Bullet bullet, Vector2 initialPosition, float offsetTime, int spawnTick)
	{
		public Bullet Bullet { get; } = bullet;

		public Vector2 InitialPosition { get; } = initialPosition;

		public float RemainingOffsetTime { get; set; } = offsetTime;

		public int SpawnTick { get; } = spawnTick;
	}

	private List<BulletOffsetData>? _bulletOffsets = new List<BulletOffsetData>();

	/// <summary>
	/// Gets the rules for this BulletEmitter.
	/// </summary>
	public new BulletEmitterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletEmitterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new BulletEmitter.
	/// </summary>
	public BulletEmitter(BulletEmitterRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
	/// </summary>
	/// <returns>True if the weapon can hit the target, otherwise false.</returns>
	public override bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc)
	{
		float time;
		if (Rules.TargetLeadPrediction)
		{
			return Algorithms.TryComputeAimLocation(target, GetWorldSpawnLoc(), Ship.Physics.Body.WorldCenter, Ship.Physics.Body.LinearVelocity, Ship.Physics.Body.AngularVelocity, _GetBulletSpeed(), out aimLoc, out time, considerDelay ? GetFireDelay() : ((Time)0f));
		}
		aimLoc = target.DetWorldCenter;
		return true;
		float _GetBulletSpeed()
		{
			if (Rules.Bullet.Speed.IsRanged)
			{
				float minSpeed = Rules.Bullet.Speed.Min.GetValue(Part, 1f);
				float maxSpeed = Rules.Bullet.Speed.Max.GetValue(Part, 1f);
				return (minSpeed + maxSpeed) / 2f;
			}
			return Rules.Bullet.Speed.Min.GetValue(Part, 1f);
		}
	}

	/// <summary>
	/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.BulletEmitter.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
	/// </summary>
	public override bool AimLocationLeadsTarget()
	{
		return Rules.TargetLeadPrediction;
	}

	protected override void OnPartAttached()
	{
		Ship.Parts.RegisterUpdateCallback(-1, UpdateBulletOffsetsBeforeUpdate);
	}

	protected override void OnPartDetaching()
	{
		Ship.Parts.UnregisterUpdateCallback(-1, UpdateBulletOffsetsBeforeUpdate);
	}

	/// <summary>
	/// Emits an armament.
	/// </summary>
	protected override void Emit(float burstProgress)
	{
		bool hasTimeOffset = Rules.TriggerValueIsShotOffsetTime && DeltaTimeOffset > 0f;
		Vector2 worldSpawnLoc = GetWorldSpawnLoc();
		Vector2 frameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldSpawnLoc);
		ITarget target = GetFireTarget(checkProhibited: true);
		int minPellets = Rules.Pellets.Min.GetValue(Part, 1f);
		int maxPellets = Rules.Pellets.Max.GetValue(Part, 1f);
		int pellets = Rand.Int32(minPellets, maxPellets);
		Angle minPelletSpread = Rules.PelletSpread?.Min.GetValue(Part, 1f) ?? ((Angle)0f);
		Angle maxPelletSpread = Rules.PelletSpread?.Max.GetValue(Part, 1f) ?? ((Angle)0f);
		Angle minSpread = Rules.Spread.Min.GetValue(Part, 1f);
		Angle maxSpread = Rules.Spread.Max.GetValue(Part, 1f);
		Angle baseDirOffset = (Rules.EvenSpread ? ((Angle)((float)minSpread + burstProgress * ((float)maxSpread - (float)minSpread))) : Rand.Angle(minSpread, maxSpread));
		for (int i = 0; i < pellets; i++)
		{
			Angle pelletDirOffset = ((!Rules.PelletSpread.HasValue || pellets == 1) ? ((Angle)0f) : _GetPelletSpread(i));
			Direction worldSpawnDir = GetWorldSpawnDir() + baseDirOffset + pelletDirOffset;
			Vector2 spawnLoc = worldSpawnLoc;
			float? antiPhasingRaycastDistance = Rules.AntiPhasingRaycastDistance;
			if (antiPhasingRaycastDistance.HasValue)
			{
				float raycastDist = antiPhasingRaycastDistance.GetValueOrDefault();
				ref Vector2 reference = ref worldSpawnLoc;
				Vector2 v = Vector2.FromAngle(worldSpawnDir);
				Vector2 raycastStart = reference - v * raycastDist;
				Category cat = (Rules.AntiPhasingRaycastIgnoreLowCollisions ? Category.Cat5 : Category.Cat2);
				Fixture hitFixture = Sim.PhysicsWorld.RayCastFirst(raycastStart, worldSpawnLoc, out var hitPoint, out v, cat);
				if (hitFixture != null)
				{
					spawnLoc = hitPoint;
				}
			}
			BulletParams bp = new BulletParams(Sim, Ship, Part, ShipLocation, target, GetShipTarget(checkProhibited: true), spawnLoc, worldSpawnDir, frameOfReference, frameOfReference, hasTimeOffset ? (Sim.LogicalTime + DeltaTimeOffset) : Sim.LogicalTime);
			Bullet bullet = new Bullet(Rules.Bullet, bp, Part.Buffs);
			Sim.Bullets.Add(bullet);
			if (hasTimeOffset)
			{
				_AddFakeEmissionTimeOffset(bullet);
			}
		}
		void _AddFakeEmissionTimeOffset(Bullet bullet2)
		{
			Vector2 resetToVelocity = bullet2.Physics.SolveLinearVelocity();
			float speed = bullet2.Speed;
			float offsetDistance = speed * DeltaTimeOffset;
			float offsetSpeed = offsetDistance / Sim.FixedUpdater.Interval;
			Vector2 rotationVector = Vector2.FromAngle(bullet2.Rotation);
			bullet2.RenderingEnabled = false;
			BulletPhysics physics = bullet2.Physics;
			physics.LinearVelocity += rotationVector * (0f - offsetSpeed);
			bullet2.Physics.AfterFixedUpdate += _ResetBulletVelocity;
			if (_bulletOffsets == null)
			{
				_bulletOffsets = new List<BulletOffsetData>();
			}
			_bulletOffsets.Add(new BulletOffsetData(bullet2, worldSpawnLoc, DeltaTimeOffset, Sim.Tick));
			void _ResetBulletVelocity(object? sender, FixedUpdateEventArgs e)
			{
				bullet2.Physics.LinearVelocity = resetToVelocity;
				bullet2.Physics.AfterFixedUpdate -= _ResetBulletVelocity;
			}
		}
		float _GetPelletProgress(int pellet)
		{
			if (pellets <= 1)
			{
				return 0.5f;
			}
			return (float)pellet / (float)(pellets - 1);
		}
		Angle _GetPelletSpread(int pellet)
		{
			if (!Rules.EvenPelletSpread)
			{
				return Rand.Angle(minPelletSpread, maxPelletSpread);
			}
			return (float)minPelletSpread + _GetPelletProgress(pellet) * ((float)maxPelletSpread - (float)minPelletSpread);
		}
	}

	private void UpdateBulletOffsetsBeforeUpdate(SceneRoot root)
	{
		for (int i = _bulletOffsets.Count - 1; i >= 0; i--)
		{
			BulletOffsetData offset = _bulletOffsets[i];
			offset.RemainingOffsetTime -= Sim.Clock.DeltaTime;
			if (offset.RemainingOffsetTime > 0f)
			{
				_bulletOffsets[i] = offset;
			}
			else
			{
				Vector2 lerpEnd = offset.Bullet.Physics.Location;
				Vector2 endToStart = offset.InitialPosition - lerpEnd;
				float tValue = root.FixedUpdater.TValue;
				Vector2 adjustedLerpStart = lerpEnd + endToStart / (1f - tValue);
				if (Sim.Tick - offset.SpawnTick == 0)
				{
					offset.Bullet.Physics.SetInterpolatingFrom(adjustedLerpStart, offset.Bullet.Rotation);
					offset.Bullet.Physics.Interpolate = true;
				}
				offset.Bullet.RenderingEnabled = true;
				_bulletOffsets.RemoveAt(i);
			}
		}
	}
}
