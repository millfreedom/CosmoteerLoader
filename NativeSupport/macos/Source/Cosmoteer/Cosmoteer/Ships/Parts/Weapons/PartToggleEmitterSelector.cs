using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A part component that exposes one of two emitters depending on the state of a toggle.
/// </summary>
internal class PartToggleEmitterSelector : ChainablePartComponent, IEmitter, IPartComponentTrigger, IComponentTriggerProvider
{
	private IPartComponentToggle? _toggle;

	private IEmitter? _toggleOffEmitter;

	private IEmitter? _toggleOnEmitter;

	private bool? _lastToggleState;

	public new PartToggleEmitterSelectorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartToggleEmitterSelectorRules>(base.Rules);
		}
	}

	public IEmitter? Emitter
	{
		get
		{
			IPartComponentToggle? toggle = _toggle;
			if (toggle == null || !toggle.IsToggleOn)
			{
				return _toggleOffEmitter;
			}
			return _toggleOnEmitter;
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartToggleEmitterSelector(PartToggleEmitterSelectorRules rules)
		: base(rules)
	{
	}

	public bool HasResources(bool useAnticipated, IDictionary<IResourceStorage, int>? usedResources = null)
	{
		return Emitter.HasResources(useAnticipated, usedResources);
	}

	public float GetStandardRange()
	{
		return Emitter.GetStandardRange();
	}

	public float GetStandardIdealRange(float targetRadius)
	{
		return Emitter.GetStandardIdealRange(targetRadius);
	}

	public float GetCurrentRange()
	{
		return Emitter.GetCurrentRange();
	}

	/// <summary>
	/// Returns the currently active stretch range, or null if no stretch is active.
	/// </summary>
	public float? GetStretchRange()
	{
		return Emitter.GetStretchRange();
	}

	public float GetCurrentIdealRange(float targetRadius)
	{
		return Emitter.GetCurrentIdealRange(targetRadius);
	}

	public float? GetEmittedRadius()
	{
		return Emitter.GetEmittedRadius();
	}

	public bool AimLocationLeadsTarget()
	{
		return Emitter.AimLocationLeadsTarget();
	}

	public Vector2 GetLocalSpawnLoc()
	{
		return Emitter.GetLocalSpawnLoc();
	}

	public Direction GetLocalSpawnDir()
	{
		return Emitter.GetLocalSpawnDir();
	}

	public Vector2 GetWorldSpawnLoc()
	{
		return Emitter.GetWorldSpawnLoc();
	}

	public Direction GetWorldSpawnDir()
	{
		return Emitter.GetWorldSpawnDir();
	}

	public Time GetFireDelay()
	{
		return Emitter.GetFireDelay();
	}

	public bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc)
	{
		return Emitter.TryGetAimLocation(target, considerDelay, out aimLoc);
	}

	protected override void OnAddedToPart2(Part part)
	{
		_toggle = part.GetComponent<IPartComponentToggle>(Rules.Toggle);
		_toggleOffEmitter = part.GetComponent<IEmitter>(Rules.ToggleOffEmitter);
		_toggleOnEmitter = part.GetComponent<IEmitter>(Rules.ToggleOnEmitter);
		_toggle.ToggleChanged += OnToggleChanged;
		OnToggleChanged(null, EventArgs.Empty);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_toggle.ToggleChanged -= OnToggleChanged;
		_toggle = null;
		_toggleOffEmitter = null;
		_toggleOnEmitter = null;
	}

	private void OnToggleChanged(object? _, EventArgs e)
	{
		if (_lastToggleState != _toggle.IsToggleOn)
		{
			bool? lastToggleState = _lastToggleState;
			if (lastToggleState.HasValue)
			{
				((lastToggleState == true) ? _toggleOnEmitter : _toggleOffEmitter).Triggered -= OnEmitterTriggered;
			}
			(_toggle.IsToggleOn ? _toggleOnEmitter : _toggleOffEmitter).Triggered += OnEmitterTriggered;
			_lastToggleState = _toggle.IsToggleOn;
		}
	}

	private void OnEmitterTriggered(object? s, TriggerEventArgs e)
	{
		Triggered?.Invoke(s, e);
	}
}
