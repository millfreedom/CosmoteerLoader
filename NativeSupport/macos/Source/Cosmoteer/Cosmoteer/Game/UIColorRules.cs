using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores rules related to customizable UI colors.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class UIColorRules
{
	[Serialize]
	public Color DefaultPlayerColor;

	[Serialize]
	public Color DefaultEnemyColor;

	[Serialize]
	public Color DefaultAllyColor;

	[Serialize]
	public Color DefaultNeutralColor;

	[Serialize]
	public ColorblindPreset[] ColorblindPresets;
}
