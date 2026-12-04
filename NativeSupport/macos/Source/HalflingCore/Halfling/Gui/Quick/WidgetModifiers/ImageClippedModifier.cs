using Halfling.Gui.Components.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Clipped property of an IImageWidget widget.
/// </summary>
public sealed class ImageClippedModifier : BaseQuickWidgetModifier<IImageWidget, bool, ImageClippedModifier>
{
	public ImageClippedModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(IImageWidget widget, bool value)
	{
		widget.ImageSprite.Clipped = value;
	}
}
