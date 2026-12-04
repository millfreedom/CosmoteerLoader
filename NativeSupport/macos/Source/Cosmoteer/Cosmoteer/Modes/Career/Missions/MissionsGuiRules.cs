using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores rules related to the GUIs for displaying and managing missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MissionsGuiRules
{
	[Serialize]
	public ISprite LogIcon;

	[Serialize]
	public ISprite ReputationIcon;

	[Serialize]
	public ISprite TrackedIcon;

	[Serialize]
	public ISprite UntrackedIcon;

	[Serialize]
	public ISoundEffect NewMissionSound;

	[Serialize]
	public ISoundEffect MissionCompletedSound;

	[Serialize]
	public ISoundEffect MissionFailedSound;

	[Serialize]
	public ISoundEffect FameLevelUpSound;

	[Serialize]
	public ISoundEffect GoToMissionSound;

	[Serialize]
	public ISoundEffect ReputationLevelUpSound;

	[Serialize]
	public ISoundEffect ReputationLevelDownSound;

	[Serialize]
	public (Time, Color)[] NewMissionColorAnim;

	[Serialize]
	public (Time, Color)[] NewMissionNameColorAnim;

	[Serialize]
	public (Time, Color)[] MissionCompletedColorAnimIn;

	[Serialize]
	public (Time, Color)[] MissionCompletedNameColorAnimIn;

	[Serialize]
	public Time MissionCompletedFirstRewardAnimDelayIn;

	[Serialize]
	public Time MissionCompletedAdditionalRewardAnimDelayIn;

	[Serialize]
	public (Time, Color)[] MissionCompletedRewardColorAnimIn;

	[Serialize]
	public Time MissionCompletedRewardTickDuration;

	[Serialize]
	public Time MissionCompletedDelayAfterLastReward;

	[Serialize]
	public (Time, Color)[] MissionCompletedColorAnimOut;

	[Serialize]
	public (Time, Color)[] MissionCompletedNameColorAnimOut;

	[Serialize]
	public Time MissionCompletedFirstRewardAnimDelayOut;

	[Serialize]
	public Time MissionCompletedAdditionalRewardAnimDelayOut;

	[Serialize]
	public (Time, Color)[] MissionCompletedRewardColorAnimOut;

	[Serialize]
	public (Time, Color)[] MissionFailedColorAnim;

	[Serialize]
	public (Time, Color)[] MissionFailedNameColorAnim;

	[Serialize]
	public (Time, Color)[] FameLevelUpColorAnim;

	[Serialize]
	public (Time, Color)[] FameLevelUpNameColorAnim;

	[Serialize]
	public (Time, Color)[] ReputationLevelUpColorAnim;

	[Serialize]
	public (Time, Color)[] FameLevelUpCrewColorAnim;

	[Serialize]
	public Time FameLevelUpCrewAnimDelayIn;

	[Serialize]
	public (Time, Color)[] ReputationLevelUpNameColorAnim;

	[Serialize]
	public (Time, Color)[] ReputationLevelDownColorAnim;

	[Serialize]
	public (Time, Color)[] ReputationLevelDownNameColorAnim;

	[Serialize]
	public int MaxTrackedMissions;

	[Serialize]
	public ISprite TrackedMissionLandmarkIcon;

	[Serialize]
	public Vector2 TrackedMissionLandmarkIconOffset;

	[Serialize]
	public ISprite TrackedMissionPOIIcon;

	[Serialize]
	public Vector2 TrackedMissionPOIIconOffset;

	[Serialize]
	public ISprite TrackedMissionNodeIcon;

	[Serialize]
	public Vector2 TrackedMissionNodeIconOffset;

	[Serialize]
	public ISprite UntrackedMissionLandmarkIcon;

	[Serialize]
	public Vector2 UntrackedMissionLandmarkIconOffset;

	[Serialize]
	public ISprite UntrackedMissionPOIIcon;

	[Serialize]
	public Vector2 UntrackedMissionPOIIconOffset;

	[Serialize]
	public ISprite UntrackedMissionNodeIcon;

	[Serialize]
	public Vector2 UntrackedMissionNodeIconOffset;
}
