namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// Exposes a property that allows the image sprite of a widget to be retrieved.
/// </summary>
public interface IImageWidget
{
	/// <summary>
	/// Gets the image sprite of this widget.
	/// </summary>
	WidgetSingleSprite ImageSprite { get; }
}
