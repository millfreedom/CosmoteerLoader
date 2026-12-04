using Halfling;
using Halfling.Graphics;

namespace Cosmoteer.Game.Gui.Build.Stats;

internal interface IStatBarDefaults : ICommonStatGuiDefaults
{
	ISprite SegmentSprite { get; }

	Range<Color> ColorLerp { get; }
}
