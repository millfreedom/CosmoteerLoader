using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Effects;

/// <summary>
/// A part sub-component that maintains a continuous multi-effect while active.
/// </summary>
internal class PartContinuousEffects : OperationalChainablePartComponent
{
	private MultiMediaEffectNode? _effectNode;

	private IPartComponentValue? _factorIntensityWith;

	private IPartComponentColor? _getColorFrom;

	private float _curTweenedIntensity;

	private float _prevTargetIntensity;

	private float _intensityTweenSpeed;

	/// <summary>
	/// Gets the rules for this part continuous multi effect.
	/// </summary>
	public new PartContinuousEffectsRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartContinuousEffectsRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part continuous multi effect component.
	/// </summary>
	public PartContinuousEffects(PartContinuousEffectsRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_factorIntensityWith, "FactorMediaEffectsIntensityWith");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		if (Rules.FactorMediaEffectsIntensityWith.HasValue)
		{
			_factorIntensityWith = part.GetComponent<IPartComponentValue>(Rules.FactorMediaEffectsIntensityWith.Value);
			if (Rules.MinMediaEffectsIntensity.HasValue)
			{
				_factorIntensityWith.ValueChanged += OnIntensityChanged;
			}
		}
		if (Rules.GetColorFrom.HasValue)
		{
			_getColorFrom = part.GetComponent<IPartComponentColor>(Rules.GetColorFrom.Value);
		}
		if (Rules.UpdateMediaBuffs)
		{
			part.BuffAdded += OnBuffsChanged;
			part.BuffUpdated += OnBuffsChanged;
			part.BuffRemoved += OnBuffsChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		if (_factorIntensityWith != null)
		{
			if (Rules.MinMediaEffectsIntensity.HasValue)
			{
				_factorIntensityWith.ValueChanged -= OnIntensityChanged;
			}
			_factorIntensityWith = null;
		}
		_getColorFrom = null;
		if (Rules.UpdateMediaBuffs)
		{
			part.BuffAdded -= OnBuffsChanged;
			part.BuffUpdated -= OnBuffsChanged;
			part.BuffRemoved -= OnBuffsChanged;
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		RefreshEffects();
		if (Rules.MediaEffectsRequireShipInView)
		{
			ShipInViewMonitor.Subscribe(Ship, OnShipWithinViewOfLocalPlayerChanged);
		}
		if (Rules.MaxMediaEffectsZoom.HasValue)
		{
			Sim.Camera.ZoomChanged += OnCameraZoomChanged;
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		RefreshEffects(Rules.PlayEndMediaOnNonOperational);
		if (Rules.MediaEffectsRequireShipInView)
		{
			ShipInViewMonitor.Unsubscribe(Ship, OnShipWithinViewOfLocalPlayerChanged);
		}
		if (Rules.MaxMediaEffectsZoom.HasValue)
		{
			Sim.Camera.ZoomChanged -= OnCameraZoomChanged;
		}
	}

	/// <summary>
	/// Called when the effect intensity has changed.
	/// </summary>
	private void OnIntensityChanged(object? sender, EventArgs e)
	{
		RefreshEffects();
	}

	/// <summary>
	/// Called when the attached ship enters or exits the local player's view.
	/// </summary>
	private void OnShipWithinViewOfLocalPlayerChanged(Ship ship, bool inView)
	{
		RefreshEffects();
	}

	/// <summary>
	/// Called when the player's camera zoom has changed.
	/// </summary>
	private void OnCameraZoomChanged(object? sender, EventArgs e)
	{
		RefreshEffects();
	}

	protected override void OnLocationChanged()
	{
		if (_effectNode != null && Rules.ParentToShip)
		{
			_effectNode.Location = ShipLocation;
			_effectNode.Rotation = ShipDirection;
		}
	}

	protected override void OnRotationChanged()
	{
		if (_effectNode != null && Rules.ParentToShip)
		{
			_effectNode.Location = ShipLocation;
			_effectNode.Rotation = ShipDirection;
		}
	}

	/// <summary>
	/// Refreshes whether or not the effects are currently active.
	/// </summary>
	private void RefreshEffects(bool allowEndEffects = true)
	{
		if (_ShouldBeActive() == (_effectNode != null))
		{
			return;
		}
		Sim.EnqueueNonDeterministic(() =>
		{
			bool flag = _ShouldBeActive();
			if (flag != (_effectNode != null))
			{
				if (flag)
				{
					StartEffects();
				}
				else
				{
					StopEffects(allowEndEffects);
				}
			}
		});
		bool _ShouldBeActive()
		{
			if (!IsOperational)
			{
				return false;
			}
			float? maxMediaEffectsZoom = Rules.MaxMediaEffectsZoom;
			if (maxMediaEffectsZoom.HasValue)
			{
				float maxZoom = maxMediaEffectsZoom.GetValueOrDefault();
				if (Sim == null || Sim.Camera.WorldUniformScale > maxZoom)
				{
					return false;
				}
			}
			if (Rules.MediaEffectsRequireShipInView)
			{
				Ship? ship = Ship;
				if (ship == null || !ship.IsInView)
				{
					return false;
				}
			}
			maxMediaEffectsZoom = Rules.MinMediaEffectsIntensity;
			if (maxMediaEffectsZoom.HasValue)
			{
				float minIntensity = maxMediaEffectsZoom.GetValueOrDefault();
				float targetIntensity = Rules.MediaEffectsIntensityFactor.GetValue(Part, 1f) * (_factorIntensityWith?.Value ?? 1f);
				float intensity = ((_effectNode != null) ? Mathx.Max(targetIntensity, _curTweenedIntensity) : targetIntensity);
				if (intensity < minIntensity)
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Starts playing the continuous effects if they are not already playing.
	/// </summary>
	private void StartEffects()
	{
		_effectNode = (Rules.ParentToShip ? MultiMediaEffectNode.Alloc(Rules.MediaEffects, Ship, ShipLocation, ShipDirection) : MultiMediaEffectNode.Alloc(Rules.MediaEffects, Sim, WorldLocation, WorldDirection, Ship.WorldUniformScale));
		MultiMediaEffectNode? effectNode = _effectNode;
		bool setLoc = !Rules.ParentToShip;
		bool setRot = !Rules.ParentToShip;
		Func<IEffectAnchor, float> intensityFactor = GetIntensityFactor;
		Func<IEffectAnchor, Color> color = _GetColor;
		effectNode.SetAnchor(this, default, default, intensityFactor, color, setLoc, setRot);
		_effectNode.Parameters.AddBuffs(Part.Buffs);
		_effectNode.Parameters.HitPart = Part;
		_effectNode.Parameters.HitShip = Ship;
		_effectNode.Parameters.SourceShip = Ship;
		_effectNode.PlayContinuous();
		if (Rules.StartMediaEffects != null)
		{
			MultiMediaEffectNode startEffectNode = (Rules.ParentToShip ? MultiMediaEffectNode.Alloc(Rules.StartMediaEffects, Ship, ShipLocation, ShipDirection) : MultiMediaEffectNode.Alloc(Rules.StartMediaEffects, Sim, WorldLocation, WorldDirection, Ship.WorldUniformScale));
			setRot = !Rules.ParentToShip;
			setLoc = !Rules.ParentToShip;
			color = _GetColor;
			startEffectNode.SetAnchor(this, default, default, null, color, setRot, setLoc);
			startEffectNode.Parameters.AddBuffs(Part.Buffs);
			startEffectNode.Parameters.HitPart = Part;
			startEffectNode.Parameters.HitShip = Ship;
			startEffectNode.Parameters.SourceShip = Ship;
			startEffectNode.PlayOneShot();
		}
		static Color _GetColor(IEffectAnchor c)
		{
			PartContinuousEffects pce = (PartContinuousEffects)c;
			return pce._getColorFrom?.Color ?? Color.White;
		}
	}

	/// <summary>
	/// Stops playing the continuous effects if they are playing.
	/// </summary>
	private void StopEffects(bool allowEndEffects)
	{
		_effectNode.EndContinuous();
		_effectNode = null;
		if (allowEndEffects && Rules.EndMediaEffects != null && Ship != null && Sim != null && Part != null)
		{
			MultiMediaEffectNode endEffectNode = (Rules.ParentToShip ? MultiMediaEffectNode.Alloc(Rules.EndMediaEffects, Ship, ShipLocation, ShipDirection) : MultiMediaEffectNode.Alloc(Rules.EndMediaEffects, Sim, WorldLocation, WorldDirection, Ship.WorldUniformScale));
			bool setLoc = !Rules.ParentToShip;
			bool setRot = !Rules.ParentToShip;
			Func<IEffectAnchor, Color> color = _GetColor;
			endEffectNode.SetAnchor(this, default, default, null, color, setLoc, setRot);
			endEffectNode.Parameters.AddBuffs(Part.Buffs);
			endEffectNode.Parameters.HitPart = Part;
			endEffectNode.Parameters.HitShip = Ship;
			endEffectNode.Parameters.SourceShip = Ship;
			endEffectNode.PlayOneShot();
		}
		_curTweenedIntensity = 0f;
		_prevTargetIntensity = 0f;
		_intensityTweenSpeed = 0f;
		static Color _GetColor(IEffectAnchor c)
		{
			PartContinuousEffects pce = (PartContinuousEffects)c;
			return pce._getColorFrom?.Color ?? Color.White;
		}
	}

	private void OnBuffsChanged(BuffType arg1, float arg2)
	{
		_effectNode?.Parameters.SetBuffs(Part.Buffs);
	}

	/// <summary>
	/// Returns the intensity factor of the effect.
	/// </summary>
	private static float GetIntensityFactor(IEffectAnchor c)
	{
		PartContinuousEffects pce = (PartContinuousEffects)c;
		Ship? ship = pce.Ship;
		if (ship != null && !ship.IsWithinSightOfLocalPlayer)
		{
			return 0f;
		}
		float targetIntensity = pce.Rules.MediaEffectsIntensityFactor.GetValue(pce.Part, 1f) * (pce._factorIntensityWith?.Value ?? 1f);
		float? intensityTweenDuration = pce.Rules.IntensityTweenDuration;
		if (intensityTweenDuration.HasValue)
		{
			float tweenDuration = intensityTweenDuration.GetValueOrDefault();
			if (pce._effectNode != null)
			{
				SimRoot sim = pce.Sim;
				if (sim != null)
				{
					if (!targetIntensity.Equals(pce._prevTargetIntensity))
					{
						pce._prevTargetIntensity = targetIntensity;
						pce._intensityTweenSpeed = Mathx.Abs(targetIntensity - pce._curTweenedIntensity) / tweenDuration;
					}
					pce._curTweenedIntensity = Mathx.MoveToward(pce._curTweenedIntensity, targetIntensity, (float)sim.Clock.DeltaTime * pce._intensityTweenSpeed);
					if (Mathx.Max(targetIntensity, pce._curTweenedIntensity) < pce.Rules.MinMediaEffectsIntensity)
					{
						pce.RefreshEffects();
					}
					return pce._curTweenedIntensity;
				}
			}
		}
		return targetIntensity;
	}
}
