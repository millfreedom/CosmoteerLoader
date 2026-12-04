using System;
using Halfling.Events;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is focused.
/// </summary>
public class WidgetFocusedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, IFocusStateProvider> _getFocusStateProvider;

	private readonly Action<Widget> _onFocused;

	private IFocusStateProvider? _focusStateProvider;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetFocusedTrigger that calls the specified delegate when the widget is focused.
	/// </summary>
	/// <param name="getFocusStateProvider">A method that, given a Widget, returns the IFocusStateProvider component that this trigger should listen to.</param>
	public WidgetFocusedTrigger(Func<Widget, IFocusStateProvider> getFocusStateProvider, Action<Widget> onFocused)
	{
		if (getFocusStateProvider == null)
		{
			throw new ArgumentNullException("getFocusStateProvider");
		}
		if (onFocused == null)
		{
			throw new ArgumentNullException("onFocused");
		}
		_getFocusStateProvider = getFocusStateProvider;
		_onFocused = onFocused;
	}

	/// <summary>
	/// Creates a new WidgetFocusedTrigger that calls the specified delegate when the widget is focused.
	/// The returned trigger is pre-configured to assume that the attached widget is a DropList.
	/// </summary>
	public static WidgetFocusedTrigger ForDropList(Action<DropList> onFocused)
	{
		if (onFocused == null)
		{
			throw new ArgumentNullException("onFocused");
		}
		return new WidgetFocusedTrigger((Widget w) => ((DropList)w).FocusController, (Widget w) =>
		{
			onFocused((DropList)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetFocusedTrigger that calls the specified delegate when the widget is focused.
	/// The returned trigger is pre-configured to assume that the attached widget is a TextEditField.
	/// </summary>
	public static WidgetFocusedTrigger ForTextEditBox(Action<TextEditField> onFocused)
	{
		if (onFocused == null)
		{
			throw new ArgumentNullException("onFocused");
		}
		return new WidgetFocusedTrigger((Widget w) => ((TextEditField)w).FocusController, (Widget w) =>
		{
			onFocused((TextEditField)w);
		});
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetFocusedTrigger(_getFocusStateProvider, _onFocused);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_focusStateProvider = _getFocusStateProvider(widget);
		_focusStateProvider.Focused += OnWidgetFocused;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_focusStateProvider.Focused -= OnWidgetFocused;
		_focusStateProvider = null;
	}

	/// <summary>
	/// Called when the widget is focused.
	/// </summary>
	private void OnWidgetFocused(object? sender, EventArgs e)
	{
		_onFocused(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
