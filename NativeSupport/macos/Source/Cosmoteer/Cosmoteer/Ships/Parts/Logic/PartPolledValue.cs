using System;
using System.Runtime.CompilerServices;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that polls another value component each tick while operational and notifies listeners when the value changes.
/// </summary>
/// <remarks>Allows non-lazy components to utilize lazy value component such as timers.</remarks>
internal class PartPolledValue : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	private IComponentValueProvider? _valueProvider;

	public new PartPolledValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartPolledValueRules>(base.Rules);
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

	public PartPolledValue(PartPolledValueRules rules)
		: base(rules)
	{
		float? defaultValue = Rules.DefaultValue;
		if (defaultValue.HasValue)
		{
			float defaultValue2 = defaultValue.GetValueOrDefault();
			Value = defaultValue2;
		}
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
		Ship.Parts.RegisterFixedUpdateCallback(-23, FixedUpdate);
	}

	protected override void OnNonOperational()
	{
		Ship.Parts.UnregisterFixedUpdateCallback(-23, FixedUpdate);
		float? defaultValue = Rules.DefaultValue;
		if (defaultValue.HasValue)
		{
			float defaultValue2 = defaultValue.GetValueOrDefault();
			Value = defaultValue2;
		}
	}

	private void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Value = _valueProvider.Value;
	}
}
