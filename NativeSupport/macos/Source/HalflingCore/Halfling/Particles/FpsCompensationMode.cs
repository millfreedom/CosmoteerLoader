namespace Halfling.Particles;

/// <summary>
/// Specifies which kind of FPS compensation mode a particle effect should use, if any.
/// </summary>
public enum FpsCompensationMode
{
	/// <summary>
	/// Do not attempt to compensate for FPS.
	/// </summary>
	None,
	/// <summary>
	/// Particles will be automatically advanced after emission uniformly so that each emitted particle is advanced a little bit more than the previous with equal separation between each particle.
	/// </summary>
	Uniform,
	/// <summary>
	/// Particles will be automatically advanced after emission by a random amount of time.
	/// </summary>
	Random
}
