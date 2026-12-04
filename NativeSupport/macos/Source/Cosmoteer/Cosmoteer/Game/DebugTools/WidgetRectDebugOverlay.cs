using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Game.DebugTools;

internal class WidgetRectDebugOverlay : DebugOverlay
{
	public override string ToggleName => "Widget Rects";

	public override void DrawOverlay(GameDebugTools tools)
	{
		foreach (Widget widget in tools.Game.Gui.GetWidgetsUnderPoint(tools.Game.Gui.UIMouseLocation))
		{
			Rect uiRect = tools.Game.Gui.TransformToPixels(widget.ScreenRect);
			App.Dev.DrawRect(uiRect, Color.Magenta);
			string name = widget.Name;
			if (name != null)
			{
				App.Dev.DrawText(name, uiRect.TopLeftCorner, Color.Magenta);
			}
		}
	}
}
