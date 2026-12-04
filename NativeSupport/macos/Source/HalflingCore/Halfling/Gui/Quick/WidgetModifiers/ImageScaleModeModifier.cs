using Halfling.Gui.Components.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the ScaleMode of an IImageWidget widget.
/// </summary>
public sealed class ImageScaleModeModifier : BaseQuickWidgetModifier<IImageWidget, SpriteScaleMode, ImageScaleModeModifier>
{
	public ImageScaleModeModifier(SpriteScaleMode value)
		: base(value)
	{
	}

	protected override void Modify(IImageWidget widget, SpriteScaleMode value)
	{
		widget.ImageSprite.ScaleMode = value;
	}
}
