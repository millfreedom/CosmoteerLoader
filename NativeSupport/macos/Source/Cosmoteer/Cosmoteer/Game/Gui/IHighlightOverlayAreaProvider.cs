using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Game.Gui;

internal interface IHighlightOverlayAreaProvider
{
	ID<PartHighlightGuiRules>? HighlightID { get; }

	IEnumerable<(IntVector2 Cell, float Intensity)> GetHighlightCells(PartInfo partInfo);
}
