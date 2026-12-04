using Cosmoteer.Backgrounds;
using Cosmoteer.Simulation.Cameras;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores general simulation rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class SimRules
{
	[Serialize]
	[PortableHash]
	public Time AudioSpeedIncreaseDuration;

	[Serialize]
	[PortableHash]
	public Time AudioSpeedDecreaseDuration;

	[Serialize]
	[PortableHash]
	public float PhysicsUpdatesPerSecond;

	[Serialize]
	[PortableHash]
	public float CCDThresholdVelocity;

	[Serialize]
	[PortableHash]
	public Time SightCircleFadeDuration;

	[Serialize]
	public Time SightCircleSizeTweenSpeed;

	[Serialize]
	[PortableHash]
	public float StasisCellSize;

	[Serialize]
	[PortableHash]
	public float StasisLiveRange;

	[Serialize]
	[PortableHash]
	public float StasisPreloadRange;

	[Serialize]
	[PortableHash]
	public Time StasisUpdateInterval;

	[Serialize]
	public float StandardLightHeight;

	[Serialize]
	public Time ShipHideAlphaTweenDuration;

	[Serialize]
	[PortableHash]
	public NetworkRules Network;

	[Serialize]
	public GridRules Grid;

	[Serialize]
	public CameraRules Camera;

	[Serialize]
	public SimGuiRules SimGui;

	[Serialize]
	[PortableHash]
	public GameSpeed[] GameSpeeds;

	[Serialize]
	public Sprite DebugPointLightSprite;

	[Serialize]
	public float DebugPointLightHeight;
}
