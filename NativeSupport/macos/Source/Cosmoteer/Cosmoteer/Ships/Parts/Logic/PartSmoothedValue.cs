using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that 'moves' its value towards a target value over time.
/// </summary>
internal class PartSmoothedValue : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	private class SmoothedValueManager : ShipComponent
	{
		private static readonly ConditionalWeakTable<Ship, SmoothedValueManager> s_instances = new ConditionalWeakTable<Ship, SmoothedValueManager>();

		private readonly List<PartSmoothedValue> _deterministicValues = new List<PartSmoothedValue>();

		private readonly List<PartSmoothedValue> _nonDeterministicValues = new List<PartSmoothedValue>();

		private SmoothedValueManager(Ship ship)
		{
			FixedUpdateBucket = -26;
			UpdateBucket = 7;
		}

		public void AddValue(PartSmoothedValue value)
		{
			if (value.Rules.Deterministic)
			{
				AddDeterministic(value);
			}
			else
			{
				AddNonDeterministic(value);
			}
		}

		public void RemoveValue(PartSmoothedValue value)
		{
			if (value.Rules.Deterministic)
			{
				RemoveDeterministic(value);
			}
			else
			{
				RemoveNonDeterministic(value);
			}
		}

		public static SmoothedValueManager GetOrCreate(Ship ship)
		{
			if (!s_instances.TryGetValue(ship, out SmoothedValueManager manager))
			{
				manager = new SmoothedValueManager(ship);
				ship.Sim.EnqueueDeterministic(ship.UniqueID, () =>
				{
					ship.Components.Add(manager);
				});
				s_instances.Add(ship, manager);
			}
			return manager;
		}

		protected sealed override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			foreach (PartSmoothedValue value in _deterministicValues)
			{
				value.UpdateValue(fixedUpdater.Interval);
			}
		}

		protected override void Update(SceneRoot root)
		{
			float deltaTime = (float.IsNaN(root.Clock.DeltaTime) ? ((Time)0f) : root.Clock.DeltaTime);
			foreach (PartSmoothedValue value in _nonDeterministicValues)
			{
				value.UpdateValue(deltaTime);
			}
		}

		private void AddDeterministic(PartSmoothedValue value)
		{
			_deterministicValues.Add(value);
			if (_deterministicValues.Count != 1)
			{
				return;
			}
			if (Sim == null)
			{
				FixedUpdatingEnabled = true;
				return;
			}
			Sim.EnqueueDeterministic(value.Ship.UniqueID, () =>
			{
				FixedUpdatingEnabled = true;
			});
		}

		private void AddNonDeterministic(PartSmoothedValue value)
		{
			_nonDeterministicValues.Add(value);
			if (_nonDeterministicValues.Count != 1)
			{
				return;
			}
			if (Sim == null)
			{
				UpdatingEnabled = true;
				return;
			}
			Sim.EnqueueNonDeterministic(() =>
			{
				UpdatingEnabled = true;
			});
		}

		private void RemoveDeterministic(PartSmoothedValue value)
		{
			bool removed = _deterministicValues.Remove(value);
			if (_deterministicValues.Count != 0)
			{
				return;
			}
			if (Sim == null)
			{
				FixedUpdatingEnabled = false;
				return;
			}
			Sim.EnqueueDeterministic(value.Ship.UniqueID, () =>
			{
				FixedUpdatingEnabled = false;
			});
		}

		private void RemoveNonDeterministic(PartSmoothedValue value)
		{
			bool removed = _nonDeterministicValues.Remove(value);
			if (_nonDeterministicValues.Count != 0)
			{
				return;
			}
			if (Sim == null)
			{
				UpdatingEnabled = false;
				return;
			}
			Sim.EnqueueNonDeterministic(() =>
			{
				UpdatingEnabled = false;
			});
		}
	}

	private IComponentValueProvider? _valueSource;

	public new PartSmoothedValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartSmoothedValueRules>(base.Rules);
		}
	}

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

	public event EventHandler<EventArgs>? ValueChanged;

	public PartSmoothedValue(PartSmoothedValueRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart2(Part part)
	{
		_valueSource = Rules.ValueSource.Get(part);
		Value = Rules.StartValue ?? _valueSource.Value;
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_valueSource = null;
	}

	protected override void OnOperational()
	{
		SmoothedValueManager.GetOrCreate(Ship).AddValue(this);
	}

	protected override void OnNonOperational()
	{
		SmoothedValueManager.GetOrCreate(Ship).RemoveValue(this);
	}

	private void UpdateValue(Time deltaTime)
	{
		if (!Value.Equals(_valueSource.Value))
		{
			if (float.IsNaN(Value))
			{
				Value = _valueSource.Value;
				return;
			}
			float delta = Rules.MaxDelta.GetValue(Part, 1f) * (float)deltaTime;
			Value = Mathx.MoveToward(Value, _valueSource.Value, delta);
		}
	}
}
