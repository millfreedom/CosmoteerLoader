using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A chainable component that when operational accelerates in a direction and causes a trigger when it reaches the end.
/// </summary>
internal class RailgunProjectile : OperationalChainablePartComponent, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentValue, IComponentValueProvider, IPartComponentTime
{
	private Vector2 _curLoc;

	private Vector2 _prevLoc;

	private Vector2 _destLoc;

	private float _totalDist;

	private Time? _cachedTime;

	/// <summary>
	/// Gets the rules for this railgun projectile.
	/// </summary>
	public new RailgunProjectileRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<RailgunProjectileRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value
	{
		get;
		private set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets the current time amount.
	/// </summary>
	public Time Time
	{
		get
		{
			if (!_cachedTime.HasValue)
			{
				Vector2 baseLoc = base.GetRulesLocation();
				Vector2 curLoc = baseLoc + new Vector2(Rules.XStartOffset.GetValue(Part, 1f), Rules.YStartOffset.GetValue(Part, 1f));
				Vector2 destLoc = baseLoc + new Vector2(Rules.XEndOffset.GetValue(Part, 1f), Rules.YEndOffset.GetValue(Part, 1f));
				float totalDist = curLoc.DistanceTo(in destLoc);
				Time interval = Sim.FixedUpdater.Interval;
				Time time = Time.Zero;
				float dist;
				while ((dist = curLoc.DistanceTo(in destLoc)) > 0f)
				{
					float t = Mathx.InverseLerp(totalDist, 0f, dist);
					float startSpeed = Rules.SpeedStart.GetValue(Part, 1f);
					float endSpeed = Rules.SpeedEnd.GetValue(Part, 1f);
					float speed = Mathx.Lerp(startSpeed, endSpeed, t);
					curLoc = curLoc.TranslateToward(in destLoc, speed * (float)interval);
					time += interval;
				}
				_cachedTime = time;
			}
			return _cachedTime.Value;
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Invoked when the Time property changes.
	/// </summary>
	public event EventHandler<EventArgs>? TimeChanged;

	/// <summary>
	/// Creates a new RailgunProjectile.
	/// </summary>
	public RailgunProjectile(RailgunProjectileRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		part.BuffAdded += OnBuffsUpdated;
		part.BuffUpdated += OnBuffsUpdated;
		part.BuffRemoved += OnBuffsUpdated;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		part.BuffAdded -= OnBuffsUpdated;
		part.BuffUpdated -= OnBuffsUpdated;
		part.BuffRemoved -= OnBuffsUpdated;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Vector2 baseLoc = base.GetRulesLocation();
		_curLoc = baseLoc + new Vector2(Rules.XStartOffset.GetValue(Part, 1f), Rules.YStartOffset.GetValue(Part, 1f));
		_destLoc = baseLoc + new Vector2(Rules.XEndOffset.GetValue(Part, 1f), Rules.YEndOffset.GetValue(Part, 1f));
		_totalDist = _curLoc.DistanceTo(in _destLoc);
		_prevLoc = _curLoc;
		Ship.Parts.RegisterFixedUpdateCallback(-23, OnUpdateProjectile);
		if (Rules.Interpolate)
		{
			Ship.Parts.RegisterUpdateCallback(6, OnInterpolate);
			if (-23 <= Sim.FixedUpdater.CurrentBucket)
			{
				OnUpdateProjectile(Sim.FixedUpdater, Sim);
			}
		}
		InvalidateLocation();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(-23, OnUpdateProjectile);
		if (Rules.Interpolate)
		{
			Ship.Parts.UnregisterUpdateCallback(6, OnInterpolate);
		}
		InvalidateLocation();
	}

	/// <summary>
	/// Called every fixed-update while this railgun projectile is operational.
	/// </summary>
	private void OnUpdateProjectile(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_prevLoc = _curLoc;
		float dist = _curLoc.DistanceTo(in _destLoc);
		if (dist <= 0f)
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
			return;
		}
		float t = Mathx.InverseLerp(_totalDist, 0f, dist);
		float startSpeed = Rules.SpeedStart.GetValue(Part, 1f);
		float endSpeed = Rules.SpeedEnd.GetValue(Part, 1f);
		float speed = Mathx.Lerp(startSpeed, endSpeed, t);
		_curLoc = _curLoc.TranslateToward(in _destLoc, speed * (float)fixedUpdater.Interval);
		Value = t;
		InvalidateLocation();
	}

	/// <summary>
	/// Called when the actual position should be interpolated.
	/// </summary>
	private void OnInterpolate(SceneRoot root)
	{
		InvalidateLocation();
	}

	/// <summary>
	/// Called when necessary to recalculate the ship-relative location of this component.
	/// </summary>
	protected override Vector2 GetRulesLocation()
	{
		if (IsOperational)
		{
			if (Rules.Interpolate)
			{
				float t = (Sim.FixedUpdater.AccumulatedTime - Sim.FixedUpdater.LogicalTime) / Sim.FixedUpdater.Interval;
				return Vector2.Lerp(in _prevLoc, in _curLoc, t);
			}
			return _curLoc;
		}
		return base.GetRulesLocation();
	}

	/// <summary>
	/// Called when the part's buffs have been updated.
	/// </summary>
	private void OnBuffsUpdated(BuffType arg1, float arg2)
	{
		_cachedTime = null;
		TimeChanged?.Invoke(this, EventArgs.Empty);
	}
}
