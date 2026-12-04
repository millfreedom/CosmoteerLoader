using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Developer;

[ReflectiveSerialization(Explicit = true)]
internal class DeveloperToolbarRules
{
	[Serialize]
	public ISprite ToolbarIcon;
}
