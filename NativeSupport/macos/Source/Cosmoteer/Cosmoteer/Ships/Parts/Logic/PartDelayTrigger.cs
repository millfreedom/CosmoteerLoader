using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component trigger that is triggered after another trigger plus some delay.
/// </summary>
internal class PartDelayTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private IComponentTriggerProvider? _trigger;

	private readonly SceneComponent.FixedUpdateCallback _onCountdown;

	[Serialize(Optional = true, ReadContentOnly = true)]
	private List<Time> _delays = new List<Time>();

	/// <summary>
	/// Gets the rules for this PartDelayTrigger.
	/// </summary>
	public new PartDelayTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartDelayTriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new PartDelayTrigger.
	/// </summary>
	public PartDelayTrigger(PartDelayTriggerRules rules)
		: base(rules)
	{
		_onCountdown = OnCountdown;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		if (_delays.Count > 0)
		{
			Ship.Parts.RegisterFixedUpdateCallback(-26, _onCountdown);
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		if (_delays.Count > 0)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-26, _onCountdown);
		}
	}

	/// <summary>
	/// Called when the source trigger has fired.
	/// </summary>
	private void OnTriggered(object? sender, EventArgs e)
	{
		if (Part == null)
		{
			return;
		}
		Time delay = Rules.Delay.GetValue(Part, 1f);
		if (delay > Time.Zero)
		{
			_delays.Add(delay);
			if (_delays.Count == 1)
			{
				Ship.Parts.RegisterFixedUpdateCallback(-26, _onCountdown);
			}
		}
		else if (IsOperational)
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
	}

	/// <summary>
	/// Called every fixed-update to countdown the delayed triggers.
	/// </summary>
	private void OnCountdown(FixedUpdater fixedUpdater, SceneRoot root)
	{
		int i = 0;
		while (i < _delays.Count)
		{
			Time delay = _delays[i];
			delay -= fixedUpdater.Interval;
			if (delay <= Time.Zero)
			{
				_delays.RemoveAt(i);
				if (IsOperational)
				{
					Triggered?.Invoke(this, TriggerEventArgs.Default);
				}
			}
			else
			{
				_delays[i] = delay;
				i++;
			}
		}
		if (_delays.Count == 0)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-26, _onCountdown);
		}
	}
}
