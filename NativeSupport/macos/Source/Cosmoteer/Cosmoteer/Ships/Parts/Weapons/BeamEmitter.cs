using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A weapon emitter that emits a straight beam.
/// </summary>
internal class BeamEmitter : Emitter, IBeamEmitter, IEmitter, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentValue, IComponentValueProvider, WeaponManager.IBeamEmitterMembers, IPartComponentToggle, IComponentToggleProvider, ICustomEffectShape, IPartComponentDistance
{
	/// <summary>
	/// Contains methods of WeaponManager that should only be called by BeamEmitter.
	/// </summary>
	public new interface IWeaponManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY A BEAM EMITTER when it is emitting a continuous beam.
		/// </summary>
		void AddEmittingBeam(BeamEmitter beamEmitter);

		/// <summary>
		/// Should be called ONLY BY A BEAM EMITTER when it is no longer emitting a continuous beam.
		/// </summary>
		/// <param name="beamEmitter"></param>
		void RemoveEmittingBeam(BeamEmitter beamEmitter);
	}

	private class HitTriggerProvider(BeamEmitter beamEmitter) : IComponentTriggerProvider
	{
		private readonly BeamEmitter _beamEmitter = beamEmitter;

		public event EventHandler<TriggerEventArgs>? Triggered
		{
			add
			{
				_beamEmitter.HitIntervalElapsed += value;
			}
			remove
			{
				_beamEmitter.HitIntervalElapsed -= value;
			}
		}
	}

	private class ConditionalEffectData
	{
		public IPartComponentToggle? Toggle;

		public MultiMediaEffectNode? HitOperationalEffect;

		public MultiMediaEffectNode? HitStructuralEffect;

		public MultiMediaEffectNode? HitShieldEffect;

		public MultiMediaEffectNode? HitCrewEffect;

		public MultiMediaEffectNode? HitNothingEffect;

		public static bool ShouldCreateFor(BeamEmitterRules rules)
		{
			if (!rules.ConditionalEffectToggle.HasValue)
			{
				return false;
			}
			if (!HasConditionalEffects(rules.HitOperational) && !HasConditionalEffects(rules.HitStructural) && !HasConditionalEffects(rules.HitShield) && !HasConditionalEffects(rules.HitCrew))
			{
				return HasConditionalEffects(rules.HitNothing);
			}
			return true;
		}

		private static bool HasConditionalEffects(BeamEmitterRules.BeamHitRules? rules)
		{
			if (rules != null)
			{
				MultiHitEffectRules conditionalHitEffects = rules.ConditionalHitEffects;
				if (conditionalHitEffects != null)
				{
					HitEffectRules[] effects = conditionalHitEffects.Effects;
					if (effects != null && effects.Length > 0)
					{
						return true;
					}
				}
				MultiMediaEffectRules conditionalMediaEffects = rules.ConditionalMediaEffects;
				if (conditionalMediaEffects != null)
				{
					MediaEffectRules[] effects2 = conditionalMediaEffects.Effects;
					if (effects2 != null)
					{
						return effects2.Length > 0;
					}
				}
				return false;
			}
			return false;
		}
	}

	private readonly record struct RaycastResult(Fixture? Fixture, Halfling.Geometry.Vector2 WorldPoint, Halfling.Geometry.Vector2 WorldNormal);

	protected readonly record struct HitObject(Part? Part, BaseCollider? Collider, ArcShield? Shield, SpaceCrew? Crew, IBeamAttenuator? Attenuator)
	{
		public bool HasObject()
		{
			if (Part == null && Shield == null && Crew == null)
			{
				return Attenuator != null;
			}
			return true;
		}
	}

	private readonly record struct RaycastHitInfo(RaycastResult HitResult, HitObject HitObject);

	protected struct OperationalHitInfo
	{
		public HitObject Hit;

		public Halfling.Geometry.Vector2 WorldPoint;

		public Halfling.Geometry.Vector2 WorldNormal;
	}

	protected readonly record struct StructuralHitInfo(Part? Part, BaseCollider? Collider, Halfling.Geometry.Vector2 WorldPoint, Halfling.Geometry.Vector2 WorldNormal);

	protected struct HitInfo : IDisposable
	{
		public OperationalHitInfo Operational;

		public StructuralHitInfo Structural;

		public TempList<StructuralHitInfo>? AllStructuralHits;

		public Halfling.Geometry.Vector2 EndPoint;

		public float Length;

		/// <summary>
		/// Clears the structural hits and returns their list to the pool.
		/// </summary>
		public void Dispose()
		{
			AllStructuralHits?.Dispose();
		}
	}

	[Serialize(Optional = true, Alias = "_emissionTimeRemaining2")]
	private Time? _emissionTimeRemaining;

	[Serialize(Optional = true)]
	private Time _damageTimeRemaining;

	[Serialize(Optional = true)]
	private Time _emitStartTime;

	[Serialize(Optional = true)]
	private Time? _hitStartTime;

	[Serialize(Optional = true)]
	private Time? _hitEndTime;

	[Serialize(Optional = true)]
	private float _length;

	[Serialize(Optional = true)]
	private float _initialHitLength;

	[Serialize(Optional = true)]
	private ObjectID _initHitObjectID;

	[Serialize(Optional = true)]
	private float _effectsScale;

	[Serialize(Optional = true)]
	private float _valueScale;

	private IPartComponentValue? _effectsScaleFactor;

	private IPartComponentValue? _valueScaleFactor;

	private ChainablePartComponent? _attachedBeamMediaEffectsTo;

	private readonly ConditionalEffectData? _conditionalData;

	private MultiMediaEffectNode? _beamEffect;

	private MultiMediaEffectNode? _hitAttenuatorEffect;

	private MultiMediaEffectNode? _hitOperationalEffect;

	private MultiMediaEffectNode? _hitShieldEffect;

	private MultiMediaEffectNode? _hitStructuralEffect;

	private MultiMediaEffectNode? _hitCrewEffect;

	private MultiMediaEffectNode? _hitNothingEffect;

	private Segment _effectSeg;

	private readonly Func<Fixture, Halfling.Geometry.Vector2, bool> _validateHit;

	private Halfling.Geometry.Vector2 _tempWorldSpawnLoc;

	/// <summary>
	/// Gets the rules for this BeamEmitter.
	/// </summary>
	public new BeamEmitterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BeamEmitterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this emitter is currently emitting a beam.
	/// </summary>
	public bool IsEmitting => _emissionTimeRemaining.HasValue;

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets the current length of the beam, or 0 if it's not firing.
	/// </summary>
	public float Length => _length;

	/// <summary>
	/// Gets the length of the beam as of when it first hit a target within the current contiguous hit streak, or 0 if it's not firing or hasn't hit anything yet.
	/// </summary>
	public float InitialHitLength
	{
		get
		{
			Time? hitEndTime = _hitEndTime;
			if (hitEndTime.HasValue)
			{
				Time t = hitEndTime.GetValueOrDefault();
				if (Sim?.LogicalTime - Rules.InitHitLengthResetDelay < t)
				{
					return _initialHitLength;
				}
			}
			else if (_hitStartTime.HasValue)
			{
				return _initialHitLength;
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets whether the beam is currently hitting an object.
	/// </summary>
	public bool IsHitting
	{
		get
		{
			if (_hitStartTime.HasValue)
			{
				return !_hitEndTime.HasValue;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value => _valueScale * Mathx.Lerp(Rules.ValueOverRange, GetRangeT()) * Mathx.Lerp(Rules.ValueOverRampUp, GetRampUpT());

	/// <summary>
	/// Gets the distance to the target.
	/// </summary>
	float IPartComponentDistance.Distance => _length;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			e_valueChanged += value;
		}
		remove
		{
			e_valueChanged -= value;
		}
	}

	private event EventHandler<EventArgs>? e_valueChanged;

	/// <summary>
	/// Invoked each time the beam attempts to apply hit effects.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? HitIntervalElapsed;

	/// <summary>
	/// Creates a new BeamEmitter.
	/// </summary>
	public BeamEmitter(BeamEmitterRules rules)
		: base(rules)
	{
		_validateHit = ValidateHit;
		if (ConditionalEffectData.ShouldCreateFor(rules))
		{
			_conditionalData = new ConditionalEffectData();
		}
	}

	/// <summary>
	/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
	/// </summary>
	/// <returns>True if the weapon can hit the target, otherwise false.</returns>
	public override bool TryGetAimLocation(ITarget target, bool considerDelay, out Halfling.Geometry.Vector2 aimLoc)
	{
		aimLoc = target.DetWorldCenter;
		return true;
	}

	/// <summary>
	/// Returns the current maximum effective range of the emitted armament.
	/// </summary>
	public override float GetCurrentRange()
	{
		return GetStretchRange() ?? base.GetCurrentRange();
	}

	/// <summary>
	/// Returns the currently active stretch range, or null if no stretch is active.
	/// </summary>
	public override float? GetStretchRange()
	{
		if (Rules.StretchRange == null || !(InitialHitLength > 0f))
		{
			return null;
		}
		return Rules.StretchRange.GetValue(Part, 1f);
	}

	/// <summary>
	/// Returns the radius of the emitted object, or null if it has no size or is unknown.
	/// </summary>
	public override float? GetEmittedRadius()
	{
		return Rules.Width / 2f;
	}

	/// <summary>
	/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.BeamEmitter.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
	/// </summary>
	public override bool AimLocationLeadsTarget()
	{
		return false;
	}

	/// <summary>
	/// Returns the effective delay between when the emitter is triggered and the shot is actually spawned.
	/// </summary>
	public override Time GetFireDelay()
	{
		if (Rules.Duration.GetValue(Part, 1f) > 0f)
		{
			return Time.Zero;
		}
		return base.GetFireDelay();
	}

	/// <summary>
	/// Attempts to retrieve the distance from this component's ship to the target ship, if this
	/// component is targeting the specified ship. Returns false if this component is not targeting the specified ship.
	/// </summary>
	bool IPartComponentDistance.TryGetShipToShipDistance(Ship targetShip, out float distance)
	{
		distance = 0f;
		return false;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_effectsScaleFactor, "EffectsScaleFactor");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_valueScaleFactor, "ValueScaleFactor");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)(_conditionalData?.Toggle), "ConditionalEffectToggle");
		PartDebugger.DoExpandableComponentGui(gui, _attachedBeamMediaEffectsTo, "AttachBeamMediaEffectsTo");
	}

	/// <summary>
	/// Returns whether this custom effect shape intersects with the specified RotRect.
	/// </summary>
	bool ICustomEffectShape.IntersectsWith(RotRect rr)
	{
		return _effectSeg.IntersectsWith(in rr);
	}

	/// <summary>
	/// Returns whether this custom effect shape intersects with the specified Circle.
	/// </summary>
	bool ICustomEffectShape.IntersectsWith(Circle c)
	{
		return _effectSeg.IntersectsWith(in c);
	}

	/// <summary>
	/// Returns the point on this custom shape that is closest to the specified point.
	/// </summary>
	Halfling.Geometry.Vector2 ICustomEffectShape.FindClosestPoint(Halfling.Geometry.Vector2 point)
	{
		return _effectSeg.FindClosestPoint(in point);
	}

	/// <summary>
	/// Returns a random point within this shape.
	/// </summary>
	Halfling.Geometry.Vector2 ICustomEffectShape.GetRandomPoint(Rand rand)
	{
		return new Halfling.Geometry.Vector2(rand.Single() * _effectSeg.Length, 0f);
	}

	/// <summary>
	/// Returns the world-relative point at which the shape ends.
	/// </summary>
	Halfling.Geometry.Vector2 ICustomEffectShape.GetEndPoint()
	{
		return _effectSeg.Point2;
	}

	bool IPartComponentTrigger.TryGetNamedTriggerProvider(ID<IComponentTriggerProvider> triggerID, [NotNullWhen(true)] out IComponentTriggerProvider? triggerProvider)
	{
		if (triggerID == BeamEmitterRules.HitIntervalElapsedID)
		{
			triggerProvider = new HitTriggerProvider(this);
			return true;
		}
		triggerProvider = null;
		return false;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart4(Part part)
	{
		if (Rules.EffectsScaleFactor.HasValue)
		{
			_effectsScaleFactor = part.GetComponent<IPartComponentValue>(Rules.EffectsScaleFactor.Value);
		}
		if (Rules.ValueScaleFactor.HasValue)
		{
			_valueScaleFactor = part.GetComponent<IPartComponentValue>(Rules.ValueScaleFactor.Value);
		}
		if (Rules.AttachBeamMediaEffectsTo.HasValue)
		{
			_attachedBeamMediaEffectsTo = part.GetComponent<ChainablePartComponent>(Rules.AttachBeamMediaEffectsTo.Value);
		}
		if (_conditionalData != null)
		{
			_conditionalData.Toggle = part.GetComponent<IPartComponentToggle>(Rules.ConditionalEffectToggle.Value);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart4(Part part)
	{
		_effectsScaleFactor = null;
		_valueScaleFactor = null;
		_attachedBeamMediaEffectsTo = null;
		if (_conditionalData != null)
		{
			_conditionalData.Toggle = null;
		}
	}

	/// <summary>
	/// Emits an armament.
	/// </summary>
	protected override void Emit(float burstProgress)
	{
		_effectsScale = _effectsScaleFactor?.Value ?? 1f;
		_valueScale = _valueScaleFactor?.Value ?? 1f;
		Halfling.Geometry.Vector2 worldSpawnLoc = GetWorldSpawnLoc();
		int minPellets = Rules.Pellets.Min.GetValue(Part, 1f);
		int maxPellets = Rules.Pellets.Max.GetValue(Part, 1f);
		int pellets = Rand.Int32(minPellets, maxPellets);
		Angle minPelletSpread = Rules.PelletSpread?.Min.GetValue(Part, 1f) ?? ((Angle)0f);
		Angle maxPelletSpread = Rules.PelletSpread?.Max.GetValue(Part, 1f) ?? ((Angle)0f);
		Angle minSpread = Rules.Spread.Min.GetValue(Part, _effectsScale);
		Angle maxSpread = Rules.Spread.Max.GetValue(Part, _effectsScale);
		Angle baseDirOffset = Rand.Angle(minSpread, maxSpread);
		for (int i = 0; i < pellets; i++)
		{
			Angle pelletDirOffset = ((!Rules.PelletSpread.HasValue || pellets == 1) ? ((Angle)0f) : _GetPelletSpread(i));
			Angle combinedDirOffset = (float)baseDirOffset + (float)pelletDirOffset;
			Direction worldSpawnDir = GetWorldSpawnDir() + combinedDirOffset;
			if (Rules.Duration.GetValue(Part, 1f) > 0f)
			{
				if (!_emissionTimeRemaining.HasValue)
				{
					StartEmission(worldSpawnLoc, worldSpawnDir, isInitialEmission: true);
				}
				else
				{
					ExtendEmission();
				}
				continue;
			}
			_emitStartTime = Sim.LogicalTime;
			HitInfo hitInfo = GetHitInfo(worldSpawnLoc, worldSpawnDir, isInit: true);
			try
			{
				_length = hitInfo.Length;
				_effectSeg = new Segment(in worldSpawnLoc, in hitInfo.EndPoint);
				_initialHitLength = ((hitInfo.Operational.Hit.HasObject() || hitInfo.Structural.Part != null) ? _length : 0f);
				if (Rules.BeamMediaEffects != null)
				{
					ChainablePartComponent attachTo = _attachedBeamMediaEffectsTo ?? this;
					MultiMediaEffectNode beamEffect = MultiMediaEffectNode.Alloc(Rules.BeamMediaEffects, Sim, attachTo.WorldLocation, attachTo.WorldDirection, Ship.WorldUniformScale);
					beamEffect.Parameters.AddBuffs(Part.Buffs);
					beamEffect.Parameters.CustomShape = this;
					beamEffect.Parameters.BeamLength = _length + Rules.BeamMediaEffectsLengthOffset;
					beamEffect.Parameters.Intensity = Rules.BeamMediaEffectsIntensity.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
					beamEffect.Parameters.SourceShip = Ship;
					beamEffect.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
					Part hitPart = hitInfo.Operational.Hit.Shield?.Part ?? hitInfo.Operational.Hit.Part ?? hitInfo.Structural.Part;
					beamEffect.Parameters.HitPart = hitPart;
					if (hitInfo.Operational.Hit.Part != null)
					{
						beamEffect.Parameters.HitNormal = hitInfo.Operational.WorldNormal;
					}
					if (hitInfo.Structural.Part != null)
					{
						beamEffect.Parameters.HitNormal = hitInfo.Structural.WorldNormal;
					}
					beamEffect.Parameters.HitShip = hitPart?.Ship;
					beamEffect.Parameters.HitShield = hitInfo.Operational.Hit.Shield;
					beamEffect.SetAnchor(attachTo, Rules.BeamMediaEffectsOffset, combinedDirOffset, null, Rules.HasCustomColorChannels() ? new Func<IEffectAnchor, Color>(GetEffectColor) : null);
					beamEffect.PlayOneShot();
				}
				bool hit = false;
				if (hitInfo.Operational.Hit.Part != null)
				{
					DoHitEffect(hitInfo.Operational.Hit.Part.Ship, hitInfo.Operational.Hit.Part, hitInfo.Operational.Hit.Collider, null, null, Rules.HitOperational, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					DoOneShotMediaEffect(hitInfo.Operational.Hit.Part.Ship, hitInfo.Operational.Hit.Part, null, null, Rules.HitOperational, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (hitInfo.AllStructuralHits != null)
				{
					for (int hitIdx = 0; hitIdx < hitInfo.AllStructuralHits.Count; hitIdx++)
					{
						StructuralHitInfo structuralHit = hitInfo.AllStructuralHits[hitIdx];
						if (structuralHit.Part != null)
						{
							DoHitEffect(structuralHit.Part.Ship, structuralHit.Part, structuralHit.Collider, null, null, Rules.HitStructural, structuralHit.WorldPoint, worldSpawnDir, structuralHit.WorldNormal, hitIdx + 1);
							DoOneShotMediaEffect(structuralHit.Part.Ship, structuralHit.Part, null, null, Rules.HitStructural, structuralHit.WorldPoint, worldSpawnDir, structuralHit.WorldNormal);
							hit = true;
						}
					}
				}
				else if (hitInfo.Structural.Part != null)
				{
					DoHitEffect(hitInfo.Structural.Part.Ship, hitInfo.Structural.Part, hitInfo.Structural.Collider, null, null, Rules.HitStructural, hitInfo.Structural.WorldPoint, worldSpawnDir, hitInfo.Structural.WorldNormal, 1);
					DoOneShotMediaEffect(hitInfo.Structural.Part.Ship, hitInfo.Structural.Part, null, null, Rules.HitStructural, hitInfo.Structural.WorldPoint, worldSpawnDir, hitInfo.Structural.WorldNormal);
					hit = true;
				}
				if (hitInfo.Operational.Hit.Shield != null)
				{
					DoHitEffect(hitInfo.Operational.Hit.Shield.Ship, hitInfo.Operational.Hit.Shield.Part, null, hitInfo.Operational.Hit.Shield, null, Rules.HitShield, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					DoOneShotMediaEffect(hitInfo.Operational.Hit.Shield.Ship, hitInfo.Operational.Hit.Shield.Part, hitInfo.Operational.Hit.Shield, null, Rules.HitShield, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (hitInfo.Operational.Hit.Crew != null)
				{
					DoHitEffect(null, null, null, null, hitInfo.Operational.Hit.Crew, Rules.HitCrew, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					DoOneShotMediaEffect(null, null, null, hitInfo.Operational.Hit.Crew, Rules.HitCrew, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
				}
				if (hitInfo.Operational.Hit.Attenuator != null)
				{
					DoHitEffect(null, null, null, null, null, Rules.HitAttenuator, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					DoOneShotMediaEffect(null, null, null, null, Rules.HitAttenuator, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (!hit)
				{
					DoHitEffect(null, null, null, null, null, Rules.HitNothing, hitInfo.EndPoint, worldSpawnDir, (hitInfo.EndPoint - worldSpawnLoc).Normalize());
					DoOneShotMediaEffect(null, null, null, null, Rules.HitNothing, hitInfo.EndPoint, worldSpawnDir, (hitInfo.EndPoint - worldSpawnLoc).Normalize());
				}
				e_valueChanged?.Invoke(this, EventArgs.Empty);
			}
			finally
			{
				((IDisposable)hitInfo/*cast due to constrained. prefix*/).Dispose();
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

	private Color GetEffectColor(IEffectAnchor _)
	{
		return new Color(Rules.ColorRed?.GetValue(Part, _effectsScale) ?? 1f, Rules.ColorGreen?.GetValue(Part, _effectsScale) ?? 1f, Rules.ColorBlue?.GetValue(Part, _effectsScale) ?? 1f, Rules.ColorAlpha?.GetValue(Part, _effectsScale) ?? 1f);
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational2()
	{
		if (_emissionTimeRemaining.HasValue)
		{
			StartEmission(GetWorldSpawnLoc(), GetWorldSpawnDir(), isInitialEmission: false);
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational2()
	{
		if (IsEmitting)
		{
			StopEmission();
		}
	}

	/// <summary>
	/// Starts emitting the beam.
	/// </summary>
	private void StartEmission(Halfling.Geometry.Vector2 worldSpawnLoc, Direction worldSpawnDir, bool isInitialEmission)
	{
		if (isInitialEmission)
		{
			ExtendEmission();
			_damageTimeRemaining = 0f;
			_emitStartTime = Sim.LogicalTime;
			_hitStartTime = null;
			_hitEndTime = null;
		}
		float wasLength = _length;
		HitInfo hitInfo = GetHitInfo(worldSpawnLoc, worldSpawnDir, isInit: true);
		try
		{
			_length = hitInfo.Length;
			_effectSeg = new Segment(in worldSpawnLoc, in hitInfo.EndPoint);
			if (isInitialEmission)
			{
				_length = wasLength;
			}
			if (hitInfo.Operational.Hit.HasObject() || hitInfo.Structural.Part != null)
			{
				_initialHitLength = _length;
				_initHitObjectID = (hitInfo.Operational.Hit.Part?.Ship ?? hitInfo.Structural.Part?.Ship ?? hitInfo.Operational.Hit.Shield?.Ship)?.UniqueID ?? hitInfo.Operational.Hit.Crew?.UniqueID ?? hitInfo.Operational.Hit.Attenuator.UniqueID;
				_hitStartTime = Sim.LogicalTime;
				_hitEndTime = null;
			}
			IsToggleOn = true;
			e_valueChanged?.Invoke(this, EventArgs.Empty);
			if (Rules.BeamMediaEffects != null)
			{
				ChainablePartComponent attachTo = _attachedBeamMediaEffectsTo ?? this;
				_beamEffect = MultiMediaEffectNode.Alloc(Rules.BeamMediaEffects, Sim, attachTo.WorldLocation, worldSpawnDir, Ship.WorldUniformScale);
				_beamEffect.Parameters.AddBuffs(Part.Buffs);
				_beamEffect.Parameters.CustomShape = this;
				_beamEffect.Parameters.BeamLength = _length + Rules.BeamMediaEffectsLengthOffset;
				_beamEffect.Parameters.Intensity = Rules.BeamMediaEffectsIntensity.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
				_beamEffect.Parameters.SourceShip = Ship;
				_beamEffect.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
				Part hitPart = hitInfo.Operational.Hit.Shield?.Part ?? hitInfo.Operational.Hit.Part ?? hitInfo.Structural.Part;
				_beamEffect.Parameters.HitPart = hitPart;
				_beamEffect.Parameters.HitShip = hitPart?.Ship;
				_beamEffect.Parameters.HitShield = hitInfo.Operational.Hit.Shield;
				_beamEffect.Parameters.HitCrew = hitInfo.Operational.Hit.Crew;
				MultiMediaEffectNode? beamEffect = _beamEffect;
				Halfling.Geometry.Vector2 beamMediaEffectsOffset = Rules.BeamMediaEffectsOffset;
				Func<IEffectAnchor, Color> color = (Rules.HasCustomColorChannels() ? new Func<IEffectAnchor, Color>(GetEffectColor) : null);
				beamEffect.SetAnchor(attachTo, beamMediaEffectsOffset, default, null, color);
				_beamEffect.PlayContinuous();
			}
			UpdateMediaNodes(hitInfo.Operational.Hit.Part, hitInfo.Structural.Part, hitInfo.Operational.Hit.Shield, hitInfo.Operational.Hit.Crew, hitInfo.Operational.Hit.Attenuator, worldSpawnLoc, worldSpawnDir, hitInfo.EndPoint, hitInfo.Operational.WorldPoint, hitInfo.Operational.WorldNormal, hitInfo.Structural.WorldPoint, hitInfo.Structural.WorldNormal);
			if (Rules.StartMediaEffects != null)
			{
				ChainablePartComponent attachTo2 = _attachedBeamMediaEffectsTo ?? this;
				MultiMediaEffectNode startMediaEffect = MultiMediaEffectNode.Alloc(Rules.StartMediaEffects, Sim, attachTo2.WorldLocation, worldSpawnDir, Ship.WorldUniformScale);
				startMediaEffect.Parameters.AddBuffs(Part.Buffs);
				startMediaEffect.Parameters.CustomShape = this;
				startMediaEffect.Parameters.BeamLength = _length + Rules.BeamMediaEffectsLengthOffset;
				startMediaEffect.Parameters.Intensity = Rules.BeamMediaEffectsIntensity.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
				startMediaEffect.Parameters.SourceShip = Ship;
				startMediaEffect.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
				Part hitPart2 = hitInfo.Operational.Hit.Shield?.Part ?? hitInfo.Operational.Hit.Part ?? hitInfo.Structural.Part;
				startMediaEffect.Parameters.HitPart = hitPart2;
				startMediaEffect.Parameters.HitShip = hitPart2?.Ship;
				startMediaEffect.Parameters.HitShield = hitInfo.Operational.Hit.Shield;
				startMediaEffect.Parameters.HitCrew = hitInfo.Operational.Hit.Crew;
				Halfling.Geometry.Vector2 beamMediaEffectsOffset2 = Rules.BeamMediaEffectsOffset;
				Func<IEffectAnchor, Color> color = (Rules.HasCustomColorChannels() ? new Func<IEffectAnchor, Color>(GetEffectColor) : null);
				startMediaEffect.SetAnchor(attachTo2, beamMediaEffectsOffset2, default, null, color);
				startMediaEffect.PlayOneShot();
			}
			((IWeaponManagerMembers)Ship.Weapons).AddEmittingBeam(this);
		}
		finally
		{
			((IDisposable)hitInfo/*cast due to constrained. prefix*/).Dispose();
		}
	}

	/// <summary>
	/// Extends the remaining emission time up to the duration.
	/// </summary>
	private void ExtendEmission()
	{
		_emissionTimeRemaining = Rules.Duration.GetValue(Part, 1f);
	}

	/// <summary>
	/// Stops emitting the beam.
	/// </summary>
	private void StopEmission()
	{
		if (Rules.EndMediaEffects != null && Sim != null && Part != null)
		{
			ChainablePartComponent attachTo = _attachedBeamMediaEffectsTo ?? this;
			MultiMediaEffectNode startMediaEffect = MultiMediaEffectNode.Alloc(Rules.EndMediaEffects, Sim, attachTo.WorldLocation, attachTo.WorldDirection, Ship.WorldUniformScale);
			startMediaEffect.Parameters.AddBuffs(Part.Buffs);
			startMediaEffect.Parameters.CustomShape = this;
			startMediaEffect.Parameters.BeamLength = _length + Rules.BeamMediaEffectsLengthOffset;
			startMediaEffect.Parameters.Intensity = Rules.BeamMediaEffectsIntensity.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
			startMediaEffect.Parameters.SourceShip = Ship;
			startMediaEffect.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
			Halfling.Geometry.Vector2 beamMediaEffectsOffset = Rules.BeamMediaEffectsOffset;
			Func<IEffectAnchor, Color> color = (Rules.HasCustomColorChannels() ? new Func<IEffectAnchor, Color>(GetEffectColor) : null);
			startMediaEffect.SetAnchor(attachTo, beamMediaEffectsOffset, default, null, color);
			startMediaEffect.PlayOneShot();
		}
		_emissionTimeRemaining = null;
		_damageTimeRemaining = 0f;
		StopMediaEffect(ref _beamEffect);
		StopMediaEffect(ref _hitAttenuatorEffect);
		StopMediaEffect(ref _hitOperationalEffect);
		StopMediaEffect(ref _hitShieldEffect);
		StopMediaEffect(ref _hitStructuralEffect);
		StopMediaEffect(ref _hitCrewEffect);
		StopMediaEffect(ref _hitNothingEffect);
		_length = 0f;
		_initialHitLength = 0f;
		_initHitObjectID = default;
		_valueScale = 0f;
		IsToggleOn = false;
		e_valueChanged?.Invoke(this, EventArgs.Empty);
		((IWeaponManagerMembers)Ship.Weapons).RemoveEmittingBeam(this);
	}

	/// <summary>
	/// Called every tick to emit a continuous beam.
	/// </summary>
	void WeaponManager.IBeamEmitterMembers.DoEmitBeam()
	{
		e_valueChanged?.Invoke(this, EventArgs.Empty);
		if (!IsToggleOn)
		{
			return;
		}
		Time timeRemaining = ((Rules.InitHitLengthResetDelay > Time.Zero && HasPermissionToFire() && (!IsUnderDirectControl() || DirectControlWantsToFire()) && GetFireTarget(checkProhibited: false, checkArc: true) != null && HasResources(useAnticipated: false)) ? ((Time)Mathx.Max(_emissionTimeRemaining.Value, Rules.InitHitLengthResetDelay)) : _emissionTimeRemaining.Value);
		if (timeRemaining <= 0f)
		{
			StopEmission();
			return;
		}
		if (!Rules.UpdateScaleFactorsPerEmit)
		{
			_effectsScale = _effectsScaleFactor?.Value ?? 1f;
			_valueScale = _valueScaleFactor?.Value ?? 1f;
		}
		Halfling.Geometry.Vector2 worldSpawnLoc = GetWorldSpawnLoc();
		Angle minSpread = Rules.Spread.Min.GetValue(Part, _effectsScale);
		Angle maxSpread = Rules.Spread.Max.GetValue(Part, _effectsScale);
		Angle dirOffset = Rand.Angle(minSpread, maxSpread);
		Direction worldSpawnDir = GetWorldSpawnDir() + dirOffset;
		float initHitLength = InitialHitLength;
		HitInfo hitInfo = GetHitInfo(worldSpawnLoc, worldSpawnDir, initHitLength <= 0f);
		try
		{
			_length = hitInfo.Length;
			_effectSeg = new Segment(in worldSpawnLoc, in hitInfo.EndPoint);
			if (hitInfo.Operational.Hit.HasObject() || hitInfo.Structural.Part != null)
			{
				ObjectID shipID = (hitInfo.Operational.Hit.Part?.Ship ?? hitInfo.Structural.Part?.Ship ?? hitInfo.Operational.Hit.Shield?.Ship)?.UniqueID ?? hitInfo.Operational.Hit.Crew?.UniqueID ?? hitInfo.Operational.Hit.Attenuator.UniqueID;
				if (shipID != _initHitObjectID || initHitLength <= 0f)
				{
					_initialHitLength = _length;
					_initHitObjectID = shipID;
				}
			}
			if (_beamEffect != null)
			{
				_beamEffect.Parameters.CustomShape = this;
				_beamEffect.Parameters.BeamLength = _length + Rules.BeamMediaEffectsLengthOffset;
				_beamEffect.Parameters.Intensity = Rules.BeamMediaEffectsIntensity.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
				_beamEffect.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldSpawnLoc);
				_beamEffect.Parameters.WorldVelocity = _beamEffect.Parameters.FrameOfReference;
				_beamEffect.Parameters.SourceShip = Ship;
				_beamEffect.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
				Part hitPart = hitInfo.Operational.Hit.Shield?.Part ?? hitInfo.Operational.Hit.Part ?? hitInfo.Structural.Part;
				_beamEffect.Parameters.HitPart = hitPart;
				_beamEffect.Parameters.HitShip = hitPart?.Ship;
				_beamEffect.Parameters.HitShield = hitInfo.Operational.Hit.Shield;
				_beamEffect.Parameters.HitCrew = hitInfo.Operational.Hit.Crew;
			}
			UpdateMediaNodes(hitInfo.Operational.Hit.Part, hitInfo.Structural.Part, hitInfo.Operational.Hit.Shield, hitInfo.Operational.Hit.Crew, hitInfo.Operational.Hit.Attenuator, worldSpawnLoc, worldSpawnDir, hitInfo.EndPoint, hitInfo.Operational.WorldPoint, hitInfo.Operational.WorldNormal, hitInfo.Structural.WorldPoint, hitInfo.Structural.WorldNormal);
			bool hit = false;
			while (_damageTimeRemaining <= 0f)
			{
				_damageTimeRemaining += Rules.HitInterval.GetValue(Part, _effectsScale);
				if (hitInfo.Operational.Hit.Part != null)
				{
					DoHitEffect(hitInfo.Operational.Hit.Part.Ship, hitInfo.Operational.Hit.Part, hitInfo.Operational.Hit.Collider, null, null, Rules.HitOperational, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (hitInfo.AllStructuralHits != null)
				{
					for (int hitIdx = 0; hitIdx < hitInfo.AllStructuralHits.Count; hitIdx++)
					{
						StructuralHitInfo structuralHit = hitInfo.AllStructuralHits[hitIdx];
						if (structuralHit.Part != null)
						{
							DoHitEffect(structuralHit.Part.Ship, structuralHit.Part, structuralHit.Collider, null, null, Rules.HitStructural, structuralHit.WorldPoint, worldSpawnDir, structuralHit.WorldNormal, hitIdx + 1);
							hit = true;
						}
					}
				}
				else if (hitInfo.Structural.Part != null)
				{
					DoHitEffect(hitInfo.Structural.Part.Ship, hitInfo.Structural.Part, hitInfo.Structural.Collider, null, null, Rules.HitStructural, hitInfo.Structural.WorldPoint, worldSpawnDir, hitInfo.Structural.WorldNormal, 1);
					hit = true;
				}
				if (hitInfo.Operational.Hit.Shield != null)
				{
					DoHitEffect(hitInfo.Operational.Hit.Shield.Ship, hitInfo.Operational.Hit.Shield.Part, null, hitInfo.Operational.Hit.Shield, null, Rules.HitShield, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (hitInfo.Operational.Hit.Crew != null)
				{
					DoHitEffect(null, null, null, null, hitInfo.Operational.Hit.Crew, Rules.HitCrew, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (hitInfo.Operational.Hit.Attenuator != null)
				{
					DoHitEffect(null, null, null, null, null, Rules.HitAttenuator, hitInfo.Operational.WorldPoint, worldSpawnDir, hitInfo.Operational.WorldNormal);
					hit = true;
				}
				if (!hit)
				{
					DoHitEffect(null, null, null, null, null, Rules.HitNothing, hitInfo.EndPoint, worldSpawnDir, (hitInfo.EndPoint - worldSpawnLoc).Normalize());
				}
				HitIntervalElapsed?.Invoke(this, _effectsScale);
			}
			if (hit)
			{
				if (!_hitStartTime.HasValue || _hitEndTime.HasValue)
				{
					_hitStartTime = Sim.LogicalTime;
					_hitEndTime = null;
				}
			}
			else if (_hitStartTime.HasValue)
			{
				Time valueOrDefault = _hitEndTime.GetValueOrDefault();
				if (!_hitEndTime.HasValue)
				{
					valueOrDefault = Sim.LogicalTime;
					_hitEndTime = valueOrDefault;
				}
			}
			e_valueChanged?.Invoke(this, EventArgs.Empty);
			_emissionTimeRemaining -= Sim.FixedUpdater.Interval;
			_damageTimeRemaining -= Sim.FixedUpdater.Interval;
		}
		finally
		{
			((IDisposable)hitInfo/*cast due to constrained. prefix*/).Dispose();
		}
	}

	protected void UpdateMediaNodes(Part? hitOperationalPart, Part? hitStructuralPart, ArcShield? hitOperationalShield, SpaceCrew? hitCrew, IBeamAttenuator? hitAttenuator, Halfling.Geometry.Vector2 worldSpawnLoc, Direction worldSpawnDir, Halfling.Geometry.Vector2 endPoint, Halfling.Geometry.Vector2 hitOperationalWorldPoint, Halfling.Geometry.Vector2 hitOperationalWorldNormal, Halfling.Geometry.Vector2 hitStructuralWorldPoint, Halfling.Geometry.Vector2 hitStructuralWorldNormal)
	{
		if (hitOperationalPart != null)
		{
			MultiMediaEffectNode conditionalNode = StartMediaEffect(hitOperationalPart.Ship, hitOperationalPart, null, null, Rules.HitOperational, hitOperationalWorldPoint, worldSpawnDir, hitOperationalWorldNormal, ref _hitOperationalEffect, _conditionalData?.HitOperationalEffect);
			if (_conditionalData != null)
			{
				_conditionalData.HitOperationalEffect = conditionalNode;
			}
		}
		else
		{
			StopMediaEffect(ref _hitOperationalEffect);
			if (_conditionalData != null)
			{
				StopMediaEffect(ref _conditionalData.HitOperationalEffect);
			}
		}
		if (hitStructuralPart != null)
		{
			MultiMediaEffectNode conditionalNode2 = StartMediaEffect(hitStructuralPart.Ship, hitStructuralPart, null, null, Rules.HitStructural, hitStructuralWorldPoint, worldSpawnDir, hitStructuralWorldNormal, ref _hitStructuralEffect, _conditionalData?.HitStructuralEffect);
			if (_conditionalData != null)
			{
				_conditionalData.HitStructuralEffect = conditionalNode2;
			}
		}
		else
		{
			StopMediaEffect(ref _hitStructuralEffect);
			if (_conditionalData != null)
			{
				StopMediaEffect(ref _conditionalData.HitStructuralEffect);
			}
		}
		if (hitOperationalShield != null)
		{
			MultiMediaEffectNode conditionalNode3 = StartMediaEffect(hitOperationalShield.Ship, hitOperationalShield.Part, hitOperationalShield, null, Rules.HitShield, hitOperationalWorldPoint, worldSpawnDir, hitOperationalWorldNormal, ref _hitShieldEffect, _conditionalData?.HitShieldEffect);
			if (_conditionalData != null)
			{
				_conditionalData.HitShieldEffect = conditionalNode3;
			}
		}
		else
		{
			StopMediaEffect(ref _hitShieldEffect);
			if (_conditionalData != null)
			{
				StopMediaEffect(ref _conditionalData.HitShieldEffect);
			}
		}
		if (hitCrew != null)
		{
			MultiMediaEffectNode conditionalNode4 = StartMediaEffect(null, null, null, hitCrew, Rules.HitCrew, hitOperationalWorldPoint, worldSpawnDir, hitOperationalWorldNormal, ref _hitCrewEffect, _conditionalData?.HitCrewEffect);
			if (_conditionalData != null)
			{
				_conditionalData.HitCrewEffect = conditionalNode4;
			}
		}
		else
		{
			StopMediaEffect(ref _hitCrewEffect);
			if (_conditionalData != null)
			{
				StopMediaEffect(ref _conditionalData.HitShieldEffect);
			}
		}
		if (hitAttenuator != null)
		{
			StartMediaEffect(null, null, null, null, Rules.HitAttenuator, hitOperationalWorldPoint, worldSpawnDir, hitOperationalWorldNormal, ref _hitAttenuatorEffect, null);
		}
		else
		{
			StopMediaEffect(ref _hitAttenuatorEffect);
		}
		if (hitOperationalPart == null && hitStructuralPart == null && hitOperationalShield == null && hitCrew == null && hitAttenuator == null)
		{
			MultiMediaEffectNode conditionalNode5 = StartMediaEffect(null, null, null, null, Rules.HitNothing, endPoint, worldSpawnDir, (endPoint - worldSpawnLoc).Normalize(), ref _hitNothingEffect, _conditionalData?.HitNothingEffect);
			if (_conditionalData != null)
			{
				_conditionalData.HitNothingEffect = conditionalNode5;
			}
		}
		else
		{
			StopMediaEffect(ref _hitNothingEffect);
			if (_conditionalData != null)
			{
				StopMediaEffect(ref _conditionalData.HitNothingEffect);
			}
		}
	}

	/// <summary>
	/// Outputs the part (if any) and world point hit by the emitted beam.
	/// </summary>
	protected HitInfo GetHitInfo(Halfling.Geometry.Vector2 worldSpawnLoc, Direction worldSpawnDir, bool isInit)
	{
		float range = GetCurrentRange();
		HitInfo info = new HitInfo
		{
			Length = range
		};
		float prevLength = (isInit ? range : _length);
		if (Rules.ClipRangeToTarget)
		{
			ITarget target = GetFireTarget(checkProhibited: false);
			if (target != null && target.ExistsInSim(Sim))
			{
				float distToTarget = worldSpawnLoc.DistanceTo(target.DetWorldCenter);
				info.Length = Mathx.Min(info.Length, distToTarget);
			}
		}
		Halfling.Geometry.Vector2 spawnDirVector = Halfling.Geometry.Vector2.FromAngle(worldSpawnDir);
		info.EndPoint = worldSpawnLoc + spawnDirVector * info.Length;
		Halfling.Geometry.Vector2 antiPhaseWorldSpawnLoc = ((Rules.AntiPhasingRaycastDistance > 0f) ? (worldSpawnLoc - spawnDirVector * Rules.AntiPhasingRaycastDistance) : worldSpawnLoc);
		if (Rules.RandomOffsetRadius.HasValue)
		{
			float t = Mathx.InverseLerp(0f, range, info.Length);
			float radius = Mathx.Lerp(Rules.RandomOffsetRadius.Value.Min.GetValue(Part, _effectsScale), Rules.RandomOffsetRadius.Value.Max.GetValue(Part, _effectsScale), t);
			Circle circle = new Circle(in info.EndPoint, radius);
			info.EndPoint = Ship.Rand.PointInside(circle);
		}
		_tempWorldSpawnLoc = worldSpawnLoc;
		Halfling.Geometry.Vector2 initialBeamEnd = info.EndPoint;
		if (Rules.ColliderOverlapTest)
		{
			Fixture overlappingFixture = DoPointTest(worldSpawnLoc);
			if (overlappingFixture != null)
			{
				info.Operational.WorldPoint = worldSpawnLoc;
				info.Operational.WorldNormal = -spawnDirVector;
				info.Length = 0f;
				info.EndPoint = worldSpawnLoc;
				_SetOperationalAttenuationInfo(overlappingFixture);
				info.Operational.Hit = _GetOperationalHitObject(0f, worldSpawnLoc, overlappingFixture);
				return info;
			}
		}
		float primaryRaycastRadius = Rules.Width / 2f;
		RaycastResult operationalRaycast = DoOperationalRaycast(antiPhaseWorldSpawnLoc, info.EndPoint, primaryRaycastRadius);
		if (_WasEmitterBlocked())
		{
			operationalRaycast = operationalRaycast with
			{
				WorldPoint = worldSpawnLoc
			};
			_SetOperationalInfo(0f);
			return info;
		}
		float operationalDistance = ((operationalRaycast.Fixture != null) ? worldSpawnLoc.DistanceTo(operationalRaycast.WorldPoint) : float.PositiveInfinity);
		if (operationalRaycast.Fixture != null)
		{
			info.EndPoint = operationalRaycast.WorldPoint;
			info.Length = operationalDistance;
		}
		RaycastResult structuralRaycast = DoStructuralRaycast(worldSpawnLoc, info.EndPoint, primaryRaycastRadius);
		float structuralDistance = ((structuralRaycast.Fixture != null) ? worldSpawnLoc.DistanceTo(structuralRaycast.WorldPoint) : float.PositiveInfinity);
		if (_TryGetSecondaryInfo())
		{
			return info;
		}
		if (structuralRaycast.Fixture != null)
		{
			_SetStructuralInfo();
			if (!Rules.PenetratesStructure)
			{
				_OverwriteInfoWithStructuralHit();
				return info;
			}
			_CollectAllStructuralHits();
		}
		if (operationalRaycast.Fixture != null)
		{
			_SetOperationalInfo(operationalDistance);
		}
		if (Rules.KeepLengthWhenHitNothing && _HitNothing())
		{
			info.Length = prevLength;
			info.EndPoint = worldSpawnLoc + Halfling.Geometry.Vector2.FromAngle(worldSpawnDir) * info.Length;
		}
		return info;
		void _CollectAllStructuralHits()
		{
			info.AllStructuralHits = TempList<StructuralHitInfo>.Alloc();
			if (!(structuralRaycast.Fixture?.Body?.UserData is Ship hitShip))
			{
				return;
			}
			Segment localSegment = new Segment(hitShip.DetTransformPointFromWorld(structuralRaycast.WorldPoint), hitShip.DetTransformPointFromWorld(info.EndPoint));
			using TempList<IntVector2> cells = TempList<IntVector2>.Alloc();
			localSegment.Raytrace(cells);
			foreach (IntVector2 item in cells)
			{
				IntVector2 cell = item;
				if (info.AllStructuralHits.Count >= (Rules.HitStructural?.MaxStructuralPenetrations ?? int.MaxValue))
				{
					break;
				}
				Part part = hitShip.Parts[cell];
				if (part != null && part.Rules.HealthType == HealthType.Structural)
				{
					Halfling.Geometry.Vector2 shipPoint = localSegment.FindClosestPoint((Halfling.Geometry.Vector2)cell + Halfling.Geometry.Vector2.Half);
					Halfling.Geometry.Vector2 worldPoint = hitShip.DetTransformPointToWorld(shipPoint);
					float distance = worldSpawnLoc.DistanceTo(in worldPoint);
					Halfling.Geometry.Vector2 hitNormal = (worldSpawnLoc - worldPoint).Normalize();
					if (_ValidateHitObject(hitShip, distance))
					{
						info.AllStructuralHits.Add(new StructuralHitInfo(part, null, worldPoint, hitNormal));
					}
				}
			}
		}
		HitObject _GetOperationalHitObject(float distance, Halfling.Geometry.Vector2 hitWorldPoint, Fixture? fixture)
		{
			if (fixture == null)
			{
				return default;
			}
			if (fixture.UserData is SpaceCrew crew && _ValidateHitObject(crew, distance))
			{
				return new HitObject(null, null, null, crew, null);
			}
			if (!(fixture.Body?.UserData is Ship ship) || !_ValidateHitObject(ship, distance))
			{
				return default;
			}
			if (fixture.UserData is ArcShield { IsOperational: not false } shield)
			{
				return new HitObject(null, null, shield, null, null);
			}
			Part hitPart = ship.Physics.GetContactPart(fixture, hitWorldPoint, out BaseCollider collider);
			return new HitObject(hitPart, collider, null, null, null);
		}
		bool _HitNothing()
		{
			if (!info.Operational.Hit.HasObject())
			{
				return info.Structural.Part == null;
			}
			return false;
		}
		bool _IsSecondaryOverridden()
		{
			EffectFilter filter = Rules.SecondaryOverrideFilter;
			if (filter == null)
			{
				return false;
			}
			HitObject hit = _GetOperationalHitObject(operationalDistance, operationalRaycast.WorldPoint, operationalRaycast.Fixture);
			if (hit.Part != null)
			{
				return filter.ValidateHitShipAndPart(hit.Part.Ship, hit.Part, Ship, Ship.Metadata.PlayerIndex, GetShipTarget(checkProhibited: true));
			}
			if (hit.Shield != null)
			{
				return filter.ValidateHitShield(hit.Shield, Ship, Ship.Metadata.PlayerIndex, GetShipTarget(checkProhibited: true));
			}
			if (hit.Crew != null)
			{
				return filter.ValidateHitCrew(hit.Crew, Ship, Ship.Metadata.PlayerIndex, GetShipTarget(checkProhibited: true));
			}
			return false;
		}
		void _OverwriteInfoWithStructuralHit()
		{
			info.Operational = default;
			info.EndPoint = structuralRaycast.WorldPoint;
			info.Length = structuralDistance;
		}
		void _SetOperationalAttenuationInfo(Fixture fixture)
		{
			ModifiableInt attenuationLimit = Rules.AttenuationLimit;
			if (attenuationLimit != null && fixture.Body?.UserData is BulletData bulletData)
			{
				IBeamAttenuator attenuator = bulletData.BeamAttenuator;
				if (attenuator != null)
				{
					attenuator.AttenuateBeam(new Segment(in worldSpawnLoc, in initialBeamEnd), attenuationLimit.GetValue(Part, _effectsScale));
					info.Operational.Hit = new HitObject(null, null, null, null, attenuator);
				}
			}
		}
		void _SetOperationalInfo(float distance)
		{
			Fixture fixture = operationalRaycast.Fixture;
			if (fixture != null)
			{
				info.Operational.WorldPoint = operationalRaycast.WorldPoint;
				info.Operational.WorldNormal = operationalRaycast.WorldNormal;
				info.Length = distance;
				info.EndPoint = operationalRaycast.WorldPoint;
				_SetOperationalAttenuationInfo(fixture);
				info.Operational.Hit = _GetOperationalHitObject(distance, operationalRaycast.WorldPoint, fixture);
			}
		}
		void _SetStructuralInfo()
		{
			Fixture fixture = structuralRaycast.Fixture;
			if (fixture != null)
			{
				StructuralHitInfo? hitInfo = _TryGetStructuralHitInfo(fixture, structuralRaycast.WorldPoint, structuralRaycast.WorldNormal, structuralDistance);
				if (hitInfo.HasValue)
				{
					info.Structural = hitInfo.Value;
				}
			}
		}
		bool _TryGetSecondaryInfo()
		{
			float? num = Rules.SecondaryWidth?.GetValue(Part, _effectsScale);
			RaycastHitInfo raycastInfo;
			float distance;
			if (num.HasValue)
			{
				float width = num.GetValueOrDefault();
				if (!(width <= 0f))
				{
					if (_IsSecondaryOverridden())
					{
						return false;
					}
					raycastInfo = DoSecondaryRaycast(worldSpawnLoc, info.EndPoint, width / 2f);
					if (raycastInfo.HitResult.Fixture == null)
					{
						return false;
					}
					distance = worldSpawnLoc.DistanceTo(raycastInfo.HitResult.WorldPoint);
					if (distance > operationalDistance)
					{
						return false;
					}
					if (structuralDistance < distance)
					{
						_SetStructuralInfo();
						if (Rules.PenetratesStructure)
						{
							Part? part = raycastInfo.HitObject.Part;
							if (part == null || part.Rules.HealthType != HealthType.Structural)
							{
								goto IL_0102;
							}
						}
						_OverwriteInfoWithStructuralHit();
						return true;
					}
					goto IL_0102;
				}
			}
			return false;
			IL_0102:
			info.Operational.WorldPoint = raycastInfo.HitResult.WorldPoint;
			info.Operational.WorldNormal = raycastInfo.HitResult.WorldNormal;
			info.Length = distance;
			info.EndPoint = raycastInfo.HitResult.WorldPoint;
			info.Operational.Hit = raycastInfo.HitObject;
			return true;
		}
		StructuralHitInfo? _TryGetStructuralHitInfo(Fixture fixture, Halfling.Geometry.Vector2 hitPoint, Halfling.Geometry.Vector2 hitNormal, float hitDistance)
		{
			if (!(fixture.Body?.UserData is Ship ship))
			{
				return null;
			}
			if (!_ValidateHitObject(ship, hitDistance))
			{
				return null;
			}
			Part hitPart = ship.Physics.GetContactPart(fixture, hitPoint, out BaseCollider collider);
			if (hitPart == null)
			{
				return null;
			}
			return new StructuralHitInfo(hitPart, collider, hitPoint, hitNormal);
		}
		bool _ValidateHitObject(SimObject obj, float dist)
		{
			if (obj.Sim == Sim)
			{
				if (!(_initHitObjectID == obj.UniqueID))
				{
					return dist <= Rules.Range.GetValue(Part, _effectsScale);
				}
				return true;
			}
			return false;
		}
		bool _WasEmitterBlocked()
		{
			if (Rules.AntiPhasingRaycastDistance <= 0f || operationalRaycast.Fixture == null)
			{
				return false;
			}
			Halfling.Geometry.Vector2 relativeHitLocation = operationalRaycast.WorldPoint - worldSpawnLoc;
			return spawnDirVector.Dot(in relativeHitLocation) < 0f;
		}
	}

	private Fixture? DoPointTest(Halfling.Geometry.Vector2 worldOrigin)
	{
		Category categories = Category.Cat2 | Category.Cat9;
		if (Rules.CrewCollisions.AffectsCrew)
		{
			categories |= Category.Cat10;
		}
		if (Rules.AttenuationLimit != null)
		{
			categories |= Category.Cat12;
		}
		return Sim.PhysicsWorld.TestPointFirst(worldOrigin, categories, ValidatePointTest);
	}

	private bool ValidatePointTest(Fixture fixture, Halfling.Geometry.Vector2 worldPoint)
	{
		System.Numerics.Vector2 worldPointNumerics = worldPoint;
		if (fixture.TestPoint(ref worldPointNumerics))
		{
			return _validateHit(fixture, worldPoint);
		}
		return false;
	}

	private RaycastResult DoOperationalRaycast(Halfling.Geometry.Vector2 worldOrigin, Halfling.Geometry.Vector2 endPoint, float radius)
	{
		Category categories = Category.Cat2 | Category.Cat9;
		if (Rules.CrewCollisions.AffectsCrew)
		{
			categories |= Category.Cat10;
		}
		if (Rules.AttenuationLimit != null)
		{
			categories |= Category.Cat12;
		}
		Fixture fixture = Sim.PhysicsWorld.RayCastFirst(worldOrigin, endPoint, out var hitPoint, out var hitNormal, categories, radius, _validateHit);
		return new RaycastResult(fixture, hitPoint, hitNormal);
	}

	private RaycastResult DoStructuralRaycast(Halfling.Geometry.Vector2 worldOrigin, Halfling.Geometry.Vector2 endPoint, float radius)
	{
		Fixture fixture = Sim.PhysicsWorld.RayCastFirst(worldOrigin, endPoint, out var hitPoint, out var hitNormal, Category.Cat3, radius, _validateHit);
		return new RaycastResult(fixture, hitPoint, hitNormal);
	}

	private RaycastHitInfo DoSecondaryRaycast(Halfling.Geometry.Vector2 worldOrigin, Halfling.Geometry.Vector2 endPoint, float radius)
	{
		Category categories = Category.None;
		if (Rules.SecondaryFilter.OperationalHealth)
		{
			categories |= Category.Cat2;
		}
		if (Rules.SecondaryFilter.StructuralHealth)
		{
			categories |= Category.Cat3;
		}
		if (Rules.SecondaryFilter.Shields)
		{
			categories |= Category.Cat9;
		}
		if (Rules.SecondaryFilter.Crew)
		{
			categories |= Category.Cat10;
		}
		var (fixture, data) = Sim.PhysicsWorld.RayCastFirst(worldOrigin, endPoint, out var hitPoint, out var hitNormal, ValidateSecondaryHit, categories, radius);
		return new RaycastHitInfo(new RaycastResult(fixture, hitPoint, hitNormal), (data as HitObject?).GetValueOrDefault());
	}

	/// <summary>
	/// Called to validate beam raycast hits.
	/// </summary>
	private bool ValidateHit(Fixture fixture, Halfling.Geometry.Vector2 worldPoint)
	{
		if (fixture.UserData is ArcShield shield)
		{
			if (Rules.ShieldCollisions.ValidateHitShield(shield, Ship, null, GetShipTarget(checkProhibited: true)))
			{
				return shield.ValidateShieldHit(worldPoint, (worldPoint - _tempWorldSpawnLoc) * 10000f);
			}
			return false;
		}
		object userData = fixture.Body.UserData;
		if (!(userData is Ship ship))
		{
			if (!(userData is SpaceCrew sc))
			{
				if (userData is BulletData bulletData)
				{
					if (bulletData.BeamAttenuator is BulletComponent bc)
					{
						return Rules.AttenuatorCollisions.ValidateHitBullet(bc.Bullet, Ship);
					}
					return true;
				}
				throw new NotSupportedException();
			}
			return Rules.CrewCollisions.ValidateHitCrew(sc, Ship, null, GetShipTarget(checkProhibited: true));
		}
		return IsShipHitValid(ship, fixture);
	}

	private bool IsShipHitValid(Ship hitShip, Fixture hitFixture)
	{
		if (!Rules.FriendlyShipLowCollisions && _IsFixtureLow() && !_CanDamageShip())
		{
			return false;
		}
		if (!Rules.FriendlyShipHighCollisions && _IsFixtureHigh() && !_CanDamageShip())
		{
			return false;
		}
		if (!Rules.NonFriendlyShipLowCollisions && _IsFixtureLow() && _CanDamageShip())
		{
			return false;
		}
		if (!Rules.NonFriendlyShipHighCollisions && _IsFixtureHigh() && _CanDamageShip())
		{
			return false;
		}
		if (_IsStructural() && Rules.PenetratesStructure && !hitShip.CanBeDamagedBy(Ship, GetShipTarget(checkProhibited: true), HealthType.Structural))
		{
			return false;
		}
		return true;
		bool _CanDamageShip()
		{
			return hitShip.CanBeDamagedBy(Ship, _GetNonSourceShipTarget(), HealthType.Structural);
		}
		Ship? _GetNonSourceShipTarget()
		{
			Ship ret = GetShipTarget(checkProhibited: true);
			if (ret == Ship)
			{
				return null;
			}
			return ret;
		}
		bool _IsFixtureHigh()
		{
			return hitFixture.CollisionCategories.HasFlag(Category.Cat5);
		}
		bool _IsFixtureLow()
		{
			return hitFixture.CollisionCategories.HasFlag(Category.Cat4);
		}
		bool _IsStructural()
		{
			return hitFixture.CollisionCategories.HasFlag(Category.Cat3);
		}
	}

	private (bool, object?) ValidateSecondaryHit(Fixture fixture, Halfling.Geometry.Vector2 worldPoint)
	{
		if (fixture.UserData is ArcShield shield)
		{
			bool valid = Rules.SecondaryFilter.ValidateHitShield(shield, Ship, null, GetShipTarget(checkProhibited: true)) && shield.ValidateShieldHit(worldPoint, (worldPoint - _tempWorldSpawnLoc) * 10000f);
			return (valid, valid ? ((object)new HitObject(null, null, shield, null, null)) : null);
		}
		object userData = fixture.Body.UserData;
		if (!(userData is SpaceCrew crew))
		{
			if (userData is Ship ship)
			{
				if (!IsShipHitValid(ship, fixture) || !_FilterHitShip(ship) || !_FilterHitPart(ship, out var hitPart, out var hitCollider))
				{
					return (false, null);
				}
				return (true, new HitObject(hitPart, hitCollider, null, null, null));
			}
			throw new NotSupportedException();
		}
		bool valid2 = Rules.SecondaryFilter.ValidateHitCrew(crew, Ship, _GetSourcePlayerIndex(), GetShipTarget(checkProhibited: true));
		return (valid2, valid2 ? new HitObject(null, null, null, crew, null) : default(HitObject));
		bool _FilterHitPart(Ship hitShip, [NotNullWhen(true)] out Part? reference, out BaseCollider? hitCollider2)
		{
			reference = hitShip.Physics.GetContactPart(fixture, worldPoint, out hitCollider2);
			return Rules.SecondaryFilter.ValidateHitPart(reference);
		}
		bool _FilterHitShip(Ship hitShip)
		{
			return Rules.SecondaryFilter.ValidateHitShip(hitShip, Ship, _GetSourcePlayerIndex(), GetShipTarget(checkProhibited: true));
		}
		int _GetSourcePlayerIndex()
		{
			return Sim.CurrentActionSourcePlayer?.PlayerId ?? Ship.Metadata.PlayerIndex;
		}
	}

	/// <summary>
	/// Applies beam hit effects.
	/// </summary>
	protected void DoHitEffect(Ship? hitShip, Part? hitPart, BaseCollider? hitCollider, ArcShield? hitShield, SpaceCrew? hitCrew, BeamEmitterRules.BeamHitRules? hitRules, Halfling.Geometry.Vector2 worldPoint, Direction worldRot, Halfling.Geometry.Vector2 hitNormal, int structuralHitNumber = 0)
	{
		if (hitRules == null)
		{
			return;
		}
		ConditionalEffectData? conditionalData = _conditionalData;
		bool doConditionalEffects = conditionalData != null && conditionalData.Toggle?.IsToggleOn == true && hitRules.ConditionalHitEffects != null;
		if (hitRules.HitEffects == null && !doConditionalEffects)
		{
			return;
		}
		Halfling.Geometry.Vector2 frameOfReference = (BulletFrameOfReference)(((int?)hitRules.FrameOfReference) ?? ((hitShip == null || !hitShip.ExistsInSim(Sim)) ? 1 : 3)) switch
		{
			BulletFrameOfReference.Grid => Halfling.Geometry.Vector2.Zero, 
			BulletFrameOfReference.Inherit => (Halfling.Geometry.Vector2)Ship.Physics.Body.LinearVelocity, 
			BulletFrameOfReference.Bullet => throw new NotSupportedException("Cannot use a Bullet as a frame of reference in a beam emitter."), 
			BulletFrameOfReference.HitObject => (Halfling.Geometry.Vector2)(hitShip?.Physics.Body.GetLinearVelocityFromWorldPoint(worldPoint) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero)), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		Halfling.Geometry.Vector2 offsetWorldPoint = worldPoint;
		if (hitRules.Offset != Halfling.Geometry.Vector2.Zero)
		{
			offsetWorldPoint += hitRules.Offset.RotateAroundOrigin(worldRot);
		}
		using HitEffectParams ep = HitEffectParams.Alloc(Sim, offsetWorldPoint, Part.Buffs);
		ep.EffectScale = hitRules.HitEffectsScale.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.HitEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.HitEffectsScaleOverRampUp, GetRampUpT());
		if (structuralHitNumber > 0 && hitPart != null && hitPart.Rules.HealthType == HealthType.Structural)
		{
			float? structuralDamageScale = hitRules.GetStructuralDamageScale(structuralHitNumber);
			if (!structuralDamageScale.HasValue)
			{
				return;
			}
			ep.EffectScale *= structuralDamageScale.Value;
		}
		ep.FrameOfReference = frameOfReference;
		ep.WorldDirection = (Rules.UseHitNormalAsWorldDirection ? (-hitNormal).Direction : worldRot);
		ep.SourceShip = Ship;
		ep.SourcePlayerIndex = Ship.Metadata.PlayerIndex;
		ep.SourcePart = Part;
		ep.SourceShipRelativePoint = ShipLocation;
		ep.CurrentActionSourcePlayer = Sim.CurrentActionSourcePlayer ?? new ActionSourcePlayer(Ship.Metadata.PlayerIndex, Sim.LogicalTime);
		ep.HitShip = hitShip;
		ep.HitPart = hitPart;
		ep.HitCollider = hitCollider;
		ep.HitShield = hitShield;
		ep.HitCrew = hitCrew;
		ep.Target = GetFireTarget(checkProhibited: true);
		ep.TargetShip = GetShipTarget(checkProhibited: true);
		if (hitRules.HitEffects != null)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, hitRules.HitEffects, ep);
		}
		if (doConditionalEffects)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, hitRules.ConditionalHitEffects, ep);
		}
	}

	/// <summary>
	/// Creates a one-shot media effect at the specified location.
	/// </summary>
	protected void DoOneShotMediaEffect(Ship? hitShip, Part? hitPart, ArcShield? hitShield, SpaceCrew? hitCrew, BeamEmitterRules.BeamHitRules? hitRules, Halfling.Geometry.Vector2 worldPoint, Direction worldRot, Halfling.Geometry.Vector2 worldHitNormal)
	{
		if (hitRules == null)
		{
			return;
		}
		ConditionalEffectData? conditionalData = _conditionalData;
		bool doConditionalEffects = conditionalData != null && conditionalData.Toggle?.IsToggleOn == true && hitRules.ConditionalMediaEffects != null;
		Halfling.Geometry.Vector2 frameOfReference;
		Halfling.Geometry.Vector2 loc;
		if (hitRules.MediaEffects != null || doConditionalEffects)
		{
			switch ((BulletFrameOfReference)(((int?)hitRules.FrameOfReference) ?? ((hitShip == null || !hitShip.ExistsInSim(Sim)) ? 1 : 3)))
			{
			case BulletFrameOfReference.Grid:
				frameOfReference = Halfling.Geometry.Vector2.Zero;
				break;
			case BulletFrameOfReference.Inherit:
				frameOfReference = Ship.Physics.Body.LinearVelocity;
				break;
			case BulletFrameOfReference.Bullet:
				throw new NotSupportedException("Cannot use a Bullet as a frame of reference in a beam emitter.");
			case BulletFrameOfReference.HitObject:
				frameOfReference = hitShip?.Physics.Body.GetLinearVelocityFromWorldPoint(worldPoint) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			loc = hitShip?.ConvertWorldPointFromDeterministic(worldPoint) ?? worldPoint;
			if (hitRules.Offset != Halfling.Geometry.Vector2.Zero)
			{
				loc += hitRules.Offset.RotateAroundOrigin(worldRot);
			}
			if (hitRules.MediaEffects != null)
			{
				_PlayEffects(hitRules.MediaEffects);
			}
			if (doConditionalEffects)
			{
				_PlayEffects(hitRules.ConditionalMediaEffects);
			}
		}
		void _PlayEffects(MultiMediaEffectRules effects)
		{
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(effects, Sim, loc, worldRot, Ship.WorldUniformScale);
			fx.Parameters.AddBuffs(Part.Buffs);
			if (Rules.HasCustomColorChannels())
			{
				Func<IEffectAnchor, Color> color = GetEffectColor;
				fx.SetAnchor(this, default, default, null, color, setLoc: false, setRot: false);
			}
			fx.Parameters.Intensity = hitRules.MediaEffectsScale.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
			fx.Parameters.FrameOfReference = frameOfReference;
			fx.Parameters.WorldVelocity = frameOfReference;
			fx.Parameters.SourceShip = Ship;
			fx.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
			fx.Parameters.HitShip = hitShip;
			fx.Parameters.HitPart = hitPart;
			fx.Parameters.HitShield = hitShield;
			fx.Parameters.HitCrew = hitCrew;
			fx.Parameters.HitNormal = worldHitNormal;
			fx.PlayOneShot();
		}
	}

	/// <summary>
	/// Creates a (or updates the existing) media effect at the specified location.
	/// </summary>
	/// <returns>The created/updated conditional effect node.</returns>
	private MultiMediaEffectNode? StartMediaEffect(Ship? hitShip, Part? hitPart, ArcShield? hitShield, SpaceCrew? hitCrew, BeamEmitterRules.BeamHitRules? hitRules, Halfling.Geometry.Vector2 worldLoc, Direction worldRot, Halfling.Geometry.Vector2 worldHitNormal, ref MultiMediaEffectNode? mediaEffect, MultiMediaEffectNode? conditionalEffectNode)
	{
		if (hitRules == null)
		{
			return conditionalEffectNode;
		}
		ConditionalEffectData? conditionalData = _conditionalData;
		bool doConditionalEffects = conditionalData != null && conditionalData.Toggle?.IsToggleOn == true && hitRules.ConditionalMediaEffects != null;
		if (hitRules.MediaEffects == null && !doConditionalEffects)
		{
			return conditionalEffectNode;
		}
		Halfling.Geometry.Vector2 loc = hitShip?.ConvertWorldPointFromDeterministic(worldLoc) ?? worldLoc;
		if (hitRules.Offset != Halfling.Geometry.Vector2.Zero)
		{
			loc += hitRules.Offset.RotateAroundOrigin(worldRot);
		}
		Halfling.Geometry.Vector2 frameOfReference = (BulletFrameOfReference)(((int?)hitRules.FrameOfReference) ?? ((hitShip == null || !hitShip.ExistsInSim(Sim)) ? 1 : 3)) switch
		{
			BulletFrameOfReference.Grid => Halfling.Geometry.Vector2.Zero, 
			BulletFrameOfReference.Inherit => (Halfling.Geometry.Vector2)Ship.Physics.Body.LinearVelocity, 
			BulletFrameOfReference.Bullet => throw new NotSupportedException("Cannot use a Bullet as a frame of reference in a beam emitter."), 
			BulletFrameOfReference.HitObject => (Halfling.Geometry.Vector2)(hitShip?.Physics.Body.GetLinearVelocityFromWorldPoint(worldLoc) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero)), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (hitRules.MediaEffects != null)
		{
			mediaEffect = _StartEffect(hitRules.MediaEffects, mediaEffect);
		}
		if (doConditionalEffects)
		{
			conditionalEffectNode = _StartEffect(hitRules.ConditionalMediaEffects, conditionalEffectNode);
		}
		return conditionalEffectNode;
		MultiMediaEffectNode? _StartEffect(MultiMediaEffectRules effectRules, MultiMediaEffectNode? node)
		{
			bool play;
			if (node == null)
			{
				node = MultiMediaEffectNode.Alloc(effectRules, Sim, loc, worldRot, Ship.WorldUniformScale);
				node.Parameters.AddBuffs(Part.Buffs);
				if (Rules.HasCustomColorChannels())
				{
					MultiMediaEffectNode? multiMediaEffectNode = node;
					Func<IEffectAnchor, Color> color = GetEffectColor;
					multiMediaEffectNode.SetAnchor(this, default, default, null, color, setLoc: false, setRot: false);
				}
				play = true;
			}
			else
			{
				node.Location = loc;
				node.Rotation = worldRot;
				play = false;
			}
			node.Parameters.FrameOfReference = frameOfReference;
			node.Parameters.WorldVelocity = frameOfReference;
			node.Parameters.Intensity = hitRules.MediaEffectsScale.GetValue(Part, _effectsScale) * Mathx.Lerp(Rules.MediaEffectsScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.MediaEffectsScaleOverRampUp, GetRampUpT());
			node.Parameters.SourceShip = Ship;
			node.Parameters.TargetShip = GetShipTarget(checkProhibited: true);
			node.Parameters.HitShip = hitShip;
			node.Parameters.HitPart = hitPart;
			node.Parameters.HitShield = hitShield;
			node.Parameters.HitCrew = hitCrew;
			node.Parameters.HitNormal = worldHitNormal;
			if (_attachedBeamMediaEffectsTo != null)
			{
				Halfling.Geometry.Vector2 locOffset = (Ship.TransformPointFromWorld(loc) - _attachedBeamMediaEffectsTo.ShipLocation).RotateAroundOrigin(0f - (float)_attachedBeamMediaEffectsTo.ShipDirection);
				Direction rotOffset = Ship.TransformRotationFromWorld(worldRot) - (float)_attachedBeamMediaEffectsTo.ShipDirection;
				node.SetAnchor(_attachedBeamMediaEffectsTo, locOffset, rotOffset);
			}
			if (play)
			{
				node.PlayContinuous();
			}
			return node;
		}
	}

	/// <summary>
	/// Stops the specified hit effect from playing.
	/// </summary>
	private static void StopMediaEffect(ref MultiMediaEffectNode? mediaEffect)
	{
		if (mediaEffect != null)
		{
			MultiMediaEffectNode node = mediaEffect;
			node.Sim.EnqueueNonDeterministic(() =>
			{
				node.EndContinuous();
			});
			mediaEffect = null;
		}
	}

	/// <summary>
	/// Returns a multiplier applied to all resource usage by this emitter.
	/// </summary>
	protected override float GetResourceUsageFactor()
	{
		return base.GetResourceUsageFactor() * Mathx.Lerp(Rules.ResourceUsageScaleOverRange, GetRangeT()) * Mathx.Lerp(Rules.ResourceUsageScaleOverRampUp, GetRampUpT());
	}

	/// <summary>
	/// Returns the T value used in range-based interpolation.
	/// </summary>
	private float GetRangeT()
	{
		if (!IsToggleOn)
		{
			return 0f;
		}
		float t = Mathx.InverseLerp(0f, Rules.StretchRange?.GetValue(Part, _effectsScale) ?? Rules.Range.GetValue(Part, _effectsScale), _length);
		if (Rules.InvertRangeScaling)
		{
			t = 1f - t;
		}
		return t;
	}

	/// <summary>
	/// Returns the current ramp-up T value.
	/// </summary>
	private float GetRampUpT()
	{
		Time now = Sim?.LogicalTime ?? Time.Zero;
		float rampUpTime = Rules.RampUpTime.GetValue(Part, _effectsScale);
		if (rampUpTime <= 0f)
		{
			return 1f;
		}
		if (!IsToggleOn)
		{
			return 0f;
		}
		if (!Rules.RequireHitForRampUp)
		{
			return Mathx.InverseLerp(_emitStartTime, _emitStartTime + rampUpTime, now);
		}
		Time? hitStartTime = _hitStartTime;
		if (hitStartTime.HasValue)
		{
			Time startTime = hitStartTime.GetValueOrDefault();
			hitStartTime = _hitEndTime;
			if (hitStartTime.HasValue)
			{
				Time endTime = hitStartTime.GetValueOrDefault();
				float t1 = Mathx.InverseLerp(startTime, startTime + rampUpTime, Mathx.Min(now, endTime));
				float t2 = Mathx.InverseLerp(endTime + rampUpTime, endTime, now);
				return Mathx.Min(t1, t2);
			}
			return Mathx.InverseLerp(startTime, startTime + rampUpTime, now);
		}
		return 0f;
	}
}
