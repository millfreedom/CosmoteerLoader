using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints.Graphics;

[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class BasePartNetworkRouteLine
{
	[Serialize(Optional = true)]
	public Color ColorFactor = Color.White;

	[Serialize(Optional = true)]
	public Color? DisconnectedColorFactor;

	[Serialize(Optional = true)]
	public Color? UnroutableColorFactor;

	[Serialize(Optional = true)]
	public bool RenderToSeparateTexture;

	public abstract void SetQuads(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads, Segment segment, bool isConnected, bool bidirectional, bool isRoutable);

	public abstract void Draw(GraphicsList<Quad>? lineQuads, GraphicsList<Quad>? beginCapQuads, GraphicsList<Quad>? endCapQuads);

	protected Color GetColor(bool isConnected, bool isRoutable)
	{
		Color color = ColorFactor;
		Color? disconnectedColorFactor = DisconnectedColorFactor;
		if (disconnectedColorFactor.HasValue)
		{
			Color disconnectedColor = disconnectedColorFactor.GetValueOrDefault();
			if (!isConnected)
			{
				color *= disconnectedColor;
			}
		}
		disconnectedColorFactor = UnroutableColorFactor;
		if (disconnectedColorFactor.HasValue)
		{
			Color unroutableColor = disconnectedColorFactor.GetValueOrDefault();
			if (!isRoutable)
			{
				color *= unroutableColor;
			}
		}
		return color;
	}
}
