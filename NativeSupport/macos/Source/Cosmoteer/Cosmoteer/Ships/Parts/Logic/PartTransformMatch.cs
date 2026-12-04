using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that causes its transform to constantly track and match the transform of another component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartTransformMatch : OperationalChainablePartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private PartComponent? _matchTransformOf;

	private IPartComponentToggle? _resetTransformWhen;

	[Serialize(Optional = true)]
	private Vector2 _rulesLoc;

	[Serialize(Optional = true, Alias = "_rulesLoc", Write = false)]
	private Vector2 _prevRulesLoc;

	[Serialize(Optional = true)]
	private Direction _rulesRot;

	[Serialize(Optional = true, Alias = "_rulesRot", Write = false)]
	private Direction _prevRulesRot;

	private bool _interpolationUpdateRegistered;

	/// <summary>
	/// Gets the rules for this PartTransformMatch component.
	/// </summary>
	public new PartTransformMatchRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTransformMatchRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new PartTransformMatch component.
	/// </summary>
	public PartTransformMatch(PartTransformMatchRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, _matchTransformOf, "Match Transform Of");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_resetTransformWhen, "Reset Transform When");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_matchTransformOf = part.GetComponent<PartComponent>(Rules.MatchTransformOf);
		_prevRulesLoc = (_rulesLoc = ((Rules.MatchLocationSpeed.HasValue && ToggleOperational) ? _matchTransformOf.RulesLocation : base.GetRulesLocation()));
		_prevRulesRot = (_rulesRot = ((Rules.MatchRotationSpeed.HasValue && ToggleOperational) ? _matchTransformOf.RulesRotation : base.GetRulesRotation()));
		ID<PartComponentRules>? resetTransformWhen = Rules.ResetTransformWhen;
		if (resetTransformWhen.HasValue)
		{
			ID<PartComponentRules> resetTransformWhen2 = resetTransformWhen.GetValueOrDefault();
			_resetTransformWhen = part.GetComponent<IPartComponentToggle>(resetTransformWhen2);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_matchTransformOf = null;
		_resetTransformWhen = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Ship.Parts.RegisterFixedUpdateCallback(18, OnFixedUpdate);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(18, OnFixedUpdate);
		if (_interpolationUpdateRegistered)
		{
			Ship.Parts.UnregisterUpdateCallback(5, OnInterpolationUpdate);
			_interpolationUpdateRegistered = false;
		}
		IsToggleOn = false;
	}

	/// <summary>
	/// Called every tick while operational to update the transform of this component to match that of another component.
	/// </summary>
	private void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		bool resetTransform = _resetTransformWhen != null && _resetTransformWhen.IsToggleOn != Rules.InvertResetTransformWhen;
		bool matched = true;
		bool registerInterpolation = false;
		float? matchLocationSpeed = Rules.MatchLocationSpeed;
		if (matchLocationSpeed.HasValue)
		{
			float locMatchSpeed = matchLocationSpeed.GetValueOrDefault();
			Vector2 desiredLoc;
			float matchSpeed;
			if (resetTransform)
			{
				desiredLoc = base.GetRulesLocation();
				matchSpeed = Rules.ResetLocationSpeed ?? locMatchSpeed;
			}
			else
			{
				desiredLoc = _matchTransformOf.RulesLocation;
				matchSpeed = locMatchSpeed;
			}
			Vector2 newRulesLoc = _rulesLoc.TranslateToward(in desiredLoc, matchSpeed * (float)fixedUpdater.Interval);
			Rect? clampLocationToRect = Rules.ClampLocationToRect;
			if (clampLocationToRect.HasValue)
			{
				newRulesLoc = clampLocationToRect.GetValueOrDefault().ClampPoint(newRulesLoc);
			}
			Circle? clampLocationToCircle = Rules.ClampLocationToCircle;
			if (clampLocationToCircle.HasValue)
			{
				newRulesLoc = clampLocationToCircle.GetValueOrDefault().ClampPoint(in newRulesLoc);
			}
			if (resetTransform || newRulesLoc.DistanceSquaredTo(in desiredLoc) > Rules.ToggleOnLocationThreshold.Squared())
			{
				matched = false;
			}
			if (!newRulesLoc.Equals(in _rulesLoc) || !newRulesLoc.Equals(in _prevRulesLoc))
			{
				_prevRulesLoc = _rulesLoc;
				_rulesLoc = newRulesLoc;
			}
			if (!RulesLocation.Equals(in _rulesLoc))
			{
				if (Rules.InterpolateLocation)
				{
					registerInterpolation = true;
				}
				else
				{
					InvalidateLocation();
				}
			}
		}
		Angle? matchRotationSpeed = Rules.MatchRotationSpeed;
		if (matchRotationSpeed.HasValue)
		{
			Angle rotMatchSpeed = matchRotationSpeed.GetValueOrDefault();
			Direction desiredRot;
			Angle matchSpeed2;
			if (resetTransform)
			{
				desiredRot = base.GetRulesRotation();
				matchSpeed2 = Rules.ResetRotationSpeed ?? rotMatchSpeed;
			}
			else
			{
				desiredRot = _matchTransformOf.RulesRotation;
				matchSpeed2 = rotMatchSpeed;
			}
			Arc? clampRotationToArc = Rules.ClampRotationToArc;
			Direction newRulesRot;
			if (clampRotationToArc.HasValue)
			{
				Arc clampArc = clampRotationToArc.GetValueOrDefault();
				newRulesRot = _rulesRot.RotateToward(desiredRot, (float)matchSpeed2 * (float)fixedUpdater.Interval, clampArc);
			}
			else
			{
				newRulesRot = _rulesRot.RotateToward(desiredRot, (float)matchSpeed2 * (float)fixedUpdater.Interval);
			}
			if (resetTransform || (float)newRulesRot.AngularDistanceTo(desiredRot) > (float)Rules.ToggleOnRotationThreshold)
			{
				matched = false;
			}
			if (!newRulesRot.Equals(_rulesRot) || !newRulesRot.Equals(_prevRulesRot))
			{
				_prevRulesRot = _rulesRot;
				_rulesRot = newRulesRot;
			}
			if (!RulesRotation.Equals(_rulesRot))
			{
				if (Rules.InterpolateRotation)
				{
					registerInterpolation = true;
				}
				else
				{
					InvalidateRotation();
				}
			}
		}
		if (registerInterpolation != _interpolationUpdateRegistered)
		{
			if (registerInterpolation)
			{
				Ship.Parts.RegisterUpdateCallback(5, OnInterpolationUpdate);
			}
			else
			{
				Ship.Parts.UnregisterUpdateCallback(5, OnInterpolationUpdate);
				if (Rules.MatchLocationSpeed.HasValue)
				{
					InvalidateLocation();
				}
				if (Rules.MatchRotationSpeed.HasValue)
				{
					InvalidateRotation();
				}
			}
			_interpolationUpdateRegistered = registerInterpolation;
		}
		IsToggleOn = matched;
	}

	/// <summary>
	/// Called every update to interpolate location and rotation/
	/// </summary>
	private void OnInterpolationUpdate(SceneRoot root)
	{
		if (Rules.InterpolateLocation)
		{
			InvalidateLocation();
		}
		if (Rules.InterpolateRotation)
		{
			InvalidateRotation();
		}
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative location of this component.
	/// </summary>
	protected override Vector2 GetRulesLocation()
	{
		if (Rules.InterpolateLocation)
		{
			return Vector2.Lerp(in _prevRulesLoc, in _rulesLoc, Sim?.FixedUpdater.TValue ?? 1f);
		}
		if (Rules.MatchLocationSpeed.HasValue)
		{
			return _rulesLoc;
		}
		return base.GetRulesLocation();
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative rotation of this component.
	/// </summary>
	protected override Direction GetRulesRotation()
	{
		if (Rules.InterpolateRotation)
		{
			return Direction.Lerp(_prevRulesRot, _rulesRot, Sim?.FixedUpdater.TValue ?? 1f);
		}
		if (Rules.MatchRotationSpeed.HasValue)
		{
			return _rulesRot;
		}
		return base.GetRulesRotation();
	}
}
