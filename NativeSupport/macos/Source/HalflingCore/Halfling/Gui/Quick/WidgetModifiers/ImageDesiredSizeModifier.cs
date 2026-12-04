using Halfling.Geometry;
using Halfling.Gui.Components.Graphics;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the DesiredSize of an IImageWidget widget.
/// </summary>
public sealed class ImageDesiredSizeModifier : BaseQuickWidgetModifier<IImageWidget, Vector2, ImageDesiredSizeModifier>
{
	public ImageDesiredSizeModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(IImageWidget widget, Vector2 value)
	{
		widget.ImageSprite.DesiredSize = value;
	}
}
