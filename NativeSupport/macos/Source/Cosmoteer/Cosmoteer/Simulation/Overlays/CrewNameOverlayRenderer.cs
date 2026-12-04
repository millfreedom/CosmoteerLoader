using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Simulation.Overlays;

internal class CrewNameOverlayRenderer
{
	private static TextRenderer? s_textRenderer;

	public static void DrawCrewNames(SimRoot sim)
	{
		if (!Settings.ShowFavoriteCrewNamesOnHover)
		{
			return;
		}
		if (s_textRenderer == null)
		{
			s_textRenderer = CreateTextRenderer();
		}
		using TempList<SpaceCrew> spaceCrew = TempList<SpaceCrew>.Alloc();
		sim.Crew.FindSpaceCrewIntersectingWith(sim.WorldMouseLoc, spaceCrew, SpaceCrewFilter);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.FindIntersectingWith(sim.WorldMouseLoc, ships, approximate: false, ShipFilter);
		IEnumerable<ShipCrew> shipCrew = Array.Empty<ShipCrew>();
		foreach (Ship ship in ships)
		{
			Vector2 shipMouseLoc = ship.TransformPointFromWorld(sim.WorldMouseLoc);
			IntRect bounds = IntRect.CenteredOn(Ship.GetCellFromShipLoc(shipMouseLoc), new IntVector2(3, 3));
			shipCrew = from c in ship.Crew.GetCrewAt(bounds)
				where ShipCrewFilter(c, shipMouseLoc)
				select c;
		}
		foreach (SpaceCrew crew in spaceCrew)
		{
			float yOffset = crew.Rules.Radius;
			Vector2 screenPoint = sim.Viewport.TransformScreenPointFromWorld(crew.WorldLocation + new Vector2(0f, yOffset));
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics) * Matrix.Translation(in screenPoint)))
			{
				s_textRenderer.Text = crew.Soul.Name;
				Rect backgroundRect = s_textRenderer.BoundingRect.Inflate(0.2f);
				App.Graphics.SetToMaterial(null);
				App.Graphics.Draw<Quad>(new Quad(backgroundRect, new Color(0f, 0f, 0f, 0.5f)));
				s_textRenderer.Draw(Color.White);
			}
		}
		foreach (ShipCrew crew2 in shipCrew)
		{
			float yOffset2 = crew2.Rules.Radius;
			Vector2 screenPoint2 = sim.Viewport.TransformScreenPointFromWorld(crew2.WorldVisualLocation + new Vector2(0f, yOffset2));
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics) * Matrix.Translation(in screenPoint2)))
			{
				s_textRenderer.Text = crew2.Soul.Name;
				App.Graphics.SetToMaterial(null);
				s_textRenderer.Draw(Color.White);
			}
		}
	}

	private static bool SpaceCrewFilter(SpaceCrew crew)
	{
		Ship ship = crew.Soul.HomeShip;
		if (ship != null && ship.IsViewableByLocalPlayer)
		{
			return crew.Soul.IsFavorite;
		}
		return false;
	}

	private static bool ShipFilter(Ship ship)
	{
		if (ship.IsViewableByLocalPlayer)
		{
			return ship.Renderer.RoofOpacity < 1f;
		}
		return false;
	}

	private static bool ShipCrewFilter(ShipCrew crew, Vector2 shipMouseLoc)
	{
		float sqrRadius = Mathx.Pow(crew.Rules.Radius, 2f);
		if (crew.Soul.IsFavorite)
		{
			return shipMouseLoc.DistanceSquaredTo(crew.Location) < sqrRadius;
		}
		return false;
	}

	private static TextRenderer CreateTextRenderer()
	{
		WidgetTextRenderer labelTR = WidgetRules.Instance.Label.TextRenderer;
		TextRenderer tr = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic);
		tr.FontScale = GuiRoot.GlobalUIScale;
		tr.FontStyle = FontStyle.Bold;
		tr.Font = WidgetRules.Instance.ShadowFont;
		tr.Color = labelTR.Color;
		tr.BackgroundColor = labelTR.BackgroundColor;
		tr.HAlignment = HAlignment.Center;
		tr.VAlignment = VAlignment.Top;
		tr.XmlFormatting = true;
		tr.Clip = false;
		tr.UseOrthographicTransforms = false;
		return tr;
	}
}
