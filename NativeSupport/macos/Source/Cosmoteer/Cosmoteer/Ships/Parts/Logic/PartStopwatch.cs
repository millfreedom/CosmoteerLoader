using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that counts up at a rate based off a time scale multiplier.
/// </summary>
internal class PartStopwatch : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	private IComponentTriggerProvider? _resetTrigger;

	/// <summary>
	/// Gets the rules for this PartStopwatch.
	/// </summary>
	public new PartStopwatchRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartStopwatchRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value => ElapsedTime;

	/// <summary>
	/// Gets the amount of time elapsed.
	/// </summary>
	[Serialize(Optional = true)]
	public Time ElapsedTime
	{
		get;
		private set
		{
			if (field != value)
			{
				field = value;
				ElapsedTimeChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			ElapsedTimeChanged += value;
		}
		remove
		{
			ElapsedTimeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the elapsed time has changed
	/// </summary>
	public event EventHandler<EventArgs>? ElapsedTimeChanged;

	/// <summary>
	/// Creates a new PartStaticValue component.
	/// </summary>
	public PartStopwatch(PartStopwatchRules rules)
		: base(rules)
	{
		ElapsedTime = Rules.StartValue;
	}

	protected override void OnAddedToPart2(Part part)
	{
		ComponentTriggerReferenceRules resetTrigger = Rules.ResetTrigger;
		if (resetTrigger != null)
		{
			_resetTrigger = Rules.ResetTrigger.Get(part);
			if (_resetTrigger != null)
			{
				_resetTrigger.Triggered += ResetTriggered;
			}
		}
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		IComponentTriggerProvider resetTrigger = _resetTrigger;
		if (resetTrigger != null)
		{
			resetTrigger.Triggered -= ResetTriggered;
			_resetTrigger = null;
		}
	}

	private void TimeHasElapsed(FixedUpdater fixedUpdater, SceneRoot root)
	{
		ElapsedTime += (Time)((float)fixedUpdater.Interval * Rules.TimeScaleMultiplier);
		ElapsedTime = Mathx.Min(ElapsedTime, Rules.Max);
	}

	private void ResetTriggered(object? sender, EventArgs eventArgs)
	{
		Reset();
	}

	private void Reset()
	{
		ElapsedTime = Rules.StartValue;
	}

	protected sealed override void OnOperational()
	{
		Ship.Parts.RegisterFixedUpdateCallback(-26, TimeHasElapsed);
		if (Rules.ResetOnOperational && SerialState.CurrentOperation == null)
		{
			Reset();
		}
	}

	protected sealed override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(-26, TimeHasElapsed);
		if (Rules.ResetOnNotOperational && SerialState.CurrentOperation == null)
		{
			Reset();
		}
	}
}
