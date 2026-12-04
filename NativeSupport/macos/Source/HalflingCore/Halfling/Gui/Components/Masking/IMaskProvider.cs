namespace Halfling.Gui.Components.Masking;

/// <summary>
/// Exposes members that allow an object to serve as a "mask" for another component.
/// </summary>
public interface IMaskProvider
{
	/// <summary>
	/// Gets the widget component that, when rendered, begins the masked region.
	/// </summary>
	WidgetComponent BeginMaskComponent { get; }

	/// <summary>
	/// Gets the widget component that, when rendered, ends the masked region.
	/// </summary>
	WidgetComponent EndMaskComponent { get; }
}
