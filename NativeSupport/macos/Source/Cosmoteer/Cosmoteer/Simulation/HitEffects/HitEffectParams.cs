using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Contains parameters for a single hit effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class HitEffectParams : ReferenceCounted, IGenericSerializable
{
	public SimRoot Sim { get; private set; }

	public GameRoot? Game => Sim.Game;

	[Serialize]
	public Vector2 WorldPoint { get; set; }

	[Serialize]
	public Vector2 WorldVelocity { get; set; }

	[Serialize]
	public Vector2 FrameOfReference { get; set; }

	[Serialize]
	public Direction WorldDirection { get; set; }

	[Serialize]
	public Ship? SourceShip { get; set; }

	[Serialize]
	public int? SourcePlayerIndex { get; set; }

	[Serialize]
	public Part? SourcePart { get; set; }

	[Serialize]
	public Vector2 SourceShipRelativePoint { get; set; }

	[Serialize]
	public Bullet? SourceBullet { get; set; }

	[Serialize]
	public ActionSourcePlayer? CurrentActionSourcePlayer { get; set; }

	[Serialize]
	public ITarget? Target { get; set; }

	[Serialize]
	public Ship? TargetShip { get; set; }

	[Serialize]
	public Ship? HitShip { get; set; }

	[Serialize]
	public Part? HitPart { get; set; }

	public BaseCollider? HitCollider { get; set; }

	public ArcShield? HitShield { get; set; }

	public BulletTargetable? HitBullet { get; set; }

	public SpaceCrew? HitCrew { get; set; }

	[Serialize]
	public float EffectScale { get; set; }

	[Serialize]
	public HitEffectFlags Flags { get; set; }

	public Dictionary<BuffType, float> Buffs { get; } = new Dictionary<BuffType, float>();

	public Dictionary<StatusType, StatusLocationValueSource> Statuses { get; } = new Dictionary<StatusType, StatusLocationValueSource>();

	/// <summary>
	/// Initializes object pooling.
	/// </summary>
	static HitEffectParams()
	{
		ObjectPool<HitEffectParams>.Allocator = () => new HitEffectParams();
		ObjectPool<HitEffectParams>.Initializer = delegate(ref HitEffectParams obj)
		{
			obj.WorldVelocity = default;
			obj.FrameOfReference = default;
			obj.WorldDirection = default;
			obj.SourcePlayerIndex = null;
			obj.SourceShipRelativePoint = default;
			obj.CurrentActionSourcePlayer = null;
			obj.EffectScale = 1f;
			obj.Flags = HitEffectFlags.None;
			obj._refCount = 1;
		};
		ObjectPool<HitEffectParams>.Deinitializer = (HitEffectParams obj) =>
		{
			obj.Sim = null;
			obj.SourceShip = null;
			obj.SourcePart = null;
			obj.SourceBullet = null;
			obj.Target = null;
			obj.TargetShip = null;
			obj.HitShip = null;
			obj.HitPart = null;
			obj.HitCollider = null;
			obj.HitShield = null;
			obj.HitBullet = null;
			obj.HitCrew = null;
			obj.Buffs.Clear();
			obj.Statuses.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private HitEffectParams()
	{
	}

	/// <summary>
	/// Returns an unused HitEffectParams.
	/// </summary>
	public static HitEffectParams Alloc(SimRoot sim, Vector2 worldPoint, IReadOnlyDictionary<BuffType, float>? buffs = null, IReadOnlyDictionary<StatusType, StatusLocationValueSource>? statuses = null)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		HitEffectParams ret = ObjectPool<HitEffectParams>.Alloc();
		ret.Sim = sim;
		ret.WorldPoint = worldPoint;
		if (buffs != null && buffs.Count > 0)
		{
			foreach (KeyValuePair<BuffType, float> kvp in buffs)
			{
				ret.Buffs.Add(kvp.Key, kvp.Value);
			}
		}
		if (statuses != null && statuses.Count > 0)
		{
			foreach (KeyValuePair<StatusType, StatusLocationValueSource> kvp2 in statuses)
			{
				ret.Statuses.Add(kvp2.Key, kvp2.Value);
			}
		}
		return ret;
	}

	public static HitEffectParams Alloc(SimRoot sim, Vector2 worldPoint, IReadOnlyDictionary<BuffType, float>? buffs, IReadOnlyDictionary<StatusType, IStatusLocationInfo>? statuses)
	{
		HitEffectParams ret = Alloc(sim, worldPoint, buffs);
		if (statuses != null && statuses.Count > 0)
		{
			foreach (var (statusType2, statusInfo) in statuses)
			{
				if (statusInfo.IsValueValid)
				{
					ret.Statuses.Add(statusType2, new StatusLocationValueSource(statusInfo));
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns an unused <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectParams" /> with identical values to <paramref name="ep" />.
	/// </summary>
	public static HitEffectParams AllocClone(HitEffectParams ep)
	{
		HitEffectParams cp = Alloc(ep.Sim, ep.WorldPoint, ep.Buffs, ep.Statuses);
		cp.WorldVelocity = ep.WorldVelocity;
		cp.FrameOfReference = ep.FrameOfReference;
		cp.WorldDirection = ep.WorldDirection;
		cp.SourceShip = ep.SourceShip;
		cp.SourcePlayerIndex = ep.SourcePlayerIndex;
		cp.SourcePart = ep.SourcePart;
		cp.SourceShipRelativePoint = ep.SourceShipRelativePoint;
		cp.SourceBullet = ep.SourceBullet;
		cp.CurrentActionSourcePlayer = ep.CurrentActionSourcePlayer;
		cp.Target = ep.Target;
		cp.TargetShip = ep.TargetShip;
		cp.HitShip = ep.HitShip;
		cp.HitPart = ep.HitPart;
		cp.HitCollider = ep.HitCollider;
		cp.HitShield = ep.HitShield;
		cp.HitBullet = ep.HitBullet;
		cp.HitCrew = ep.HitCrew;
		cp.EffectScale = ep.EffectScale;
		cp.Flags = ep.Flags;
		return cp;
	}

	[GenericConstructor]
	public HitEffectParams(GenericSerialReader reader)
	{
		GenericSerialReader reader2 = reader;
		HitEffectParams hitEffectParams = this;
		reader2.ReflectiveRead(this);
		Sim = SerialState.CurrentOperation.GetCustomObject<SimRoot>();
		_DeserializeHitShield();
		_DeserializeHitBullet();
		_DeserializeHitCrew();
		_DeserializeHitCollider();
		_DeserializeBuffs();
		_DeserializeStatuses();
		void _DeserializeBuffs()
		{
			if (reader2.TryReadFromPath<Dictionary<ID<BuffType>, float>>("Buffs", out var buffs))
			{
				foreach (var (id, value) in buffs)
				{
					if (GameApp.Rules.Buffs.TryGetValue(id, out BuffType buffType))
					{
						Buffs.Add(buffType, value);
					}
				}
			}
		}
		void _DeserializeHitBullet()
		{
			if (reader2.TryReadFromPath<ID<BulletComponentRules>>("HitBulletID", out var id))
			{
				Bullet bullet = reader2.ReadFromPath<Bullet>("HitBulletBullet");
				HitBullet = (BulletTargetable)bullet.ComponentsByID[id];
			}
		}
		void _DeserializeHitCollider()
		{
			if (reader2.TryReadFromPath<ID<PartComponentRules>>("HitColliderID", out var id))
			{
				HitPart.TryGetComponent<BaseCollider>(id, out BaseCollider collider);
				HitCollider = collider;
			}
		}
		void _DeserializeHitCrew()
		{
			if (reader2.TryReadFromPath<CrewSoul>("HitCrewSoul", out var hitCrew))
			{
				HitCrew = hitCrew.Form as SpaceCrew;
			}
		}
		void _DeserializeHitShield()
		{
			ArcShield hitShield;
			if (reader2.TryReadFromPath<ID<PartComponentRules>>("HitShieldID", out var id))
			{
				HitShield = HitPart.GetComponent<ArcShield>(id);
			}
			else if (reader2.TryReadFromPath<ArcShield>("HitShield", out hitShield))
			{
				HitShield = hitShield;
			}
		}
		void _DeserializeStatuses()
		{
			if (reader2.TryReadFromPath<Dictionary<ID<StatusType>, StatusLocationValueSource>>("Statuses", out var statuses))
			{
				foreach (var (id, valueSource) in statuses)
				{
					if (GameApp.Rules.Statuses.TryGetStatusType(id, out StatusType statusType))
					{
						Statuses.Add(statusType, valueSource);
					}
				}
			}
		}
	}

	public void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.ReflectiveWrite(this);
		_SerializeHitShield();
		_SerializeHitBullet();
		_SerializeHitCrew();
		_SerializeHitCollider();
		_SerializeBuffs();
		_SerializeStatuses();
		void _SerializeBuffs()
		{
			Dictionary<BuffType, float> buffs = Buffs;
			if (buffs != null && buffs.Count > 0)
			{
				Dictionary<ID<BuffType>, float> buffs2 = new Dictionary<ID<BuffType>, float>();
				foreach (var (type, value) in Buffs)
				{
					buffs2.Add(type.BuffID, value);
				}
				writer.WriteToPath("Buffs", buffs2);
			}
		}
		void _SerializeHitBullet()
		{
			if (HitBullet != null)
			{
				writer.WriteToPath("HitBulletID", HitBullet.Rules.ID);
				writer.WriteToPath("HitBulletBullet", HitBullet.Bullet);
			}
		}
		void _SerializeHitCollider()
		{
			if (HitCollider?.Part != null)
			{
				writer.WriteToPath("HitColliderID", HitCollider.Rules.ID);
			}
		}
		void _SerializeHitCrew()
		{
			if (HitCrew != null)
			{
				writer.WriteToPath("HitCrewSoul", HitCrew.Soul);
			}
		}
		void _SerializeHitShield()
		{
			if (HitShield != null)
			{
				if (HitShield.Part != null)
				{
					writer.WriteToPath("HitShieldID", HitShield.Rules.ID);
				}
				else
				{
					writer.WriteToPath("HitShield", HitShield);
				}
			}
		}
		void _SerializeStatuses()
		{
			Dictionary<StatusType, StatusLocationValueSource> statuses = Statuses;
			if (statuses != null && statuses.Count > 0)
			{
				Dictionary<ID<StatusType>, StatusLocationValueSource> statuses2 = new Dictionary<ID<StatusType>, StatusLocationValueSource>();
				foreach (var (type, valueSource) in Statuses)
				{
					statuses2.Add(type.ID, valueSource);
				}
				writer.WriteToPath("Statuses", statuses2);
			}
		}
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		ObjectPool<HitEffectParams>.Recycle(this);
	}
}
