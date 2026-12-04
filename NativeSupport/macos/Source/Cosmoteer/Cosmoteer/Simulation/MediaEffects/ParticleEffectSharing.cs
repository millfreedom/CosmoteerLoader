namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Specifies whether and how particle effects are combined.
/// </summary>
internal enum ParticleEffectSharing
{
	/// <summary>
	/// One particle system will be instantiated for every particle effect.
	/// </summary>
	None,
	/// <summary>
	/// One particle system will be shared across all compatible particle effects within the simulation.
	/// </summary>
	Global
}
