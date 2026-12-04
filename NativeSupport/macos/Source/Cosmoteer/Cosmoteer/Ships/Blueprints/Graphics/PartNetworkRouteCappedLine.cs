using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints.Graphics;

[SerialDerivedType(TypeName = "CappedLine")]
internal class PartNetworkRouteCappedLine : BasePartNetworkRouteLine
{
	[Serialize(Alias = "")]
	public CappedLine Line;

	public override void SetQuads(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads, Segment segment, bool isConnected, bool bidirectional, bool isRoutable)
	{
		Line.SetQuads(lineQuads, beginCapQuads, endCapQuads, null, segment.Point1, segment.Point2, GetColor(isConnected, isRoutable));
	}

	public override void Draw(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads)
	{
		if (lineQuads != null && lineQuads.Count > 0)
		{
			App.Graphics.SetToMaterial(Line.LineSprite);
			App.Graphics.Draw(lineQuads);
		}
		if (beginCapQuads != null && beginCapQuads.Count > 0)
		{
			App.Graphics.SetToMaterial(Line.BeginCapSprite);
			App.Graphics.Draw(beginCapQuads);
		}
		if (endCapQuads != null && endCapQuads.Count > 0)
		{
			App.Graphics.SetToMaterial(Line.EndCapSprite);
			App.Graphics.Draw(endCapQuads);
		}
	}
}
