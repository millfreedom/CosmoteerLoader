using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the widget is in a particular input state.
/// </summary>
public class WidgetInputStateTweenTrigger : BaseWidgetTweenTrigger
{
	private readonly Func<Widget, IInputStateProvider> _getInputStateProvider;

	private readonly InputState _inputStateFlags;

	private IInputStateProvider? _inputStateProvider;

	/// <summary>
	/// Creates a new WidgetInputStateTweenTrigger.
	/// </summary>
	/// <param name="getInputStateProvider">A method that, given a Widget, returns the IInputStateProvider component that this trigger should listen to.</param>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetInputStateTweenTrigger(Func<Widget, IInputStateProvider> getInputStateProvider, InputState inputStateFlags, AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
		if (getInputStateProvider == null)
		{
			throw new ArgumentNullException("getInputStateProvider");
		}
		_getInputStateProvider = getInputStateProvider;
		_inputStateFlags = inputStateFlags;
	}

	/// <summary>
	/// Initializes a new WidgetInputStateTweenTrigger by copying all of the base settings from the specified other WidgetInputStateTweenTrigger.
	/// This constructor should be used when cloning a WidgetInputStateTweenTrigger.
	/// </summary>
	protected WidgetInputStateTweenTrigger(WidgetInputStateTweenTrigger copyFrom)
		: base(copyFrom)
	{
		_getInputStateProvider = copyFrom._getInputStateProvider;
		_inputStateFlags = copyFrom._inputStateFlags;
	}

	/// <summary>
	/// Creates a new WidgetInputStateTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a DynamicWidget or one of its subclasses.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetInputStateTweenTrigger ForDynamicWidget(InputState inputStateFlags, AddInfluencersCallback addInfluencers)
	{
		return new WidgetInputStateTweenTrigger((Widget w) => ((DynamicWidget)w).InputStateController, inputStateFlags, addInfluencers);
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetInputStateTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_inputStateProvider = _getInputStateProvider(widget);
		_inputStateProvider.InputStateChanged += OnWidgetInputStateChanged;
		if ((_inputStateProvider.InputState & _inputStateFlags) != 0)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_inputStateProvider.InputStateChanged -= OnWidgetInputStateChanged;
		_inputStateProvider = null;
		StopTween();
	}

	/// <summary>
	/// Called when the input state of the attached widget has changed.
	/// </summary>
	private void OnWidgetInputStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		if ((e.NewValue & _inputStateFlags) != 0)
		{
			StartTween();
		}
		else
		{
			StopTween();
		}
	}
}
