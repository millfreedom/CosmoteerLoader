using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Allows a value to be adjusted using the mouse scroll wheel when the mouse cursor is over the attached Widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetScrollWheelController : WidgetComponent
{
	private bool _ignoreValueUpdates;

	private IModifiableValueProvider<float> p_valueProvider;

	/// <summary>
	/// Gets or sets the IModifiableValueProvider whose value will be adjusted when using the scroll wheel.
	/// </summary>
	public IModifiableValueProvider<float> ValueProvider
	{
		get
		{
			return p_valueProvider;
		}
		[MemberNotNull("p_valueProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (p_valueProvider != value)
			{
				if (p_valueProvider != null)
				{
					WeakEventHandler.Unsubscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "ValueChanged", OnValueChanged);
				}
				p_valueProvider = value;
				WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(p_valueProvider, "ValueChanged", OnValueChanged);
				OnValueChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount by which the value will be incremented or decremented when using the scroll wheel.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float IncrementAmount { get; set; } = 1f;

	/// <summary>
	/// If true, scrolling will happen smoothly over multiple frames instead of instantly on every click of the scroll wheel.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableSmoothScrolling
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				if (!field)
				{
					StopSmoothScrolling();
				}
			}
		}
	}

	/// <summary>
	/// Gets the smooth scrolling velocity (in units per second) as a fraction of the delta between the current value and target value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float SmoothVelocityFraction { get; set; } = 1f;

	/// <summary>
	/// Gets the minimum smooth scrolling velocity (in units per second) regardless of the delta between the current value and target value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float MinSmoothVelocity { get; set; }

	/// <summary>
	/// Gets whether a smooth-scroll operation is currently in progress.
	/// </summary>
	public bool IsSmoothScrolling { get; private set; }

	/// <summary>
	/// Gets the target value towards which the current value is moving.
	/// </summary>
	public float SmoothScrollTarget { get; private set; }

	/// <summary>
	/// Whether the component's input handling should be skipped.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool DisableInputHandling { get; set; }

	/// <summary>
	/// Creates a new WidgetScrollWheelController.
	/// </summary>
	/// <param name="valueProvider">The IModifiableValueProvider whose value will be adjusted when using the scroll wheel.</param>
	public WidgetScrollWheelController(IModifiableValueProvider<float> valueProvider)
	{
		if (valueProvider == null)
		{
			throw new ArgumentNullException("valueProvider");
		}
		ValueProvider = valueProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetScrollWheelController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetScrollWheelController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		IncrementAmount = other.IncrementAmount;
		EnableSmoothScrolling = other.EnableSmoothScrolling;
		SmoothVelocityFraction = other.SmoothVelocityFraction;
		MinSmoothVelocity = other.MinSmoothVelocity;
		DisableInputHandling = other.DisableInputHandling;
	}

	public void DoMouseWheelScroll()
	{
		float scrollAmount = (float)Mathx.Sign(App.Mouse.WheelVelocity) * IncrementAmount;
		if (scrollAmount.Equals(0f) || !Widget.IsInputActive)
		{
			return;
		}
		if (ValueProvider is IRangedValueProvider<float> ranged)
		{
			if (EnableSmoothScrolling)
			{
				SetSmoothScrollTarget(Mathx.Clamp(SmoothScrollTarget + scrollAmount, ranged.MinValue, ranged.MaxValue));
			}
			else
			{
				ValueProvider.Value = Mathx.Clamp(ValueProvider.Value + scrollAmount, ranged.MinValue, ranged.MaxValue);
			}
		}
		else if (EnableSmoothScrolling)
		{
			SetSmoothScrollTarget(SmoothScrollTarget + scrollAmount);
		}
		else
		{
			ValueProvider.Value += scrollAmount;
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		StopSmoothScrolling();
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		return OnMouseStayed(ref childReacted);
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseStayed(ref bool childReacted)
	{
		if (DisableInputHandling)
		{
			return false;
		}
		DoMouseWheelScroll();
		return true;
	}

	/// <summary>
	/// Sets the current target value, intiating a smooth scroll if appropriate.
	/// </summary>
	private void SetSmoothScrollTarget(float value)
	{
		SmoothScrollTarget = value;
		StartSmoothScrolling();
	}

	/// <summary>
	/// Starts smooth scrolling if it is not already started.
	/// </summary>
	private void StartSmoothScrolling()
	{
		if (!IsSmoothScrolling)
		{
			Widget.BeforeFrameInput += OnSmoothScroll;
			IsSmoothScrolling = true;
			OnSmoothScroll(null, null);
		}
	}

	/// <summary>
	/// Stops smooth scrolling if it is not already stopped.
	/// </summary>
	private void StopSmoothScrolling()
	{
		if (IsSmoothScrolling)
		{
			Widget.BeforeFrameInput -= OnSmoothScroll;
			IsSmoothScrolling = false;
		}
	}

	/// <summary>
	/// Called ever frame to smoothly update the value over time.
	/// </summary>
	private void OnSmoothScroll(object? sender, EventArgs? e)
	{
		float valueDelta = SmoothScrollTarget - ValueProvider.Value;
		float velocity = Mathx.Max(Mathx.Abs(valueDelta) * SmoothVelocityFraction, MinSmoothVelocity);
		_ignoreValueUpdates = true;
		ValueProvider.Value = Mathx.MoveToward(ValueProvider.Value, SmoothScrollTarget, velocity * (float)App.Clock.DeltaTime);
		_ignoreValueUpdates = false;
		if (ValueProvider.Value.Equals(SmoothScrollTarget))
		{
			StopSmoothScrolling();
		}
	}

	/// <summary>
	/// Called when the provided value has changed.
	/// </summary>
	private void OnValueChanged(object? sender, ValueChangedEventArgs<float>? e)
	{
		if (!_ignoreValueUpdates)
		{
			StopSmoothScrolling();
			SmoothScrollTarget = ValueProvider.Value;
		}
	}
}
