using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores a preset of U.I. colors for a particular type of colorblindness.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ColorblindPreset
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public Color PlayerColor;

	[Serialize]
	public Color EnemyColor;

	[Serialize]
	public Color AllyColor;

	[Serialize]
	public Color NeutralColor;
}
