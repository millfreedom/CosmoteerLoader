using Cosmoteer.Backgrounds;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Game;

/// <summary>
/// Stores general game rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class GameRules
{
	[Serialize]
	[PortableHash]
	public GameGuiRules GameGui;

	[Serialize]
	public BackgroundRules Backgrounds;

	[Serialize]
	public Time MapTransitionDuration;

	[Serialize]
	public float MapTransitionSimZoomFactor;

	[Serialize]
	public float MapTransitionMapZoomFactor;

	[Serialize]
	[PortableHash]
	public int MaxFtlFuelPurchase;
}
