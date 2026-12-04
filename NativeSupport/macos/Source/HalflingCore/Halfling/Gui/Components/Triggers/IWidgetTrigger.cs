namespace Halfling.Gui.Components.Triggers;

/// <summary>
/// Exposes methods that allow a trigger attached to a widget to be notified when it is attached, detached, activated, or deactivated.
/// Triggers are intended to be cloned when widgets are copied.
/// </summary>
public interface IWidgetTrigger
{
	/// <summary>
	/// Called when this trigger has been attached to the specified Widget.
	/// </summary>
	void OnAttached(Widget widget);

	/// <summary>
	/// Called when this trigger has been detached from the specified Widget.
	/// </summary>
	void OnDetached(Widget widget);

	/// <summary>
	/// Returns an exact copy of this trigger, except that it has not been added to any WidgetTriggerManager.
	/// </summary>
	IWidgetTrigger Clone();
}
