using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Gui;

/// <summary>
/// A simple loading spinner.
/// </summary>
internal class Spinner : Widget
{
	/// <summary>
	/// Creates a new Spinner widget.
	/// </summary>
	public Spinner()
	{
		Size = GameApp.Rules.Menus.Spinner.Size;
		Components.Add(new WidgetDelegatedRenderer(OnRender, this));
	}

	/// <summary>
	/// Called to render the spinner.
	/// </summary>
	private static void OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		ISprite spinner = GameApp.Rules.Menus.Spinner;
		Direction rot = (Direction)((float)GameApp.Rules.Menus.SpinnerSpeed * (float)App.Clock.Time);
		RotRect r = RotRect.CenteredOn(uiScreenRect.Center, spinner.Size, rot);
		Quad q = new Quad(r, spinner);
		q.V1.Color *= colorScale;
		q.V2.Color *= colorScale;
		q.V3.Color *= colorScale;
		q.V4.Color *= colorScale;
		App.Graphics.SetToMaterial(spinner);
		App.Graphics.Draw(in q);
	}
}
