using System;
using Halfling.Gui.Quick.WidgetModifiers;

namespace Halfling.Gui.Quick;

/// <summary>
/// When added as a modifier to a declared widget, right-clicking that widget will open the context menu referenced by this ContextMenuRef.
/// </summary>
public sealed class ContextMenuRef : BaseQuickWidgetModifier<Widget, ContextMenu?, ContextMenuRef>
{
	/// <summary>
	/// Creates a new ContextMenuRef that references the specified ContextMenu.
	/// </summary>
	public ContextMenuRef(ContextMenu? value)
		: base(value)
	{
	}

	/// <summary>
	/// Modifies the specified widget with the specified value.
	/// </summary>
	protected override void Modify(Widget widget, ContextMenu? value)
	{
		if (value != null)
		{
			widget.ConfigureAltClick(App.Mouse.RightButton, (object? sender, EventArgs args) =>
			{
				value.ShowNearCursor(widget.Root);
			});
		}
	}
}
