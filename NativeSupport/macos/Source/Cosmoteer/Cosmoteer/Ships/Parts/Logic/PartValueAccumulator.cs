using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that accumulates and dissipates a value based on its state.
/// </summary>
internal class PartValueAccumulator : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	private class AccumulationTrigger : IDisposable
	{
		private readonly PartValueAccumulator _accumulator;

		private readonly IComponentTriggerProvider _provider;

		private readonly int _index;

		public AccumulationTrigger(PartValueAccumulator accumulator, IComponentTriggerProvider provider, int index)
		{
			_accumulator = accumulator;
			_provider = provider;
			_index = index;
			_provider.Triggered += OnTriggered;
		}

		public void Dispose()
		{
			_provider.Triggered -= OnTriggered;
		}

		private void OnTriggered(object? sender, TriggerEventArgs e)
		{
			_accumulator.OnAccumulationTriggered(_index, e.Value);
		}
	}

	private IPartComponentToggle? _accumulatingToggle;

	private bool _isRegisteredForFixedUpdate;

	private readonly AccumulationTrigger?[]? _accumulationTriggers;

	public new PartValueAccumulatorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueAccumulatorRules>(base.Rules);
		}
	}

	/// <summary>
	/// The current accumulated value.
	/// </summary>
	[Serialize(Optional = true)]
	public float Value
	{
		get;
		private set
		{
			value = ClampValue(value);
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	public PartValueAccumulator(PartValueAccumulatorRules rules)
		: base(rules)
	{
		Value = Rules.BaseValue;
		PartValueAccumulatorRules.AccumulationTriggerRules[] accumulationTriggers = Rules.AccumulationTriggers;
		if (accumulationTriggers != null && accumulationTriggers.Length > 0)
		{
			_accumulationTriggers = new AccumulationTrigger[Rules.AccumulationTriggers.Length];
		}
	}

	/// <summary>
	/// Updates the value on fixed update.
	/// </summary>
	private void UpdateValue(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (IsOperational && _accumulatingToggle.IsToggleOn)
		{
			float delta = Rules.AccumulationRate.GetValue(Part, 1f) * (float)fixedUpdater.Interval;
			Value += delta;
		}
		else
		{
			float delta2 = Rules.DissipationRate.GetValue(Part, 1f) * (float)fixedUpdater.Interval;
			Value = Mathx.MoveToward(Value, Rules.BaseValue, delta2);
		}
	}

	/// <summary>
	/// Updates the value according to the <see cref="T:Cosmoteer.Ships.Parts.Logic.PartValueAccumulatorRules.AccumulationTriggerRules" /> at '<paramref name="index" />'.
	/// </summary>
	private void OnAccumulationTriggered(int index, float triggerValue)
	{
		PartValueAccumulatorRules.AccumulationTriggerRules triggerRules = Rules.AccumulationTriggers[index];
		if ((!IsOperational || triggerRules.AllowWhenOperational) && (IsOperational || triggerRules.AllowWhenNonOperational) && (_accumulatingToggle == null || ((!_accumulatingToggle.IsToggleOn || triggerRules.AllowWhenOn) && (_accumulatingToggle.IsToggleOn || triggerRules.AllowWhenOff))))
		{
			OperateTrigger(triggerRules, triggerValue);
		}
	}

	private void OperateTrigger(PartValueAccumulatorRules.AccumulationTriggerRules triggerRules, float sourceTriggerValue)
	{
		float triggerValue = triggerRules.Value.GetValue(Part, sourceTriggerValue);
		switch (triggerRules.Operation)
		{
		case PartValueAccumulatorRules.TriggerOperation.Accumulate:
			if (triggerValue != 0f)
			{
				Value += triggerValue;
			}
			break;
		case PartValueAccumulatorRules.TriggerOperation.Dissipate:
			if (triggerValue != 0f)
			{
				Value = Mathx.MoveToward(Value, Rules.BaseValue, triggerValue);
			}
			break;
		case PartValueAccumulatorRules.TriggerOperation.Set:
			Value = triggerValue;
			break;
		case PartValueAccumulatorRules.TriggerOperation.MultiplyFromBase:
			Value = (Value - Rules.BaseValue) * triggerValue + Rules.BaseValue;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private float ClampValue(float value)
	{
		ModifiableFloat minValue = Rules.MinValue;
		if (minValue != null)
		{
			value = Mathx.Max(minValue.GetValue(Part, 1f), value);
		}
		ModifiableFloat maxValue = Rules.MaxValue;
		if (maxValue != null)
		{
			value = Mathx.Min(maxValue.GetValue(Part, 1f), value);
		}
		return value;
	}

	protected override void OnOperational()
	{
		_TryRegisterFixedUpdate();
		void _TryRegisterFixedUpdate()
		{
			if (!_isRegisteredForFixedUpdate && _accumulatingToggle != null && (!Rules.AccumulationRate.IsDefault || !Rules.DissipationRate.IsDefault))
			{
				Ship.Parts.RegisterFixedUpdateCallback(-26, UpdateValue);
				_isRegisteredForFixedUpdate = true;
			}
		}
	}

	protected sealed override void OnNonOperational()
	{
		_TryDeregisterFixedUpdate();
		if (Rules.NonOperationalBehaviour == PartValueAccumulatorRules.AccumulatorBehaviour.Reset && SerialState.CurrentOperation == null)
		{
			Value = Rules.BaseValue;
		}
		void _TryDeregisterFixedUpdate()
		{
			if (_isRegisteredForFixedUpdate && (Rules.NonOperationalBehaviour != PartValueAccumulatorRules.AccumulatorBehaviour.Dissipate || Rules.DissipationRate.IsDefault))
			{
				Ship.Parts.UnregisterFixedUpdateCallback(-26, UpdateValue);
				_isRegisteredForFixedUpdate = false;
			}
		}
	}

	protected sealed override void OnAddedToPart2(Part part)
	{
		_accumulatingToggle = (Rules.AccumulatingToggle.HasValue ? part.GetComponent<IPartComponentToggle>(Rules.AccumulatingToggle.Value) : null);
		if (SerialState.CurrentOperation == null)
		{
			Value = Rules.BaseValue;
		}
		_RegisterTriggers();
		void _RegisterTriggers()
		{
			if (_accumulationTriggers != null)
			{
				for (int i = 0; i < _accumulationTriggers.Length; i++)
				{
					PartValueAccumulatorRules.AccumulationTriggerRules rules = Rules.AccumulationTriggers[i];
					_accumulationTriggers[i] = new AccumulationTrigger(this, rules.Trigger.Get(part), i);
				}
			}
		}
	}

	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_accumulatingToggle = null;
		_DeregisterTriggers();
		void _DeregisterTriggers()
		{
			if (_accumulationTriggers != null)
			{
				for (int i = 0; i < _accumulationTriggers.Length; i++)
				{
					_accumulationTriggers[i]?.Dispose();
					_accumulationTriggers[i] = null;
				}
			}
		}
	}
}
