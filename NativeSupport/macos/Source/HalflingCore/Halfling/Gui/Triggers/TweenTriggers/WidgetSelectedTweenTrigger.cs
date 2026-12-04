using System;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers.TweenTriggers;

/// <summary>
/// A widget trigger that causes a tween while the widget is selected.
/// </summary>
public class WidgetSelectedTweenTrigger : BaseWidgetTweenTrigger
{
	private readonly Func<Widget, ISelectionStateProvider> _getSelectionStateProvider;

	private ISelectionStateProvider? _selectionStateProvider;

	/// <summary>
	/// Creates a new WidgetSelectedTweenTrigger.
	/// </summary>
	/// <param name="getSelectionStateProvider">A method that, given a Widget, returns the ISelectionStateProvider component that this trigger should listen to.</param>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public WidgetSelectedTweenTrigger(Func<Widget, ISelectionStateProvider> getSelectionStateProvider, AddInfluencersCallback addInfluencers)
		: base(addInfluencers)
	{
		if (getSelectionStateProvider == null)
		{
			throw new ArgumentNullException("getSelectionStateProvider");
		}
		_getSelectionStateProvider = getSelectionStateProvider;
	}

	/// <summary>
	/// Initializes a new WidgetSelectedTweenTrigger by copying all of the base settings from the specified other WidgetSelectedTweenTrigger.
	/// This constructor should be used when cloning a WidgetSelectedTweenTrigger.
	/// </summary>
	protected WidgetSelectedTweenTrigger(WidgetSelectedTweenTrigger copyFrom)
		: base(copyFrom)
	{
		_getSelectionStateProvider = copyFrom._getSelectionStateProvider;
	}

	/// <summary>
	/// Creates a new WidgetSelectedTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a SelectableButton or one of its subclasses.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetSelectedTweenTrigger ForSelectableButton(AddInfluencersCallback addInfluencers)
	{
		return new WidgetSelectedTweenTrigger((Widget w) => ((SelectableButton)w).SelectionController, addInfluencers);
	}

	/// <summary>
	/// Creates a new WidgetSelectedTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a ToggleButton or one of its subclasses.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetSelectedTweenTrigger ForCheckButton(AddInfluencersCallback addInfluencers)
	{
		return new WidgetSelectedTweenTrigger((Widget w) => ((ToggleButton)w).SelectionController, addInfluencers);
	}

	/// <summary>
	/// Creates a new WidgetSelectedTweenTrigger.
	/// The returned trigger is pre-configured to assume that the attached widget is a ListItem or one of its subclasses.
	/// </summary>
	/// <param name="addInfluencers">The method that will be called when necessary to add the influencers to the widget.</param>
	public static WidgetSelectedTweenTrigger ForListItem(AddInfluencersCallback addInfluencers)
	{
		return new WidgetSelectedTweenTrigger((Widget w) => ((ListItem)w).SelectionController, addInfluencers);
	}

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public override IWidgetTrigger Clone()
	{
		return new WidgetSelectedTweenTrigger(this);
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected override void OnAttached(Widget widget)
	{
		_selectionStateProvider = _getSelectionStateProvider(widget);
		_selectionStateProvider.Selected += OnWidgetSelected;
		_selectionStateProvider.Deselected += OnWidgetDeselected;
		if (_selectionStateProvider.IsSelected)
		{
			StartTween();
		}
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected override void OnDetached(Widget widget)
	{
		_selectionStateProvider.Selected -= OnWidgetSelected;
		_selectionStateProvider.Deselected -= OnWidgetDeselected;
		_selectionStateProvider = null;
		StopTween();
	}

	/// <summary>
	/// Called when the widget is selected.
	/// </summary>
	private void OnWidgetSelected(object? sender, EventArgs e)
	{
		StartTween();
	}

	/// <summary>
	/// Called when the widget is deselected.
	/// </summary>
	private void OnWidgetDeselected(object? sender, EventArgs e)
	{
		StopTween();
	}
}
