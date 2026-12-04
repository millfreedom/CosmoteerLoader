using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that triggers a number of times with delays in between when triggered by another component.
/// </summary>
internal class PartBurstTrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private struct BurstData(Time delay, int count)
	{
		public Time DelayRemaining = delay;

		public int CountRemaining = count;
	}

	private IComponentTriggerProvider? _trigger;

	private readonly SceneComponent.FixedUpdateCallback _onFixedUpdate;

	[Serialize(Optional = true, ReadContentOnly = true)]
	private List<BurstData> _bursts = new List<BurstData>();

	public new PartBurstTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartBurstTriggerRules>(base.Rules);
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartBurstTrigger(PartBurstTriggerRules rules)
		: base(rules)
	{
		_onFixedUpdate = UpdateDelay;
	}

	protected override void OnAddedToPart2(Part part)
	{
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
	}

	protected override void OnOperational()
	{
		if (_bursts.Count > 0)
		{
			RegisterCallback();
		}
	}

	protected override void OnNonOperational()
	{
		if (_bursts.Count > 0)
		{
			UnregisterCallback();
		}
		_bursts.Clear();
	}

	private void OnTriggered(object? sender, TriggerEventArgs e)
	{
		if (!IsOperational)
		{
			return;
		}
		int count = Rules.BurstCount.GetValue(Part, e.Value);
		Time delay = Rules.BurstDelay.GetValue(Part, e.Value);
		if (count <= 0)
		{
			return;
		}
		if (delay <= 0f)
		{
			for (int i = 0; i < count; i++)
			{
				Triggered?.Invoke(this, TriggerEventArgs.Default);
			}
			return;
		}
		Triggered?.Invoke(this, TriggerEventArgs.Default);
		if (--count > 0)
		{
			_bursts.Add(new BurstData(delay, count));
			if (_bursts.Count == 1)
			{
				RegisterCallback();
			}
		}
	}

	private void UpdateDelay(FixedUpdater fixedUpdater, SceneRoot root)
	{
		for (int i = _bursts.Count - 1; i >= 0; i--)
		{
			BurstData burst = _bursts[i];
			burst.DelayRemaining -= fixedUpdater.Interval;
			if (burst.DelayRemaining <= 0f && DoDelayedBurst(ref burst))
			{
				_bursts.RemoveAt(i);
			}
			else
			{
				_bursts[i] = burst;
			}
		}
		if (_bursts.Count == 0)
		{
			UnregisterCallback();
		}
	}

	/// <returns>Whether the burst is finished and should be discarded.</returns>
	private bool DoDelayedBurst(ref BurstData burst)
	{
		burst.CountRemaining--;
		Triggered?.Invoke(this, TriggerEventArgs.Default);
		if (burst.CountRemaining <= 0)
		{
			return true;
		}
		burst.DelayRemaining = Rules.BurstDelay.GetValue(Part, 1f);
		if (burst.DelayRemaining > 0f)
		{
			return false;
		}
		for (int i = 0; i < burst.CountRemaining; i++)
		{
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
		return true;
	}

	private void RegisterCallback()
	{
		Ship.Parts.RegisterFixedUpdateCallback(-26, _onFixedUpdate);
	}

	private void UnregisterCallback()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(-26, _onFixedUpdate);
	}
}
