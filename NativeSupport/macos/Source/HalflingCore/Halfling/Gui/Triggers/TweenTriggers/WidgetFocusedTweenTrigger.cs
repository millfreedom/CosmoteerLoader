using System;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the widget is focused.
/// </summary>
public class WidgetFocusedTweenTrigger : BaseWidgetTweenTrigger
{
	private readonly Func<Widget, IFocusStateProvider> _getFocusStateProvider;

	private IFocusStateProvider? _focusStateProvider;

	/// <summary>
	/// Creates a new WidgetFocusedTweenTrigger.
	/// </summary>
	/// <param name="getFocusStateProvider">A method that, given a Widget, returns the IFocusStateProvider component that this trigger should listen to.</param>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetFocusedTweenTrigger(Func<Widget, IFocusStateProvider> getFocusStateProvider, AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
		if (getFocusStateProvider == null)
		{
			throw new ArgumentNullException("getFocusStateProvider");
		}
		_getFocusStateProvider = getFocusStateProvider;
	}

	/// <summary>
	/// Initializes a new WidgetFocusedTweenTrigger by copying all of the base settings from the specified WidgetFocusedTweenTrigger.
	/// </summary>
	protected WidgetFocusedTweenTrigger(WidgetFocusedTweenTrigger copyFrom)
		: base(copyFrom)
	{
		_getFocusStateProvider = copyFrom._getFocusStateProvider;
	}

	/// <summary>
	/// Creates a new WidgetFocusedTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a DropList.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetFocusedTweenTrigger ForDropList<T>(AddInfluencersCallback addInfluencers) where T : Widget, ISelectableWidget
	{
		return new WidgetFocusedTweenTrigger((Widget w) => ((DropList<T>)w).FocusController, addInfluencers);
	}

	/// <summary>
	/// Creates a new WidgetFocusedTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a TextEditField.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetFocusedTweenTrigger ForTextEditBox(AddInfluencersCallback addInfluencers)
	{
		return new WidgetFocusedTweenTrigger((Widget w) => ((TextEditField)w).FocusController, addInfluencers);
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetFocusedTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_focusStateProvider = _getFocusStateProvider(widget);
		_focusStateProvider.Focused += OnWidgetFocused;
		_focusStateProvider.Defocused += OnWidgetDefocused;
		if (_focusStateProvider.IsFocused)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_focusStateProvider.Focused -= OnWidgetFocused;
		_focusStateProvider.Defocused -= OnWidgetDefocused;
		_focusStateProvider = null;
		StopTween();
	}

	/// <summary>
	/// Called when the attached widget is selected.
	/// </summary>
	private void OnWidgetFocused(object? sender, EventArgs e)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the attached widget is deselected.
	/// </summary>
	private void OnWidgetDefocused(object? sender, EventArgs e)
	{
		StopTween();
	}
}
