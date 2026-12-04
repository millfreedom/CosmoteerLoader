namespace Halfling.Particles;

/// <summary>
/// Specifies the method used to delete particles in a particle system.
/// </summary>
public enum ParticleDeleteMode
{
	/// <summary>
	/// The particles will be deleted using the most efficient method possible,
	/// which will frequently modify the render order of the particles.
	/// </summary>
	Fast,
	/// <summary>
	/// The particles will be deleted using a method that will maintain the
	/// relative order of all remaining particles.
	/// </summary>
	KeepOrder
}
