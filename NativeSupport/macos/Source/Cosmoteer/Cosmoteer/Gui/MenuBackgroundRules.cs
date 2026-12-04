using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores information about a menu background.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MenuBackgroundRules
{
	[Serialize]
	public ID<BackgroundStyleRules> BackgroundStyle;

	[Serialize(Optional = true)]
	public MenuBackgroundPlanetRules? Planet;

	[Serialize(Optional = true)]
	public Vector3 LightSource = new Vector3(-1f, -1f, -1f);
}
