namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents a particular type of quick-mode widget and exposes a method for creating a widget of that type.
/// </summary>
public interface IQuickWidgetType<out TWidget> where TWidget : Widget
{
	/// <summary>
	/// Creates and returns a new quick-mode widget of this type.
	/// </summary>
	TWidget Create();
}
