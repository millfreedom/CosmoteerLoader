using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores meta information about a type of mission.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MissionMetatype
{
	[Serialize]
	public string NameKey;

	[Serialize(Optional = true)]
	public string? DescriptionKey;

	[Serialize]
	public ID<MissionCategory> CategoryID;

	[Serialize(Optional = true)]
	public KeyString? OverrideMissionCompletedKey;

	[Serialize(Optional = true)]
	public bool AutoTrack = true;

	[Serialize(Optional = true)]
	public bool KeepInLog;

	public MissionCategory Category => GameApp.Rules.CareerMode.MissionCategories.First((MissionCategory c) => c.ID == CategoryID);
}
