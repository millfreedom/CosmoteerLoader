using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// Stores rules related to the GUI for managing the ship's comms.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CommsGuiRules
{
	[Serialize]
	public ISprite ToolIcon;

	[Serialize]
	public ISprite HailIcon;

	[Serialize]
	public ISprite AcceptHailIcon;

	[Serialize]
	public ISprite DeclineHailIcon;

	[Serialize]
	public ISprite HailingIcon;

	[Serialize]
	public ISprite AIHailingIcon;

	[Serialize]
	public ISprite HailingFailedIcon;

	[Serialize]
	public ISoundEffect HailingSound;

	[Serialize]
	public ISoundEffect HailAnsweredSound;

	[Serialize]
	public ISoundEffect HailFailedSound;

	[Serialize]
	public ISoundEffect TruceBrokenSound;

	[Serialize]
	public Cursor CursorValid;

	[Serialize]
	public Cursor CursorInvalid;

	[Serialize]
	public IMaterial RadioUnderlayUntargetedMaterial;

	[Serialize]
	public IMaterial RadioUnderlayTargetedMaterial;

	[Serialize]
	public IMaterial HailUnderlayUntargetedMaterial;

	[Serialize]
	public IMaterial HailUnderlayInCommsMaterial;

	[Serialize]
	public IMaterial HailUnderlayTargetedMaterial;

	[Serialize]
	public IMaterial HailUnderlayDecliningMaterial;

	[Serialize]
	public ISprite MissionsTabIcon;

	[Serialize]
	public ISprite HireTabIcon;

	[Serialize]
	public ISprite TradeTabIcon;

	[Serialize]
	public ISprite TechsTabIcon;

	[Serialize]
	public ISprite DialogueTabIcon;

	[Serialize]
	public ISprite DefaultDialogueLineIcon;

	[Serialize]
	public ISprite AcceptSurrenderIcon;

	[Serialize]
	public ISprite RejectSurrenderIcon;

	[Serialize]
	public ISprite OfferSurrenderIcon;

	[Serialize]
	public float HoldGuiOnAICallDuration;

	[Serialize]
	public (Time, Color)[] TruceBrokenTitleColorAnim;

	[Serialize]
	public (Time, Color)[] TruceBrokenInfoColorAnim;

	[Serialize]
	public (Time, Color)[] TruceBrokenFameAnimIn;

	[Serialize]
	public (Time, Color)[] TruceBrokenFameAnimOut;

	[Serialize]
	public Time TruceBrokenFameTickDuration;

	[Serialize]
	public Time TruceBrokenDelayBeforeFameDuration;

	[Serialize]
	public Time TruceBrokenHoldAnimDelayOut;

	[Serialize]
	public ISoundEffect LoopCommsWaveEmptySound;

	[Serialize]
	public ISoundEffect LoopCommsWaveTargettingSound;

	[Serialize]
	public Time CommsWaveFalloffDuration;
}
