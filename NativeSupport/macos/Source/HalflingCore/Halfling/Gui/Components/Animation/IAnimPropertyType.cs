namespace Halfling.Gui.Components.Animation;

/// <summary>
/// Exposes methods that together define a particular property of a widget that can be animated.
/// </summary>
public interface IAnimPropertyType
{
	/// <summary>
	/// Returns the current value of the property on the specified widget.
	/// </summary>
	float GetCurrentValue(Widget widget);

	/// <summary>
	/// Applies the specified value to the property on the specified widget.
	/// </summary>
	void SetValue(Widget widget, float val);
}
