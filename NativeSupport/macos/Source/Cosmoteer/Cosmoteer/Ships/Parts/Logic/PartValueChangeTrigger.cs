using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that triggers on a source value changing and exposes the value delta as its own value.
/// </summary>
internal class PartValueChangeTrigger : OperationalPartComponent, IPartComponentValue, IComponentValueProvider, IPartComponentTrigger, IComponentTriggerProvider
{
	private IComponentValueProvider? _valueProvider;

	private float _lastValue;

	public new PartValueChangeTriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueChangeTriggerRules>(base.Rules);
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

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartValueChangeTrigger(PartValueChangeTriggerRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart2(Part part)
	{
		_valueProvider = Rules.ValueSource.Get(part);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_valueProvider = null;
	}

	protected override void OnOperational()
	{
		_lastValue = _valueProvider.Value;
		_valueProvider.ValueChanged += OnSourceValueChanged;
	}

	protected override void OnNonOperational()
	{
		_valueProvider.ValueChanged -= OnSourceValueChanged;
	}

	private void OnSourceValueChanged(object? sender, EventArgs e)
	{
		float lastValue = _lastValue;
		_lastValue = _valueProvider.Value;
		float delta = _valueProvider.Value - lastValue;
		float num = delta;
		if (!(num > 0f))
		{
			if (!(num < 0f) || !Rules.TriggerOnDecrease)
			{
				return;
			}
		}
		else if (!Rules.TriggerOnIncrease)
		{
			return;
		}
		Value = delta;
		Triggered?.Invoke(this, new TriggerEventArgs(delta));
	}
}
