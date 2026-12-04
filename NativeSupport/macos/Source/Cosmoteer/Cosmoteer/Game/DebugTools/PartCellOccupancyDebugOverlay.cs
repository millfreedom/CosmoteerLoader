using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Game.DebugTools;

internal class PartCellOccupancyDebugOverlay : DebugOverlay
{
	public override string ToggleName => "Part Cell Occupancy";

	public override void DrawOverlay(GameDebugTools tools)
	{
		foreach (Part part in tools.Sim.PlayerInput.SelectedParts)
		{
			if (part.Rules.OccupiedCellAreas == null)
			{
				continue;
			}
			foreach (KeyValuePair<IntVector2, float> occupiedCellArea in part.Rules.OccupiedCellAreas)
			{
				var (cell, area) = occupiedCellArea;
				Vector2 shipCell = part.TransformPointFromRules((Vector2)cell + new Vector2(0.5f, 0.5f));
				Vector2 worldCellCenter = part.Ship.TransformPointToWorld(shipCell);
				App.Dev.DrawText($"{area:N3}", worldCellCenter, Color.Orange, tools.Sim);
			}
		}
	}
}
