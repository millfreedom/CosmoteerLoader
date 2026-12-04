using Halfling.Gui.Components.Triggers;

namespace Halfling.Gui.Triggers;

/// <summary>
/// An abstract base class that implements the IWidgetTrigger interface.
/// </summary>
public abstract class BaseWidgetTrigger : IWidgetTrigger
{
	/// <summary>
	/// Gets the Widget to which this trigger is currently attached.
	/// </summary>
	public Widget? Widget { get; private set; }

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	public abstract IWidgetTrigger Clone();

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	void IWidgetTrigger.OnAttached(Widget widget)
	{
		Widget = widget;
		OnAttached(widget);
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	void IWidgetTrigger.OnDetached(Widget widget)
	{
		OnDetached(widget);
		Widget = null;
	}

	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	protected virtual void OnAttached(Widget widget)
	{
	}

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	protected virtual void OnDetached(Widget widget)
	{
	}
}
