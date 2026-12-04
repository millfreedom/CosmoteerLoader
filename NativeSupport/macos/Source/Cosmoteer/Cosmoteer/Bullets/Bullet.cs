using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using Cosmoteer.Bullets.Physics;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects.ParticleUpdaters;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Bullets;

/// <summary>
/// Encapsulates a single bullet in the scene and all the components contained therein.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class Bullet : SceneNode, ITarget, IGenericSerializable, BulletPhysics.IBulletMembers
{
	private readonly Dictionary<ID<BulletComponentRules>, IBulletComponent> _componentsByID = new Dictionary<ID<BulletComponentRules>, IBulletComponent>();

	private Vector2? _destructionCollisionPoint;

	/// <summary>
	/// Gets this bullet's rules.
	/// </summary>
	public BulletRules Rules { get; }

	/// <summary>
	/// Gets the simulation that contains this bullet, or null if it is not contained by a simulation.
	/// </summary>
	public SimRoot? Sim => Root as SimRoot;

	/// <summary>
	/// Gets the sub-components of this part.
	/// </summary>
	public ReadOnlyDictionary<ID<BulletComponentRules>, IBulletComponent> ComponentsByID { get; }

	/// <summary>
	/// Gets this bullet's physics component.
	/// </summary>
	public BulletPhysics Physics { get; private set; }

	/// <summary>
	/// Sets the physics component of the bullet.
	/// </summary>
	BulletPhysics BulletPhysics.IBulletMembers.Physics
	{
		set
		{
			if (Physics != null)
			{
				throw new InvalidOperationException("Bullets can only have one physics component.");
			}
			Physics = value;
		}
	}

	/// <summary>
	/// The base speed of the bullet.
	/// </summary>
	public float Speed { get; }

	/// <summary>
	/// Gets or sets the ship that fired this Bullet.
	/// </summary>
	public Ship? SourceShip { get; }

	/// <summary>
	/// Gets or sets the part that fired this Bullet.
	/// </summary>
	public Part? SourcePart { get; }

	/// <summary>
	/// Gets or sets the point relative to SourceShip at which this Bullet was fired.
	/// </summary>
	public Vector2 SourceShipRelativePoint { get; }

	/// <summary>
	/// Gets or sets the part that this bullet is targeting, or null if it is not targeting a part.
	/// </summary>
	public ITarget? Target { get; set; }

	/// <summary>
	/// Gets or sets the ship that this bullet is targeting, or null if it is not targeting a ship.
	/// </summary>
	public Ship? TargetShip { get; set; }

	/// <summary>
	/// Gets any buffs applied to this bullet and its components and effects.
	/// May be null if there are no buffs.
	/// </summary>
	public Dictionary<BuffType, float>? Buffs { get; }

	/// <summary>
	/// The effect scale value the bullet was initialized with.
	/// </summary>
	public float EffectScale { get; }

	/// <summary>
	/// Gets the time at which this bullet was spawned.
	/// </summary>
	public Time SpawnedAt { get; }

	/// <summary>
	/// Gets the amount of time that this bullet has been alive.
	/// </summary>
	public Time Lifetime => Sim.LogicalTime - SpawnedAt;

	/// <summary>
	/// The number of 'destruction marks' on this bullet.
	/// </summary>
	public int MarkedForDestructionCounter { get; private set; }

	/// <summary>
	/// Gets whether this bullet has been marked for destruction at the end of the frame.
	/// </summary>
	public bool IsMarkedForDestruction => MarkedForDestructionCounter > 0;

	/// <summary>
	/// Gets the particle barrier ID to use for particles spawned by this bullet.
	/// </summary>
	public ushort ParticleBarrierID { get; }

	/// <summary>
	/// Returns whether this bullet should be rendered.
	/// </summary>
	public bool ShouldRender
	{
		get
		{
			if (!_destructionCollisionPoint.HasValue)
			{
				return RenderingEnabled;
			}
			if (RenderingEnabled)
			{
				return Location.DistanceSquaredTo(Physics.Location) > _destructionCollisionPoint.Value.DistanceSquaredTo(Physics.Location);
			}
			return false;
		}
	}

	public bool RenderingEnabled { get; set; } = true;

	Vector2 ITarget.DetWorldCenter => Physics.Body.Position;

	Vector2 ITarget.WorldCenter => WorldLocation;

	Direction ITarget.DetWorldRotation => (Direction)Physics.Body.Rotation;

	Vector2 ITarget.WorldVelocity => Physics.Body.LinearVelocity;

	Vector2 ITarget.WorldAcceleration => Physics.Body.LinearAcceleration;

	Angle ITarget.AngularVelocity => Physics.Body.AngularVelocity;

	Angle ITarget.AngularAcceleration => Angle.Zero;

	Vector2 ITarget.WorldCenterOfMass => Physics.Body.WorldCenter;

	ILinearDragSolver? ITarget.LinearDragSolver => Physics.Body?.LinearDragSolver;

	IAngularDragSolver? ITarget.AngularDragSolver => Physics.Body?.AngularDragSolver;

	Ship? ITarget.Ship => null;

	int? ITarget.IsHiddenToSight => null;

	/// <summary>
	/// Creates a new bullet.
	/// </summary>
	public Bullet(BulletRules rules, BulletParams bp, IReadOnlyDictionary<BuffType, float>? buffs, bool isNew = true)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (bp == null)
		{
			throw new ArgumentNullException("bp");
		}
		Rules = rules;
		ComponentsByID = new ReadOnlyDictionary<ID<BulletComponentRules>, IBulletComponent>(_componentsByID);
		SourceShip = bp.SourceShip;
		SourcePart = bp.SourcePart;
		SourceShipRelativePoint = bp.SourceShipRelativePoint;
		SpawnedAt = bp.SpawnedAt;
		EffectScale = bp.EffectScale;
		if (!rules.ForgetTarget)
		{
			Target = bp.Target;
			TargetShip = bp.TargetShip;
		}
		Location = bp.WorldLoc;
		Rotation = bp.WorldRot;
		ParticleBarrierID = ParticleBarrier.AllocBarrier();
		if (buffs != null && rules.ReceivableBuffs != null)
		{
			foreach (KeyValuePair<BuffType, float> kvp in buffs)
			{
				if (rules.ReceivableBuffs.Contains(kvp.Key))
				{
					if (Buffs == null)
					{
						Buffs = new Dictionary<BuffType, float>();
					}
					Buffs.Add(kvp.Key, kvp.Value);
				}
			}
		}
		if (Rules.Speed.IsRanged)
		{
			float minSpeed = Rules.Speed.Min.GetValue(this, EffectScale);
			float maxSpeed = Rules.Speed.Max.GetValue(this, EffectScale);
			Speed = bp.Sim.Rand.Single(minSpeed, maxSpeed);
		}
		else
		{
			Speed = Rules.Speed.Min.GetValue(this, EffectScale);
		}
		foreach (BulletComponentRules bcr in rules.Components)
		{
			bcr.AddComponents(bp.Sim, this, _componentsByID, bp);
		}
		if (Physics == null)
		{
			throw new InvalidOperationException("Bullet must have a physics component.");
		}
		if (isNew && rules.RandomRotation)
		{
			Rotation = bp.Sim.Rand.Direction();
		}
		Unparented += delegate
		{
			Target = null;
		};
	}

	/// <summary>
	/// Deserializes a new Bullet from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected Bullet(GenericSerialReader reader)
		: this(LoadRules(reader), new BulletParams(SerialState.CurrentOperation.GetCustomObject<SimRoot>(), reader.ReadOptionalFromPath<Ship>("SourceShip", null), reader.ReadOptionalFromPath<Part>("SourcePart", null), reader.ReadOptionalFromPath<Vector2>("SourceShipRelativePoint", default), reader.ReadOptionalFromPath<ITarget>("Target", null), reader.ReadOptionalFromPath<Ship>("TargetShip", null), reader.ReadFromPath<Vector2>("Location"), reader.ReadOptionalFromPath("Rotation", Direction.Zero), Vector2.Zero, Vector2.Zero, reader.ReadOptionalFromPath("SpawnedAt", Time.Zero), 1f, reader.ReadOptionalFromPath("EffectScale", 1f)), null, isNew: false)
	{
		if (reader.TryReadFromPath<Dictionary<ID<BuffType>, float>>("Buffs", out var buffs))
		{
			foreach (KeyValuePair<ID<BuffType>, float> kvp in buffs)
			{
				if (GameApp.Rules.Buffs.TryGetValue(kvp.Key, out BuffType buffType))
				{
					if (Buffs == null)
					{
						Buffs = new Dictionary<BuffType, float>();
					}
					Buffs.Add(buffType, kvp.Value);
				}
			}
		}
		GenericSerialReader componentsReader = reader.GetReaderForPath("Components");
		foreach (var (id, bc) in _componentsByID)
		{
			if (componentsReader.TryGetReaderForPath(id.ToString(), out GenericSerialReader componentReader))
			{
				bc.ReadFrom(componentReader);
			}
		}
	}

	/// <summary>
	/// Generates the integrity hash for this bullet.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		foreach (IBulletComponent bc in _componentsByID.Values)
		{
			bc.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Causes this Bullet to be removed from the game before the next fixed-update tick.
	/// </summary>
	/// <param name="setBarrier">If true, then a barrier will be set at the point of death to remove any particles that go past it.</param>
	public void MarkForDestruction(Vector2? collisionPoint, bool setBarrier, bool increaseCounter = false)
	{
		Vector2? destructionCollisionPoint = _destructionCollisionPoint;
		if (!destructionCollisionPoint.HasValue)
		{
			_destructionCollisionPoint = collisionPoint;
		}
		if (IsMarkedForDestruction)
		{
			if (increaseCounter)
			{
				MarkedForDestructionCounter++;
			}
			return;
		}
		MarkedForDestructionCounter++;
		Root.AddOneTimePreFixedUpdateCallback(delegate
		{
			if (setBarrier)
			{
				ParticleBarrier.SetBarrier(ParticleBarrierID, _destructionCollisionPoint ?? Location, Vector2.FromAngle(Rotation));
			}
			Sim?.Bullets.Remove(this);
		});
	}

	/// <summary>
	/// Returns whether this bullet should be targeted by the specified ship's weapons.
	/// </summary>
	public bool ShouldBeTargetedBy(Ship ship)
	{
		if (SourceShip == null)
		{
			return true;
		}
		if (SourceShip == ship)
		{
			return false;
		}
		if (Sim.Mode.AreAllies(ship.Metadata.PlayerIndex, SourceShip.Metadata.PlayerIndex))
		{
			return false;
		}
		return Sim.Mode.CanDamage(SourceShip.Metadata.PlayerIndex, ship.Metadata.PlayerIndex, null, TargetShip == ship, isSameShip: false);
	}

	/// <summary>
	/// Returns whether this Bullet is within sight of any of the specified team's ships.
	/// </summary>
	public bool IsWithinSightOfTeam(int team)
	{
		if (team == -5)
		{
			return true;
		}
		return Sim.Ships.TeamSightCirclesIntersectWith(team, Physics.Location, deterministic: true);
	}

	/// <summary>
	/// Returns whether this Bullet exists in the specified simulation and has not been destroyed.
	/// </summary>
	public bool ExistsInSim(SimRoot? sim, bool allowNullSim = false)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		if (Sim == sim)
		{
			return !IsMarkedForDestruction;
		}
		return false;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("SourceShip", SourceShip, typeof(Ship));
		writer.WriteToPath("SourcePart", SourcePart, typeof(Part));
		writer.WriteToPath("SourceShipRelativePoint", SourceShipRelativePoint);
		writer.WriteToPath("Target", Target, typeof(ITarget));
		writer.WriteToPath("TargetShip", TargetShip, typeof(Ship));
		writer.WriteToPath("Location", Location);
		writer.WriteToPath("Rotation", Rotation);
		writer.WriteToPath("SpawnedAt", SpawnedAt);
		writer.WriteToPath("EffectScale", EffectScale);
		Dictionary<BuffType, float> buffs = Buffs;
		if (buffs != null && buffs.Count > 0)
		{
			Dictionary<ID<BuffType>, float> buffs2 = new Dictionary<ID<BuffType>, float>();
			foreach (KeyValuePair<BuffType, float> kvp in Buffs)
			{
				buffs2.Add(kvp.Key.BuffID, kvp.Value);
			}
			writer.WriteToPath("Buffs", buffs2);
		}
		GenericSerialWriter componentsWriter = writer.GetWriterForPath("Components");
		foreach (var (id, bc) in _componentsByID)
		{
			bc.WriteTo(componentsWriter.GetWriterForPath(id.ToString()));
		}
		writer.ReflectiveWrite(this, progressTracker, member);
	}

	/// <summary>
	/// Called by the constructor to load the bullet rules.
	/// </summary>
	private static BulletRules LoadRules(GenericSerialReader reader)
	{
		ID<BulletRules> bulletID = reader.ReadFromPath<ID<BulletRules>>("RulesID");
		if (!GameApp.Rules.TryGetBulletRules(bulletID, out BulletRules rules))
		{
			throw new DeserializeAsNullException();
		}
		return rules;
	}

	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		return ShouldBeTargetedBy(ship);
	}

	bool ITarget.IsEnemiesWith(Ship ship)
	{
		if (SourceShip != null)
		{
			return SourceShip.IsEnemiesWith(ship);
		}
		return true;
	}

	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return IsWithinSightOfTeam(team);
	}
}
