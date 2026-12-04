using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Controls when a Clicked event is invoked according to the widget's input state.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetClickController : WidgetComponent, ITrigger
{
	/// <summary>
	/// Implemented by GuiRoot to prevent multiple widgets from being clicked in a single frame.
	/// </summary>
	public interface ISimultaneousClickPreventer
	{
		/// <summary>
		/// Gets or sets whether a widget was already clicked this frame.
		/// Will be cleared at the end of every input operation.
		/// </summary>
		bool AlreadyClickedThisFrame { get; set; }
	}

	private readonly Repeater _repeater = new Repeater(Time.Zero, Time.Zero);

	private bool _isHolding;

	private Time _lastClickTime = Time.MinValue;

	private IInputStateProvider p_inputStateProvider;

	/// <summary>
	/// Gets or sets the IInputStateProvider object that is used to determine when Clicked and DoubleClicked events are fired.
	/// </summary>
	public IInputStateProvider InputStateProvider
	{
		get
		{
			return p_inputStateProvider;
		}
		[MemberNotNull("p_inputStateProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_inputStateProvider)
			{
				if (p_inputStateProvider != null && IsActive)
				{
					WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
				p_inputStateProvider = value;
				if (IsActive)
				{
					WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the user can click and hold on the widget to generate repeated Clicked events.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Holdable
	{
		get;
		set
		{
			field = value;
			if (!field)
			{
				StopHolding();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of time between the initial press of the widget and the first repeated Clicked event.
	/// Has no effect if Holdable is false.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time HoldInitialRepeatInterval
	{
		get
		{
			return _repeater.InitialInterval;
		}
		set
		{
			_repeater.InitialInterval = value;
		}
	}

	/// <summary>
	/// Gets or sets the amount of time between each Clicked event when the user is holding down the widget.
	/// Has no effect if Holdable is false.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time HoldRepeatInterval
	{
		get
		{
			return _repeater.RepeatInterval;
		}
		set
		{
			_repeater.RepeatInterval = value;
		}
	}

	/// <summary>
	/// Gets or sets the maximum amount of time between clicks that will result in a DoubleClicked event being fired.
	/// This property will be copied by the CopySettingsFrom() method
	/// </summary>
	[Serialize(Optional = true)]
	public Time DoubleClickMaxInterval { get; set; } = 0.5f;

	/// <summary>
	/// Gets or sets whether the player needs to press or release the input button to "click" the widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ClickMode ClickMode { get; set; }

	/// <summary>
	/// Gets or sets whether the player needs to press or release the hotkey to "click" the widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ClickMode HotkeyMode { get; set; }

	/// <summary>
	/// Gets whether the widget was clicked since the last GUI input operation.
	/// Will automatically be set to false before the next GUI input operation, but can also be manually set to false before that.
	/// </summary>
	public bool WasClicked { get; set; }

	/// <summary>
	/// Gets whether the widget was double-clicked since the last GUI input operation.
	/// Will automatically be set to false before the next GUI input operation, but can also be manually set to false before that.
	/// </summary>
	public bool WasDoubleClicked { get; set; }

	/// <summary>
	/// Invoked when the user has clicked the widget or its hotkey combination is pressed.
	/// </summary>
	public event EventHandler<EventArgs>? Clicked;

	/// <summary>
	/// Invoked when the user has double-clicked the widget by clicking twice within the DoubleClickMaxInterval period.
	/// The first click will invoke the Clicked event, and then the 2nd will invoke both Clicked and DoubleClicked events.
	/// </summary>
	public event EventHandler<EventArgs>? DoubleClicked;

	/// <summary>
	/// Invoked when the user has clicked the widget or its hotkey combination is pressed.
	/// </summary>
	event EventHandler<EventArgs>? ITrigger.Triggered
	{
		add
		{
			Clicked += value;
		}
		remove
		{
			Clicked -= value;
		}
	}

	/// <summary>
	/// Creates a new WidgetClickController.
	/// </summary>
	/// <param name="inputStateProvider">The IInputStateProvider object that is used to determine when the different sound effects are played.</param>
	public WidgetClickController(IInputStateProvider inputStateProvider)
	{
		if (inputStateProvider == null)
		{
			throw new ArgumentNullException("inputStateProvider");
		}
		InputStateProvider = inputStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetClickController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetClickController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		Holdable = other.Holdable;
		HoldInitialRepeatInterval = other.HoldInitialRepeatInterval;
		HoldRepeatInterval = other.HoldRepeatInterval;
		DoubleClickMaxInterval = other.DoubleClickMaxInterval;
		ClickMode = other.ClickMode;
		HotkeyMode = other.HotkeyMode;
	}

	/// <summary>
	/// Manually invokes the Clicked event.
	/// </summary>
	public void InvokeClicked()
	{
		Clicked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Manually invokes the DoubleClicked event.
	/// </summary>
	public void InvokeDoubleClicked()
	{
		DoubleClicked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		StopHolding();
		WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
	}

	/// <summary>
	/// Called when the input state of the widget has changed.
	/// </summary>
	private void OnInputStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		if (Holdable)
		{
			if (e.NewValue == InputState.Pressed || e.NewValue == InputState.HotkeyPressed)
			{
				StartHolding();
			}
			else if (e.OldValue == InputState.Pressed || e.OldValue == InputState.HotkeyPressed)
			{
				StopHolding();
			}
		}
		switch (ClickMode)
		{
		case ClickMode.OnRelease:
			if (e.OldValue == InputState.Pressed && e.NewValue == InputState.Highlighted)
			{
				OnClicked(detectDoubleClick: true);
				return;
			}
			break;
		case ClickMode.OnPress:
			if (e.OldValue != InputState.Pressed && e.OldValue != InputState.HotkeyPressed && e.NewValue == InputState.Pressed)
			{
				OnClicked(detectDoubleClick: true);
				return;
			}
			break;
		default:
			throw new Exception();
		}
		switch (HotkeyMode)
		{
		case ClickMode.OnRelease:
			if (e.OldValue == InputState.HotkeyPressed && (e.NewValue == InputState.Normal || e.NewValue == InputState.Highlighted))
			{
				OnClicked(detectDoubleClick: true);
			}
			break;
		case ClickMode.OnPress:
			if (e.OldValue != InputState.Pressed && e.OldValue != InputState.HotkeyPressed && e.NewValue == InputState.HotkeyPressed)
			{
				OnClicked(detectDoubleClick: true);
			}
			break;
		default:
			throw new Exception();
		}
	}

	/// <summary>
	/// Should be called to handle a single click event.
	/// </summary>
	private void OnClicked(bool detectDoubleClick)
	{
		ISimultaneousClickPreventer root = (ISimultaneousClickPreventer)Root;
		if (root.AlreadyClickedThisFrame)
		{
			return;
		}
		root.AlreadyClickedThisFrame = true;
		WasClicked = true;
		Clicked?.Invoke(this, EventArgs.Empty);
		if (detectDoubleClick)
		{
			if (App.Clock.Time <= _lastClickTime + DoubleClickMaxInterval)
			{
				WasDoubleClicked = true;
				DoubleClicked?.Invoke(this, EventArgs.Empty);
			}
			_lastClickTime = App.Clock.Time;
		}
		AddOneTimePreGuiInputCallback(OnClearWasClicked, onlyWhenActive: false, -100);
	}

	/// <summary>
	/// Called when the WasClicked and WasDoubleClicked flags should be cleared.
	/// </summary>
	private void OnClearWasClicked()
	{
		WasClicked = false;
		WasDoubleClicked = false;
	}

	/// <summary>
	/// Starts producing repeated Clicked events.
	/// </summary>
	private void StartHolding()
	{
		if (!_isHolding)
		{
			_repeater.Reset();
			Widget.BeforeFrameInput += OnCheckForHoldRepeat;
			_isHolding = true;
		}
	}

	/// <summary>
	/// Stops producing repeated Clicked events.
	/// </summary>
	private void StopHolding()
	{
		if (_isHolding)
		{
			Widget.BeforeFrameInput -= OnCheckForHoldRepeat;
			_isHolding = false;
		}
	}

	/// <summary>
	/// Called to check for repeat Clicked events due to holding.
	/// </summary>
	private void OnCheckForHoldRepeat(object? sender, EventArgs e)
	{
		if (_repeater.Tick(App.Clock.Time))
		{
			OnClicked(detectDoubleClick: false);
		}
	}
}
