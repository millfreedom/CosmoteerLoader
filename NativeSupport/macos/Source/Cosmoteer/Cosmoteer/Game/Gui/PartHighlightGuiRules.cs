using Halfling;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui;

[ReflectiveSerialization(Explicit = true)]
internal class PartHighlightGuiRules
{
	[Serialize]
	public Color Color;

	[Serialize(Optional = true)]
	public Color? BorderColor;

	[Serialize(Optional = true)]
	public Range<float> AlphaOverIntensity = new Range<float>(0f, 1f);

	private PartHighlightGuiRules()
	{
	}

	public PartHighlightGuiRules(Color color, Color? borderColor)
	{
		Color = color;
		BorderColor = borderColor;
	}
}
