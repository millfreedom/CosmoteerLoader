using System;
using System.Collections.Generic;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Statuses;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores parameters used by multimedia effects.
/// </summary>
internal class MediaEffectParams
{
	public enum ShipType
	{
		SourceShip,
		HitShip
	}

	public float Intensity
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				IntensityChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public Vector2 WorldVelocity { get; set; }

	public Vector2 FrameOfReference { get; set; }

	public Vector2? SourceLocation { get; set; }

	public Vector2? ShipSourceLocation { get; set; }

	public Vector2? HitNormal { get; set; }

	public Ship? SourceShip { get; set; }

	public Bullet? SourceBullet { get; set; }

	public Ship? TargetShip { get; set; }

	public Ship? HitShip { get; set; }

	public Part? HitPart { get; set; }

	public ArcShield? HitShield { get; set; }

	public BulletTargetable? HitBullet { get; set; }

	public SpaceCrew? HitCrew { get; set; }

	public ShipType RoofOpacitySource { get; set; } = ShipType.HitShip;

	public float? RoofOpacityOverride { get; set; }

	public Color Color { get; set; }

	public bool IsPenetrating { get; set; }

	public float BeamLength { get; set; }

	public float ArcFactor { get; set; }

	public ICustomEffectShape? CustomShape { get; set; }

	public Dictionary<BuffType, float> Buffs { get; } = new Dictionary<BuffType, float>();

	public Dictionary<StatusType, StatusLocationValueSource> Statuses { get; } = new Dictionary<StatusType, StatusLocationValueSource>();

	public float RoofOpacity
	{
		get
		{
			if (RoofOpacityOverride.HasValue)
			{
				return RoofOpacityOverride.Value;
			}
			return RoofOpacitySource switch
			{
				ShipType.SourceShip => SourceShip?.Renderer.RoofOpacity ?? 1f, 
				ShipType.HitShip => HitShip?.Renderer.RoofOpacity ?? 1f, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
	}

	public event EventHandler<EventArgs>? IntensityChanged;

	/// <summary>
	/// Creates a new MediaEffectParams.
	/// </summary>
	public MediaEffectParams()
	{
		ResetToDefault();
	}

	/// <summary>
	/// Adds the specified collection of buffs to these parameters. May be null.
	/// </summary>
	public void AddBuffs(IReadOnlyDictionary<BuffType, float>? buffs)
	{
		if (buffs == null)
		{
			return;
		}
		foreach (KeyValuePair<BuffType, float> kvp in buffs)
		{
			Buffs.Add(kvp.Key, kvp.Value);
		}
	}

	public void SetBuffs(IReadOnlyDictionary<BuffType, float>? buffs)
	{
		Buffs.Clear();
		if (buffs != null)
		{
			Buffs.AddRange(buffs);
		}
	}

	public void AddStatuses(IReadOnlyDictionary<StatusType, IConditionalValueSource<float>>? statuses)
	{
		if (statuses == null)
		{
			return;
		}
		foreach (var (type, valueSource) in statuses)
		{
			if (valueSource.IsValueValid)
			{
				Statuses.Add(type, new StatusLocationValueSource(valueSource));
			}
		}
	}

	/// <summary>
	/// Resets these parameters to their defaults.
	/// </summary>
	public void ResetToDefault()
	{
		IntensityChanged = null;
		Intensity = 1f;
		WorldVelocity = default;
		FrameOfReference = default;
		SourceLocation = null;
		HitNormal = null;
		SourceShip = null;
		SourceBullet = null;
		TargetShip = null;
		HitShip = null;
		HitPart = null;
		HitShield = null;
		HitBullet = null;
		HitCrew = null;
		RoofOpacitySource = ShipType.HitShip;
		RoofOpacityOverride = null;
		Color = Color.White;
		IsPenetrating = false;
		BeamLength = 1f;
		ArcFactor = 1f;
		CustomShape = null;
		Buffs.Clear();
		Statuses.Clear();
	}
}
