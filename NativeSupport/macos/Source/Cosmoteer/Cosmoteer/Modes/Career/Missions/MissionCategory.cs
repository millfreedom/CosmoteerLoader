using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores information about a category of missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MissionCategory
{
	[Serialize]
	public ID<MissionCategory> ID;

	[Serialize]
	public KeyString NameKey;

	public float Sort => GameApp.Rules.CareerMode.MissionCategories.IndexOf(this);
}
