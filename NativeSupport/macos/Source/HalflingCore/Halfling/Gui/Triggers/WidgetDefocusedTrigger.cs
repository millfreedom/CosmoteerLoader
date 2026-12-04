using System;
using Halfling.Events;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// A widget trigger that is triggered when the attached widget is defocused.
/// </summary>
public class WidgetDefocusedTrigger : BaseWidgetTrigger, ITrigger
{
	private readonly Func<Widget, IFocusStateProvider> _getFocusStateProvider;

	private readonly Action<Widget> _onDefocused;

	private IFocusStateProvider? _focusStateProvider;

	/// <summary>
	/// Invoked when the trigger occurs.
	/// </summary>
	public event EventHandler<EventArgs>? Triggered;

	/// <summary>
	/// Creates a new WidgetDefocusedTrigger that calls the specified delegate when the widget is defocused.
	/// </summary>
	/// <param name="getFocusStateProvider">A method that, given a Widget, returns the IFocusStateProvider component that this trigger should listen to.</param>
	public WidgetDefocusedTrigger(Func<Widget, IFocusStateProvider> getFocusStateProvider, Action<Widget> onDefocused)
	{
		if (getFocusStateProvider == null)
		{
			throw new ArgumentNullException("getFocusStateProvider");
		}
		if (onDefocused == null)
		{
			throw new ArgumentNullException("onDefocused");
		}
		_getFocusStateProvider = getFocusStateProvider;
		_onDefocused = onDefocused;
	}

	/// <summary>
	/// Creates a new WidgetDefocusedTrigger that calls the specified delegate when the widget is defocused.
	/// The returned trigger is pre-configured to assume that the attached widget is a DropList.
	/// </summary>
	public static WidgetDefocusedTrigger ForDropList(Action<DropList> onDefocused)
	{
		if (onDefocused == null)
		{
			throw new ArgumentNullException("onDefocused");
		}
		return new WidgetDefocusedTrigger((Widget w) => ((DropList)w).FocusController, (Widget w) =>
		{
			onDefocused((DropList)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetDefocusedTrigger that calls the specified delegate when the widget is defocused.
	/// The returned trigger is pre-configured to assume that the attached widget is a TextEditField.
	/// </summary>
	public static WidgetDefocusedTrigger ForTextEditBox(Action<TextEditField> onDefocused)
	{
		if (onDefocused == null)
		{
			throw new ArgumentNullException("onDefocused");
		}
		return new WidgetDefocusedTrigger((Widget w) => ((TextEditField)w).FocusController, (Widget w) =>
		{
			onDefocused((TextEditField)w);
		});
	}

	/// <summary>
	/// Creates a new WidgetDefocusedTrigger that calls the specified delegate when the widget is defocused.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetDefocusedTrigger(_getFocusStateProvider, _onDefocused);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_focusStateProvider = _getFocusStateProvider(widget);
		_focusStateProvider.Defocused += OnWidgetDefocused;
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_focusStateProvider.Defocused -= OnWidgetDefocused;
		_focusStateProvider = null;
	}

	/// <summary>
	/// Called when the widget is defocused.
	/// </summary>
	private void OnWidgetDefocused(object? sender, EventArgs e)
	{
		_onDefocused(Widget);
		Triggered?.Invoke(this, EventArgs.Empty);
	}
}
