using Halfling.Graphics;
using Halfling.Gui.Components.Menus;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the icon of a menu item or category.
/// </summary>
public sealed class MenuIconModifier : BaseQuickWidgetModifier<IMenuWithIcon, ISprite, MenuIconModifier>
{
	public MenuIconModifier(ISprite value)
		: base(value)
	{
	}

	protected override void Modify(IMenuWithIcon widget, ISprite value)
	{
		widget.IconSprite.SelfActive = value != null;
		widget.IconSprite.CopySpriteFrom(value);
	}
}
