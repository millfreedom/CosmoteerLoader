using Halfling.Audio;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Stores rules for the in-game camera.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CameraRules
{
	[Serialize]
	public float PixelOrthographicFactor;

	[Serialize]
	public float DefaultScale;

	[Serialize]
	public float MinScale;

	[Serialize]
	public float MaxScale;

	[Serialize]
	public int MousePanBorderThickness;

	[Serialize]
	public float MouseWheelZoomSpeed;

	[Serialize]
	public float BorderClampPanSpeed;

	[Serialize]
	public float FollowFactor;

	[Serialize]
	public float AutoTrackRampTime;

	[Serialize]
	public float DirectControlOffsetFactor;

	[Serialize]
	public float DirectControlZoomFactor;

	[Serialize]
	public float DirectControlZoomDeadZone;

	[Serialize]
	public float DirectControlSmoothStrength;

	[Serialize]
	public float ScreenShakeExponent;

	[Serialize]
	public float LinearShakeAmount;

	[Serialize]
	public Angle AngularShakeAmount;

	[Serialize]
	public float FTLZoomOutBufferMult;

	[Serialize]
	public PerlinNoise1D ShakePerlinNoise;

	[Serialize]
	public ISoundEffect ZoomClickSound;
}
