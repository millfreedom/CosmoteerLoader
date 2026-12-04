using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that tweens from one value to the next based off on off state
/// </summary>
internal class PartValueTween : OperationalPartComponent, IPartComponentValue, IComponentValueProvider
{
	private IPartComponentToggle? _isOnToggle;

	private bool _isRegisteredForCallback;

	private float p_value;

	/// <summary>
	/// Gets the rules for this PartValueTween.
	/// </summary>
	public new PartValueTweenRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueTweenRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	[Serialize(Optional = true)]
	public float Value
	{
		get
		{
			return p_value;
		}
		private set
		{
			if (!value.Equals(p_value))
			{
				p_value = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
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
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new PartValueTween component.
	/// </summary>
	public PartValueTween(PartValueTweenRules rules)
		: base(rules)
	{
	}

	private void TimeHasElapsed(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (_isOnToggle != null)
		{
			Range<float> bounds = ((Rules.OnValue > Rules.OffValue) ? new Range<float>(Rules.OffValue, Rules.OnValue) : new Range<float>(Rules.OnValue, Rules.OffValue));
			float delta = (_isOnToggle.IsToggleOn ? ((float)fixedUpdater.Interval * Rules.OnTimeScaleMultiplier) : ((float)fixedUpdater.Interval * Rules.OffTimeScaleMultiplier));
			Value = Mathx.Clamp(p_value + delta, bounds);
			AdjustTweenCallback();
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		AdjustTweenCallback();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		StopTween();
	}

	private void OnValueChanged(object? sender, EventArgs eventArgs)
	{
		AdjustTweenCallback();
	}

	private void AdjustTweenCallback()
	{
		if (IsOperational)
		{
			if ((!_isOnToggle.IsToggleOn && Value != Rules.OffValue) || (_isOnToggle.IsToggleOn && Value != Rules.OnValue))
			{
				StartTween();
			}
			else
			{
				StopTween();
			}
		}
	}

	private void StopTween()
	{
		if (_isRegisteredForCallback)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-26, TimeHasElapsed);
			_isRegisteredForCallback = false;
		}
	}

	private void StartTween()
	{
		if (!_isRegisteredForCallback && Ship != null)
		{
			Ship.Parts.RegisterFixedUpdateCallback(-26, TimeHasElapsed);
			_isRegisteredForCallback = true;
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.IsOnToggle.HasValue)
		{
			_isOnToggle = part.GetComponent<IPartComponentToggle>(Rules.IsOnToggle.Value);
			_isOnToggle.ToggleChanged += OnValueChanged;
			if (SerialState.CurrentOperation == null)
			{
				Value = Rules.StartingValue ?? (_isOnToggle.IsToggleOn ? Rules.OnValue : Rules.OffValue);
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_isOnToggle != null)
		{
			_isOnToggle.ToggleChanged -= OnValueChanged;
			_isOnToggle = null;
		}
	}
}
